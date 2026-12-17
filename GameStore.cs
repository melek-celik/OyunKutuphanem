using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace OyunArsivi;

/// <summary>Kayıtları JSON dosyasından okur ve dosyaya yazar.</summary>
public static class GameStore
{
    // Veriler proje klasöründe tutulur; dosya Visual Studio'da Çözüm Gezgini'nde görünür.
    private static readonly string DataDir = FindProjectDir();

    public static string FilePath { get; } = Path.Combine(DataDir, "oyunlar.json");

    // Kapak görselleri bu klasöre kopyalanır (oyunlar.json ile aynı yerde).
    public static string CoversDir { get; } = Path.Combine(DataDir, "Covers");

    // bin/Debug/net8.0 klasöründen yukarı çıkıp .csproj dosyasının olduğu klasörü bulur.
    // Bulamazsa (program tek başına kopyalandıysa) çalıştığı klasörü kullanır.
    private static string FindProjectDir()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "OyunArsivi.csproj")))
                return dir.FullName;
        }
        return AppContext.BaseDirectory;
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // Türkçe karakterler (ş, ğ, ı...) dosyada okunaklı kalsın.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Dosyadan kayıtları yükler. Dosya yoksa boş liste döner (uyarı yok).
    /// Dosya bozuksa boş liste döner ve warning dolar.
    /// </summary>
    public static List<Game> Load(out string? warning)
    {
        warning = null;

        if (!File.Exists(FilePath))
            return new List<Game>();                      // Dosya yok -> boş listeyle başla

        try
        {
            string json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json))
                return new List<Game>();

            return JsonSerializer.Deserialize<List<Game>>(json, Options) ?? new List<Game>();
        }
        catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
        {
            // Bozuk dosyayı kaybetmemek için yanına kopyalıyoruz.
            try { File.Copy(FilePath, FilePath + ".bozuk", true); } catch { }
            warning = "oyunlar.json okunamadı (dosya bozuk olabilir). Boş listeyle başlandı; " +
                      "eski dosya oyunlar.json.bozuk adıyla saklandı.";
            return new List<Game>();
        }
    }

    /// <summary>Tüm listeyi dosyaya yazar. Başarısızsa false döner.</summary>
    public static bool Save(List<Game> games, out string? error)
    {
        error = null;
        try
        {
            string json = JsonSerializer.Serialize(games, Options);
            File.WriteAllText(FilePath, json);
            return true;
        }
        catch (Exception ex)
        {
            error = "Dosyaya yazılamadı: " + ex.Message;
            return false;
        }
    }
}
