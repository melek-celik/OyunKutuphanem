using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OyunArsivi;

/// <summary>Sunum ve deneme için hazır örnek oyunlar (kapak görselleri SeedCovers klasöründedir).</summary>
public static class SampleData
{
    private sealed record Sample(string Title, string Platform, string Genre, int Year,
                                 int Rating, string Status, string Notes, string Cover);

    private static readonly Sample[] Items =
    {
        new("The Witcher 3: Wild Hunt", "PC", "RPG", 2015, 10, "Bitirildi", "Tüm eklentileriyle bitirdim. Hikâye anlatımı harika.", "witcher3.jpg"),
        new("Hades", "PC", "Aksiyon", 2020, 9, "Bitirildi", "Müzikleri ve oynanışı çok iyi, tekrar tekrar oynanır.", "hades.jpg"),
        new("God of War", "PlayStation", "Aksiyon", 2018, 10, "Bitirildi", "Kratos ve Atreus'un hikâyesi çok etkileyici.", "gow.jpg"),
        new("Elden Ring", "PC", "RPG", 2022, 9, "Oynanıyor", "Açık dünya keşfi muhteşem, bazı boss'lar çok zor.", "eldenring.jpg"),
        new("Red Dead Redemption 2", "PlayStation", "Macera", 2018, 10, "Bitirildi", "Detaylarıyla bir başyapıt.", "rdr2.jpg"),
        new("Celeste", "PC", "Platform", 2018, 9, "Bitirildi", "Zor ama hikâyesi çok anlamlı.", "celeste.jpg"),
        new("Stardew Valley", "PC", "Simülasyon", 2016, 9, "Oynanıyor", "Rahatlamak için birebir.", "stardew.jpg"),
        new("EA Sports FC 24", "PlayStation", "Spor", 2023, 7, "Oynanıyor", "Arkadaşlarla maç yapmak eğlenceli.", "fc24.jpg"),
        new("Forza Horizon 5", "Xbox", "Yarış", 2021, 9, "Oynanıyor", "Meksika haritası ve grafikler çok iyi.", "forza5.jpg"),
        new("Civilization VI", "PC", "Strateji", 2016, 8, "Oynanıyor", "\"Bir tur daha\" deyip sabahlatıyor.", "civ6.jpg"),
        new("Resident Evil 4", "PlayStation", "Korku", 2023, 9, "Bitirildi", "Yeniden yapım orijinaline çok yakışmış.", "re4.jpg"),
        new("Portal 2", "PC", "Bulmaca", 2011, 10, "Bitirildi", "Bulmacalar ve mizah mükemmel.", "portal2.jpg"),
        new("Cyberpunk 2077", "PC", "RPG", 2020, 8, "Oynanacak", "Güncellemelerden sonra başlayacağım.", "cyberpunk.jpg"),
        new("Hollow Knight", "PC", "Macera", 2017, 9, "Bitirildi", "Atmosferi ve müzikleri çok başarılı.", "hollowknight.jpg"),
        new("Hogwarts Legacy", "PlayStation", "Macera", 2023, 8, "Oynanacak", "Büyücülük okulunu gezmek için sabırsızlanıyorum.", "hogwarts.jpg"),
        new("Euro Truck Simulator 2", "PC", "Simülasyon", 2012, 9, "Oynanıyor", "Rahatlatıcı, Avrupa yollarında gezmek çok keyifli.", "ets2.jpg"),
        new("Persona 5 Royal", "PlayStation", "RPG", 2022, 10, "Bitirildi", "Müzikleri, tarzı ve hikâyesi harika.", "p5r.jpg"),
        new("Need for Speed Unbound", "PC", "Yarış", 2022, 7, "Oynanacak", "Sokak yarışı ve grafik tarzı dikkat çekici.", "nfs.jpg"),
        new("Counter-Strike 2", "PC", "FPS", 2023, 9, "Oynanıyor", "Arkadaşlarla takım olarak oynamak çok eğlenceli.", "cs2.jpg"),
        new("Cuphead", "Nintendo Switch", "Platform", 2017, 9, "Bitirildi", "Çizim tarzı ve boss savaşları çok özgün.", "cuphead.jpg"),
        new("Baldur's Gate 3", "PC", "RPG", 2023, 10, "Oynanıyor", "Seçimlerin hikâyeyi gerçekten değiştirmesi çok iyi.", "bg3.jpg"),
        new("Black Myth: Wukong", "PC", "Aksiyon", 2024, 9, "Bitirildi", "Boss savaşları ve görsellik çok etkileyici.", "wukong.jpg"),
        new("Clair Obscur: Expedition 33", "PC", "RPG", 2025, 10, "Oynanıyor", "Sıra tabanlı savaşı aksiyonla birleştirmesi çok yaratıcı.", "clair.jpg"),
        new("Hollow Knight: Silksong", "PC", "Platform", 2025, 9, "Oynanıyor", "İlk oyunun devamı, çok zor ama çok güzel.", "silksong.jpg"),
        new("Street Fighter 6", "PlayStation", "Dövüş", 2023, 8, "Oynanacak", "Arkadaşlarla turnuva yapmak için.", "sf6.jpg"),
        new("Subnautica", "PC", "Hayatta Kalma", 2018, 9, "Bitirildi", "Okyanus derinliği hem güzel hem korkutucu.", "subnautica.jpg"),
        new("Balatro", "PC", "Diğer", 2024, 9, "Oynanıyor", "Kart ve roguelike karışımı, çok bağımlılık yapıyor.", "balatro.jpg"),
    };

    /// <summary>Listede olmayan örnek oyunları ekler (aynı adlı varsa atlar). Eklenen sayısını döner.</summary>
    public static int AddMissing(List<Game> games, List<Game>? addedOut = null)
    {
        int added = 0;
        string seedDir = Path.Combine(AppContext.BaseDirectory, "SeedCovers");

        for (int i = 0; i < Items.Length; i++)
        {
            Sample s = Items[i];
            if (games.Any(g => string.Equals(g.Title, s.Title, StringComparison.CurrentCultureIgnoreCase)))
                continue;

            // Kapak dosyasını Covers klasörüne kopyala (yoksa kart renkli afişle görünür)
            string cover = "";
            try
            {
                string src = Path.Combine(seedDir, s.Cover);
                if (File.Exists(src))
                {
                    Directory.CreateDirectory(GameStore.CoversDir);
                    File.Copy(src, Path.Combine(GameStore.CoversDir, s.Cover), true);
                    cover = s.Cover;
                }
            }
            catch { /* kapak kopyalanamazsa oyun yine eklenir */ }

            var game = new Game
            {
                Title = s.Title,
                Platform = s.Platform,
                Genre = s.Genre,
                ReleaseYear = s.Year,
                Rating = s.Rating,
                Status = s.Status,
                Notes = s.Notes,
                CoverFile = cover,
                DateAdded = DateTime.Now.AddMinutes(i - Items.Length)
            };
            games.Add(game);
            addedOut?.Add(game);
            added++;
        }
        return added;
    }
}
