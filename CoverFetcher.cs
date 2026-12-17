using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace OyunArsivi;

/// <summary>
/// Oyunun kapak görselini Steam mağazasının herkese açık sayfalarından bulup indirir.
/// İnternet yoksa veya oyun Steam'de değilse null döner; uygulama çökmez.
/// </summary>
public static class CoverFetcher
{
    private static readonly HttpClient Http = CreateClient();

    // Steam'deki adı bizim yazdığımızdan farklı olan oyunlar için eşleştirme
    private static readonly Dictionary<string, string> Aliases =
        new(StringComparer.CurrentCultureIgnoreCase)
        {
            ["Civilization VI"] = "Sid Meier's Civilization VI"
        };

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (OyunArsivi okul projesi)");
        return client;
    }

    /// <summary>
    /// Kapağı indirir ve Covers klasörüne kaydeder. Dosya adını döner, bulunamazsa null.
    /// strict=true: ad birebir aynı olmalı (yanlış oyunun kapağı gelmesin diye).
    /// strict=false: "Disco Elysium" yazınca "Disco Elysium - The Final Cut" gibi adlar da kabul edilir.
    /// </summary>
    public static async Task<string?> DownloadAsync(string title, bool strict)
    {
        try
        {
            int? id = await FindSteamIdAsync(title, strict).ConfigureAwait(false);
            if (id == null) return null;

            string[] urls =
            {
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{id}/library_600x900.jpg",
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{id}/library_600x900.jpg",
                $"https://cdn.akamai.steamstatic.com/steam/apps/{id}/library_600x900.jpg"
            };

            foreach (string url in urls)
            {
                try
                {
                    byte[] data = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
                    if (data.Length < 5000) continue;

                    Directory.CreateDirectory(GameStore.CoversDir);
                    string name = Guid.NewGuid().ToString("N") + ".jpg";
                    string path = Path.Combine(GameStore.CoversDir, name);
                    await File.WriteAllBytesAsync(path, data).ConfigureAwait(false);

                    // Gerçekten okunabilen bir görsel mi?
                    var test = Game.LoadCover(name, 64);
                    bool ok = test != null;
                    test?.Dispose();
                    if (ok) return name;
                    File.Delete(path);
                }
                catch
                {
                    // Bu adres olmadı, sıradakini dene
                }
            }
        }
        catch
        {
            // İnternet yok veya servis cevap vermedi
        }
        return null;
    }

    private static async Task<int?> FindSteamIdAsync(string title, bool strict)
    {
        string term = Aliases.TryGetValue(title, out string? alias) ? alias : title;
        string url = "https://store.steampowered.com/api/storesearch/?term=" +
                     Uri.EscapeDataString(term) + "&l=english&cc=us";

        string json = await Http.GetStringAsync(url).ConfigureAwait(false);
        using JsonDocument doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("items", out JsonElement items)) return null;

        string wanted = Normalize(term);
        int? startsWithId = null;

        foreach (JsonElement item in items.EnumerateArray())
        {
            string name = item.GetProperty("name").GetString() ?? "";
            int id = item.GetProperty("id").GetInt32();
            string n = Normalize(name);

            if (n == wanted) return id;                                   // birebir eşleşme
            if (startsWithId == null && n.StartsWith(wanted)) startsWithId = id;
        }
        return strict ? null : startsWithId;
    }

    // "EA SPORTS FC™ 24" ile "EA Sports FC 24" aynı sayılsın: sadece harf ve rakamlar, küçük harf
    private static string Normalize(string s) =>
        new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
