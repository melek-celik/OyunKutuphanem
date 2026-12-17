# Oyun Kütüphanem

**İzmir Tınaztepe Üniversitesi, Bilgisayar Programcılığı, 2. sınıf**

**BPR213 Görsel Programlama I – Dönem Sonu Projesi**

Hazırlayan: Melek Çelik

## Projenin konusu ve özeti

Oyun Kütüphanem, oynadığı ya da oynamak istediği oyunları tek yerde tutmak isteyen oyuncular için hazırlanmış bir masaüstü uygulamasıdır. Dağınık not ve listelerin yerine; hangi oyunun hangi platformda olduğunu, hangi türe girdiğini, kaç puan verdiğini ve oynama durumunu (oynanacak / oynanıyor / bitirildi) kapak görselleriyle birlikte tek ekranda gösterir.

**Temel özellikler**

- Oyun ekleme, listeleme ve ayrıntı görme
- Seçili kaydı güncelleme ve silme (silmeden önce onay sorulur; seçim yokken bu düğmeler pasiftir)
- Aynı adlı oyun aynı platforma ikinci kez kaydedilemez (farklı platforma kaydedilebilir)
- Girdi doğrulama: boş alan, sayı olmayan yıl/puan, sadece rakamlardan oluşan oyun adı ve geçersiz aralık engellenir; hatalı alan kırmızı çerçeveyle işaretlenir ve anlaşılır uyarı gösterilir
- Oyun adına göre arama; türe ve duruma (sol menüden) göre filtreleme; ada, puana, yıla ve eklenme tarihine göre sıralama; tek tuşla filtreyi temizleme
- Kapak görseli: "Kapağı otomatik bul" düğmesi oyun adına göre Steam mağazasından resmî kapağı indirir; ayrıca bilgisayardan "Görsel seç" ile de eklenebilir. Kapağı olmayan oyunlar renkli afişle gösterilir
- Üst bölümde seçili oyunun (seçim yoksa en yüksek puanlı oyunun) büyük afişi, sol menüde durum sayıları ile toplam ve ortalama puan özeti bulunur
- **Analiz sayfası:** toplam, ortalama puan, bitirme oranı, türe ve platforma göre çubuk grafikler, duruma göre dağılım, türe göre ortalama puan ve en yüksek puanlı 5 oyun; her değişiklikte güncellenir
- "Örnek oyunları yükle" düğmesi, deneme ve sunum için 14 türden 27 hazır oyunu (kapaklarıyla) listeye ekler
- Tüm değişiklikler JSON dosyasına yazılır, uygulama yeniden açılınca son hâl yüklenir

**Kısa kullanım örneği:** Sağdaki formda oyun adı "Disco Elysium", platform "PC", tür "RPG", yıl "2019", puan "10", durum "Oynanacak" girilip **Görsel seç** ile kapak eklenir ve **Oyunu ekle**'ye basılır. Kart listede görünür, üstteki istatistikler güncellenir. Arama kutusuna "disco" yazıldığında liste daralır; **Filtreyi temizle** ile tüm kayıtlar geri gelir. Uygulama kapatılıp açıldığında kayıt yine listededir.

## Teknik bilgiler

- **.NET SDK:** 8.0 (proje `net8.0` hedefler)
- **Avalonia:** 11.3.5
- **Paketler:** Avalonia 11.3.5 şablonuyla gelen `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter` ve `Avalonia.Diagnostics` paketleri kullanıldı. Ayrıca paket eklenmedi. JSON işlemleri için .NET ile gelen `System.Text.Json` kullanıldı.

**Önemli dosyalar**

| Dosya | Görevi |
| --- | --- |
| `Game.cs` | Oyun kaydının modeli (Id, Title, Platform, Genre, ReleaseYear, Rating, Status, Notes, CoverFile) |
| `GameStore.cs` | JSON dosyasını okuma (`Load`) ve yazma (`Save`) |
| `MainWindow.axaml` | Ekranın tasarımı: sol menü, afiş, filtreler, oyun kartları, kayıt formu |
| `MainWindow.axaml.cs` | Buton ve liste olayları, doğrulama, arama/filtreleme, analiz hesapları |
| `ConfirmDialog.cs` | Silme onayı penceresi (Evet, sil / Vazgeç) |
| `SampleData.cs` | Hazır örnek oyunlar |
| `CoverFetcher.cs` | Steam mağazasından oyun kapağı bulma ve indirme (`HttpClient`, `System.Text.Json`) |
| `SeedCovers/` | Örnek oyunların yedek kapak görselleri (internet yoksa bunlar gösterilir) |

**Veri dosyası:** Kayıtlar `oyunlar.json` dosyasına kaydedilir. Dosya, proje klasöründe (`OyunArsivi/oyunlar.json`) oluşur. Seçilen kapak görselleri aynı yerdeki `Covers` klasörüne kopyalanır. Uygulama açılırken `oyunlar.json` okunur. Dosya yoksa (ilk açılış) uygulama boş listeyle başlar ve ilk kayıtta dosyayı kendisi oluşturur. Dosya bozuksa kırmızı bir uyarı gösterilir, boş listeyle başlanır ve bozuk dosya `oyunlar.json.bozuk` adıyla saklanır.

## Çalıştırma adımları

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) ve Visual Studio Code kurulu olmalıdır.
2. Depoyu indirin:
   ```bash
    git clone https://github.com/melek-celik/OyunKutuphanem.git
   cd OyunKutuphanem
   ```
3. VS Code'da **File > Open Folder** ile bu klasörü açın (içinde `OyunArsivi.csproj` dosyası olmalıdır).
4. **Terminal > New Terminal** ile terminal açın ve çalıştırın:
   ```bash
   dotnet run
   ```
5. Uygulama penceresi açılır. İlk açılışta liste boştur; sağdaki formdan oyun ekleyebilir veya sol alttaki **Örnek oyunları yükle** düğmesiyle hazır oyunları ekleyebilirsiniz (gerçek kapaklar için internet gerekir, yoksa yedek görseller gösterilir).