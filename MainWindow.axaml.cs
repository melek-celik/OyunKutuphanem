using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace OyunArsivi;

public partial class MainWindow : Window
{
    private const string All = "Tümü";

    private static readonly string[] Platforms =
        { "PC", "PlayStation", "Xbox", "Nintendo Switch", "Mobil", "Diğer" };
    private static readonly string[] Genres =
    {
        "Aksiyon", "Macera", "RPG", "Strateji", "Spor", "Yarış", "Simülasyon",
        "Korku", "Bulmaca", "Platform", "Dövüş", "FPS", "Hayatta Kalma", "Diğer"
    };
    private static readonly string[] Sorts =
        { "Ada göre (A-Z)", "Puana göre (yüksek)", "Yıla göre (yeni)", "Son eklenen" };
    private static readonly string[] Statuses =
        { "Oynanacak", "Oynanıyor", "Bitirildi" };

    // Tüm kayıtlar burada tutulur. Ekranda gösterilen liste bunun filtrelenmiş halidir.
    private List<Game> _all = new();

    private bool _ready;                 // Açılış tamamlanmadan olaylar çalışmasın
    private bool _suppress;              // Liste kodla yenilenirken SelectionChanged çalışmasın
    private string _statusFilter = All;  // Üstteki durum çiplerinden seçilen değer
    private string _formCover = "";      // Formda gösterilen kapak dosyasının adı

    private string _view = "library";   // Hangi sayfa açık: library / analysis
    private Button[] _viewNavs = Array.Empty<Button>();
    private Button[] _chips = Array.Empty<Button>();
    private Control[] _fields = Array.Empty<Control>();

    // Üst bölümdeki büyük afişin hangi oyunu gösterdiği (gereksiz yeniden yüklemeyi önlemek için)
    private Guid? _heroId;
    private string _heroFile = "";

    public MainWindow()
    {
        InitializeComponent();

        PlatformBox.ItemsSource = Platforms;
        GenreBox.ItemsSource = Genres;
        StatusBox.ItemsSource = Statuses;
        GenreFilter.ItemsSource = new[] { All }.Concat(Genres).ToList();
        GenreFilter.SelectedIndex = 0;
        SortBox.ItemsSource = Sorts;
        SortBox.SelectedIndex = 0;
        StatusBox.SelectedIndex = 0;

        _chips = new[] { ChipAll, ChipPlanned, ChipPlaying, ChipDone };
        _viewNavs = new[] { NavLibrary, NavAnalysis };
        _fields = new Control[] { TitleBox, PlatformBox, GenreBox, YearBox, RatingBox, StatusBox };

        // Pencereyi ekran boyutuna sığdır (küçük ekranlarda taşmasın)
        if (Screens.Primary is { } screen)
        {
            double sw = screen.WorkingArea.Width / screen.Scaling;
            double sh = screen.WorkingArea.Height / screen.Scaling;
            Width = Math.Min(Width, sw * 0.96);
            Height = Math.Min(Height, sh * 0.94);
        }

        // Açılışta kayıtları JSON dosyasından yükle.
        // Dosya yoksa boş listeyle başlanır, bozuksa uyarı gösterilir.
        bool fileExists = File.Exists(GameStore.FilePath);
        _all = GameStore.Load(out string? warning);

        _ready = true;
        UpdateFormCover();
        RefreshList(null);

        if (warning != null) ShowMessage(warning, false);
        else if (!fileExists) ShowMessage("Kayıt dosyası henüz yok, boş listeyle başlandı.", true);
        else ShowMessage($"{_all.Count} kayıt dosyadan yüklendi.", true);
    }

    // ---------- EKLE ----------
    private void AddButton_Click(object? sender, RoutedEventArgs e)
    {
        if (!TryReadForm(out Game? game, out string error))
        {
            ShowMessage(error, false);
            return;
        }

        // Aynı ad ve platformda oyun varsa ekleme
        if (IsDuplicate(game!.Title, game.Platform, null))
        {
            _ = Fail(TitleBox, $"\"{game.Title}\" adlı oyun bu platformda zaten kayıtlı.", out string duplicate);
            ShowMessage(duplicate, false);
            return;
        }

        _all.Add(game!);                       // Yeni kayıt listeye burada eklenir
        if (!Persist()) return;                // JSON'a yaz

        ClearForm();
        RefreshList(null);
        bool visible = ((List<Game>)GameList.ItemsSource!).Any(g => g.Id == game!.Id);
        ShowMessage(visible
            ? $"\"{game!.Title}\" eklendi ve oyunlar.json dosyasına kaydedildi."
            : "Kayıt eklendi ve dosyaya kaydedildi (aktif filtre nedeniyle listede görünmüyor).", true);
    }

    // ---------- GÜNCELLE ----------
    private void UpdateButton_Click(object? sender, RoutedEventArgs e)
    {
        if (GameList.SelectedItem is not Game selected)
        {
            ShowMessage("Önce listeden güncellenecek oyunu seçin.", false);
            return;
        }

        if (!TryReadForm(out Game? edited, out string error))
        {
            ShowMessage(error, false);
            return;
        }

        // Başka bir kaydın ad ve platformuyla aynı olamaz (kaydın kendisi sayılmaz)
        if (IsDuplicate(edited!.Title, edited.Platform, selected.Id))
        {
            _ = Fail(TitleBox, $"\"{edited.Title}\" adlı oyun bu platformda zaten kayıtlı.", out string duplicate);
            ShowMessage(duplicate, false);
            return;
        }

        // Seçili nesnenin Id'si ile asıl listedeki kaydı bul.
        Game? target = _all.FirstOrDefault(g => g.Id == selected.Id);
        if (target == null) { ShowMessage("Kayıt bulunamadı.", false); return; }

        target.Title = edited!.Title;
        target.Platform = edited.Platform;
        target.Genre = edited.Genre;
        target.ReleaseYear = edited.ReleaseYear;
        target.Rating = edited.Rating;
        target.Status = edited.Status;
        target.Notes = edited.Notes;
        target.CoverFile = edited.CoverFile;

        if (!Persist()) return;

        RefreshList(target.Id);
        ShowMessage("Kayıt güncellendi ve dosyaya kaydedildi.", true);
    }

    // ---------- SİL ----------
    private async void DeleteButton_Click(object? sender, RoutedEventArgs e)
    {
        if (GameList.SelectedItem is not Game selected)
        {
            ShowMessage("Önce listeden silinecek oyunu seçin.", false);
            return;
        }

        var dialog = new ConfirmDialog($"\"{selected.Title}\" kaydı silinsin mi?");
        bool confirmed = await dialog.ShowDialog<bool>(this);

        if (!confirmed)
        {
            ShowMessage("Silme iptal edildi, kayıt korundu.", true);
            return;
        }

        // Filtre açık olsa bile silinen kayıt, seçili nesnenin Id'si ile bulunur.
        _all.RemoveAll(g => g.Id == selected.Id);
        if (!Persist()) return;

        ClearForm();
        RefreshList(null);
        ShowMessage("Kayıt silindi ve dosyadan kaldırıldı.", true);
    }

    // ---------- FORMU TEMİZLE ----------
    private void ClearFormButton_Click(object? sender, RoutedEventArgs e)
    {
        ClearForm();
        GameList.SelectedItem = null;
        ShowMessage("Form temizlendi.", true);
    }

    // ---------- ÖRNEK OYUNLARI YÜKLE ----------
    private void LoadSamplesButton_Click(object? sender, RoutedEventArgs e)
    {
        var addedGames = new List<Game>();
        int added = SampleData.AddMissing(_all, addedGames);
        if (added == 0)
        {
            ShowMessage("Örnek oyunların hepsi zaten listede.", true);
            return;
        }

        if (!Persist()) return;
        RefreshList((GameList.SelectedItem as Game)?.Id);
        ShowMessage($"{added} örnek oyun eklendi.", true);
        UpgradeCoversAsync(addedGames);
    }

    /// <summary>Verilen oyunların gerçek kapaklarını Steam'den indirip değiştirir (arka planda).</summary>
    private async void UpgradeCoversAsync(List<Game> games)
    {
        if (games.Count == 0) return;

        var originals = games.ToDictionary(g => g.Id, g => g.CoverFile);
        using var gate = new SemaphoreSlim(4);

        var tasks = games.Select(async g =>
        {
            await gate.WaitAsync();
            try { return (G: g, F: await CoverFetcher.DownloadAsync(g.Title, true)); }
            finally { gate.Release(); }
        }).ToList();

        var results = await Task.WhenAll(tasks);

        int ok = 0;
        foreach (var r in results)
        {
            // Kullanıcı bu sürede kapağı değiştirmediyse ve oyun hâlâ listedeyse güncelle
            if (r.F != null && _all.Contains(r.G) && r.G.CoverFile == originals[r.G.Id])
            {
                r.G.CoverFile = r.F;
                ok++;
            }
        }

        if (ok == 0) return;
        Persist();
        RefreshList((GameList.SelectedItem as Game)?.Id);
        ShowMessage($"{ok} oyunun gerçek kapağı indirildi.", true);
    }

    // ---------- KAPAĞI OTOMATİK BUL ----------
    private async void AutoCoverButton_Click(object? sender, RoutedEventArgs e)
    {
        string title = TitleBox.Text?.Trim() ?? "";
        if (title.Length == 0)
        {
            _ = Fail(TitleBox, "Kapak aramak için önce oyun adını yazın.", out string err);
            ShowMessage(err, false);
            return;
        }

        AutoCoverButton.IsEnabled = false;
        ShowMessage("Kapak aranıyor...", true);
        string? file = await CoverFetcher.DownloadAsync(title, false);
        AutoCoverButton.IsEnabled = true;

        if (file == null)
        {
            ShowMessage("Bu oyun için otomatik kapak bulunamadı (internet gerekir, yalnızca Steam'deki oyunlar). " +
                        "\"Görsel seç\" ile kendin ekleyebilirsin.", false);
            return;
        }

        _formCover = file;
        UpdateFormCover();
        ShowMessage("Kapak bulundu. Kaydetmek için Ekle veya Güncelle'ye bas.", true);
    }

    // ---------- KAPAK GÖRSELİ ----------
    private async void PickCoverButton_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Kapak görseli seç",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Görseller")
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp" }
                    }
                }
            });

            if (files.Count == 0) return;

            Directory.CreateDirectory(GameStore.CoversDir);
            string name = Guid.NewGuid().ToString("N") + Path.GetExtension(files[0].Name).ToLowerInvariant();
            string dest = Path.Combine(GameStore.CoversDir, name);

            await using (var src = await files[0].OpenReadAsync())
            await using (var dst = File.Create(dest))
            {
                await src.CopyToAsync(dst);
            }

            // Gerçekten okunabilen bir görsel mi?
            var test = Game.LoadCover(name, 64);
            bool ok = test != null;
            test?.Dispose();
            if (!ok)
            {
                File.Delete(dest);
                ShowMessage("Seçilen dosya geçerli bir görsel değil.", false);
                return;
            }

            _formCover = name;
            UpdateFormCover();
            ShowMessage("Kapak seçildi. Kaydetmek için Ekle veya Güncelle'ye bas.", true);
        }
        catch (Exception ex)
        {
            ShowMessage("Kapak eklenemedi: " + ex.Message, false);
        }
    }

    private void RemoveCoverButton_Click(object? sender, RoutedEventArgs e)
    {
        _formCover = "";
        UpdateFormCover();
        ShowMessage("Kapak kaldırıldı. Kaydetmek için Güncelle'ye bas.", true);
    }

    private void UpdateFormCover()
    {
        var bmp = Game.LoadCover(_formCover, 300);
        FormCoverImage.Source = bmp;
        FormCoverPlaceholder.IsVisible = bmp == null;
    }

    // ---------- ARAMA VE FİLTRE ----------
    private void Search_TextChanged(object? sender, TextChangedEventArgs e) => OnFilterChanged();
    private void Filter_SelectionChanged(object? sender, SelectionChangedEventArgs e) => OnFilterChanged();

    private void StatusChip_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button b) return;
        if (_view != "library") SetView("library");
        _statusFilter = b.Tag as string ?? All;
        UpdateChips();
        OnFilterChanged();
    }

    private void OnFilterChanged()
    {
        if (!_ready) return;
        RefreshList((GameList.SelectedItem as Game)?.Id);
    }

    private void ClearFilterButton_Click(object? sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        GenreFilter.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;
        _statusFilter = All;
        UpdateChips();
        RefreshList((GameList.SelectedItem as Game)?.Id);
        ShowMessage("Filtre temizlendi, tüm kayıtlar gösteriliyor.", true);
    }

    private void UpdateChips()
    {
        foreach (Button chip in _chips)
            SetActive(chip, (chip.Tag as string) == _statusFilter);
    }

    private static void SetActive(Button b, bool on)
    {
        if (on) { if (!b.Classes.Contains("active")) b.Classes.Add("active"); }
        else b.Classes.Remove("active");
    }

    // ---------- LİSTEDE SEÇİM ----------
    private void GameList_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppress) return;

        if (GameList.SelectedItem is Game g)
            FillForm(g);

        UpdateButtons();
        UpdateHero(GameList.SelectedItem as Game);
    }

    // ---------- SAYFA DEĞİŞTİRME (Kütüphane / Analiz) ----------
    private void ViewNav_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string tag) SetView(tag);
    }

    private void SetView(string view)
    {
        _view = view;
        LibraryView.IsVisible = view == "library";
        AnalysisView.IsVisible = view == "analysis";

        foreach (Button nav in _viewNavs)
            SetActive(nav, (nav.Tag as string) == view);

        if (view == "analysis") BuildAnalysis();
    }

    // ---------- ANALİZ SAYFASI ----------
    /// <summary>Kayıtlardan sayıları hesaplar ve çubuk grafikleri koddan çizer.</summary>
    private void BuildAnalysis()
    {
        KpiPanel.Children.Clear();
        GenreBars.Children.Clear();
        PlatformBars.Children.Clear();
        StatusBars.Children.Clear();
        RatingBars.Children.Clear();
        TopList.Children.Clear();

        int total = _all.Count;
        int done = _all.Count(g => g.Status == "Bitirildi");
        double avg = total == 0 ? 0 : _all.Average(g => g.Rating);
        var topGenre = _all.GroupBy(g => g.Genre).OrderByDescending(x => x.Count()).FirstOrDefault();
        Game? best = _all.OrderByDescending(g => g.Rating).ThenBy(g => g.Title).FirstOrDefault();

        // Özet kutuları
        KpiPanel.Children.Add(Kpi("Toplam oyun", total.ToString(), "#FFFFFF"));
        KpiPanel.Children.Add(Kpi("Ortalama puan", total == 0 ? "-" : avg.ToString("0.0"), "#FBBF24"));
        KpiPanel.Children.Add(Kpi("Bitirme oranı", total == 0 ? "-" : "%" + (done * 100 / total), "#4ADE80"));
        KpiPanel.Children.Add(Kpi("En çok oyunu olan tür", topGenre?.Key ?? "-", "#A78BFA"));
        KpiPanel.Children.Add(Kpi("En yüksek puanlı", best?.Title ?? "-", "#60A5FA"));

        // Türe göre sayı
        var byGenre = _all.GroupBy(g => g.Genre)
                          .Select(x => (Label: x.Key, Value: (double)x.Count()))
                          .OrderByDescending(x => x.Value).ThenBy(x => x.Label).ToList();
        double maxGenre = byGenre.Count == 0 ? 1 : byGenre.Max(x => x.Value);
        foreach (var x in byGenre)
            GenreBars.Children.Add(Bar(x.Label, x.Value, maxGenre, x.Value.ToString("0"), "#8B5CF6"));

        // Platforma göre sayı
        var byPlatform = _all.GroupBy(g => g.Platform)
                             .Select(x => (Label: x.Key, Value: (double)x.Count()))
                             .OrderByDescending(x => x.Value).ThenBy(x => x.Label).ToList();
        double maxPlatform = byPlatform.Count == 0 ? 1 : byPlatform.Max(x => x.Value);
        foreach (var x in byPlatform)
            PlatformBars.Children.Add(Bar(x.Label, x.Value, maxPlatform, x.Value.ToString("0"), "#06B6D4"));

        // Duruma göre dağılım
        string[] statusColors = { "#94A3B8", "#3B82F6", "#22C55E" };
        for (int i = 0; i < Statuses.Length; i++)
        {
            int count = _all.Count(g => g.Status == Statuses[i]);
            StatusBars.Children.Add(Bar(Statuses[i], count, Math.Max(total, 1), count.ToString(), statusColors[i]));
        }

        // Türe göre ortalama puan (10 üzerinden)
        var avgByGenre = _all.GroupBy(g => g.Genre)
                             .Select(x => (Label: x.Key, Value: x.Average(g => g.Rating)))
                             .OrderByDescending(x => x.Value).ThenBy(x => x.Label).ToList();
        foreach (var x in avgByGenre)
            RatingBars.Children.Add(Bar(x.Label, x.Value, 10, x.Value.ToString("0.0"), "#FBBF24"));

        // En yüksek puanlı 5 oyun
        var top = _all.OrderByDescending(g => g.Rating).ThenBy(g => g.Title).Take(5).ToList();
        for (int i = 0; i < top.Count; i++)
            TopList.Children.Add(TopRow(i + 1, top[i]));

        if (total == 0)
        {
            GenreBars.Children.Add(EmptyNote());
            PlatformBars.Children.Add(EmptyNote());
            RatingBars.Children.Add(EmptyNote());
            TopList.Children.Add(EmptyNote());
        }
    }

    private static TextBlock EmptyNote() => new TextBlock
    {
        Text = "Henüz veri yok. Oyun ekleyince burada görünecek.",
        FontSize = 13,
        Foreground = Brush.Parse("#64748B")
    };

    private static Border Kpi(string label, string value, string color) => new Border
    {
        Background = Brush.Parse("#121829"),
        BorderBrush = Brush.Parse("#1F2937"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(16),
        Padding = new Thickness(18, 14),
        Margin = new Thickness(0, 0, 12, 12),
        MinWidth = 150,
        MaxWidth = 280,
        Child = new StackPanel
        {
            Spacing = 2,
            Children =
            {
                new TextBlock
                {
                    Text = value, FontSize = 24, FontWeight = FontWeight.ExtraBold,
                    Foreground = Brush.Parse(color), TextTrimming = TextTrimming.CharacterEllipsis
                },
                new TextBlock { Text = label, FontSize = 12, Foreground = Brush.Parse("#8B98AE") }
            }
        }
    };

    /// <summary>Tek satırlık çubuk: etiket + oranlı doluluk çubuğu + değer.</summary>
    private static Grid Bar(string label, double value, double max, string valueText, string color)
    {
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(140, GridUnitType.Pixel)));
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(46, GridUnitType.Pixel)));

        var name = new TextBlock
        {
            Text = label, FontSize = 13, Foreground = Brush.Parse("#CBD5E1"),
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
        };

        // Çubuk: iki yıldız sütun, dolu kısım value, boş kısım max-value oranında genişler
        var track = new Grid { Height = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0) };
        track.Children.Add(new Border { CornerRadius = new CornerRadius(6), Background = Brush.Parse("#1A2236") });

        var fill = new Grid();
        fill.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Math.Max(value, 0), GridUnitType.Star)));
        fill.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Math.Max(max - value, 0), GridUnitType.Star)));
        fill.Children.Add(new Border { CornerRadius = new CornerRadius(6), Background = Brush.Parse(color) });
        track.Children.Add(fill);

        var val = new TextBlock
        {
            Text = valueText, FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(track, 1);
        Grid.SetColumn(val, 2);
        row.Children.Add(name);
        row.Children.Add(track);
        row.Children.Add(val);
        return row;
    }

    private static Border TopRow(int rank, Game g)
    {
        var rankBadge = new Border
        {
            Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Brush.Parse("#1E293B"),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = rank.ToString(), FontWeight = FontWeight.Bold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            }
        };

        var thumb = new Border
        {
            Width = 38, Height = 50, CornerRadius = new CornerRadius(7), ClipToBounds = true,
            Margin = new Thickness(14, 0, 0, 0), Background = g.PosterBrush,
            Child = new Image { Source = Game.LoadCover(g.CoverFile, 120), Stretch = Stretch.UniformToFill }
        };

        var info = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0),
            Children =
            {
                new TextBlock
                {
                    Text = g.Title, FontSize = 15, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White,
                    TextTrimming = TextTrimming.CharacterEllipsis
                },
                new TextBlock { Text = g.Subtitle, FontSize = 12, Foreground = Brush.Parse("#8B98AE") }
            }
        };

        var score = new Border
        {
            Background = Brush.Parse("#F59E0B"), CornerRadius = new CornerRadius(20),
            Padding = new Thickness(12, 4), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = g.RatingText, FontWeight = FontWeight.Bold, FontSize = 12, Foreground = Brush.Parse("#1F2937") }
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Auto)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Auto)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Auto)));
        Grid.SetColumn(thumb, 1);
        Grid.SetColumn(info, 2);
        Grid.SetColumn(score, 3);
        grid.Children.Add(rankBadge);
        grid.Children.Add(thumb);
        grid.Children.Add(info);
        grid.Children.Add(score);

        return new Border { Padding = new Thickness(0, 8), Child = grid };
    }

    // ================= YARDIMCI METOTLAR =================

    /// <summary>Arama ve filtreye göre listeyi yeniden kurar. keepId varsa o kaydı tekrar seçer.</summary>
    private void RefreshList(Guid? keepId)
    {
        string query = SearchBox.Text?.Trim() ?? "";
        string? genre = GenreFilter.SelectedItem as string;

        IEnumerable<Game> filtered = _all
            .Where(g => query.Length == 0 ||
                        g.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .Where(g => genre == null || genre == All || g.Genre == genre)
            .Where(g => _statusFilter == All || g.Status == _statusFilter);

        string sort = SortBox.SelectedItem as string ?? "";
        IEnumerable<Game> ordered = sort switch
        {
            "Puana göre (yüksek)" => filtered.OrderByDescending(g => g.Rating)
                                             .ThenBy(g => g.Title, StringComparer.CurrentCultureIgnoreCase),
            "Yıla göre (yeni)" => filtered.OrderByDescending(g => g.ReleaseYear)
                                          .ThenBy(g => g.Title, StringComparer.CurrentCultureIgnoreCase),
            "Son eklenen" => filtered.OrderByDescending(g => g.DateAdded),
            _ => filtered.OrderBy(g => g.Title, StringComparer.CurrentCultureIgnoreCase)
        };
        List<Game> shown = ordered.ToList();

        _suppress = true;
        GameList.ItemsSource = shown;
        GameList.SelectedItem = keepId == null ? null : shown.FirstOrDefault(g => g.Id == keepId);
        _suppress = false;

        CountText.Text = $"{shown.Count} oyun gösteriliyor  ·  toplam {_all.Count}";
        EmptyText.IsVisible = shown.Count == 0;
        EmptyText.Text = _all.Count == 0
            ? "Kütüphanen henüz boş.\nSağdaki formdan ilk oyunu ekle ya da\nsol alttaki \"Örnek oyunları yükle\" düğmesine bas."
            : "Aramana veya filtrene uyan oyun yok.";

        UpdateStats();
        UpdateButtons();
        UpdateHero(GameList.SelectedItem as Game);
    }

    private void UpdateButtons()
    {
        bool hasSelection = GameList.SelectedItem != null;
        UpdateButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        FormTitle.Text = hasSelection ? "Seçili oyunu düzenle" : "Yeni oyun ekle";
    }

    /// <summary>Sol menüdeki sayıları ve özet kartını günceller.</summary>
    private void UpdateStats()
    {
        TotalText.Text = _all.Count.ToString();
        CountAll.Text = _all.Count.ToString();
        CountPlanned.Text = _all.Count(g => g.Status == "Oynanacak").ToString();
        CountPlaying.Text = _all.Count(g => g.Status == "Oynanıyor").ToString();
        CountDone.Text = _all.Count(g => g.Status == "Bitirildi").ToString();
        AvgText.Text = _all.Count == 0 ? "-" : _all.Average(g => g.Rating).ToString("0.0");

        if (_view == "analysis") BuildAnalysis();
    }

    /// <summary>Üstteki büyük afiş: seçili oyun, seçim yoksa en yüksek puanlı oyun.</summary>
    private void UpdateHero(Game? selected)
    {
        Game? g = selected ?? _all.OrderByDescending(x => x.Rating).FirstOrDefault();

        if (g == null)
        {
            HeroLabel.Text = "HOŞ GELDİN";
            HeroTitle.Text = "Kütüphanen henüz boş";
            HeroSub.Text = "Sağdaki formdan ilk oyununu ekle.";
            HeroNotes.Text = "";
            HeroStatusBadge.IsVisible = false;
            HeroRingBox.IsVisible = false;
            HeroBackground.Background = Game.DefaultPoster();
            HeroImage.Source = null;
            HeroCoverImage.Source = null;
            HeroCoverBox.IsVisible = false;
            _heroId = null;
            _heroFile = "";
            return;
        }

        HeroLabel.Text = selected != null ? "SEÇİLİ OYUN" : "EN YÜKSEK PUANLI";
        HeroTitle.Text = g.Title;
        HeroSub.Text = $"{g.Platform}  ·  {g.Genre}  ·  {g.ReleaseYear}";
        HeroNotes.Text = string.IsNullOrWhiteSpace(g.Notes) ? "" : $"“{g.Notes}”";
        HeroScore.Text = g.Rating.ToString();
        HeroStatus.Text = g.Status;
        HeroStatusBadge.IsVisible = true;
        HeroRingBox.IsVisible = true;
        SetStatusClass(HeroStatusBadge, g.Status);
        HeroBackground.Background = g.PosterBrush;
        HeroCoverBox.Background = g.PosterBrush;
        HeroCoverBox.IsVisible = true;

        if (_heroId != g.Id || _heroFile != g.CoverFile)
        {
            var bmp = Game.LoadCover(g.CoverFile, 700);
            HeroImage.Source = bmp;
            HeroCoverImage.Source = bmp;
            _heroId = g.Id;
            _heroFile = g.CoverFile;
        }
    }

    private static void SetStatusClass(Border badge, string status)
    {
        badge.Classes.Remove("planned");
        badge.Classes.Remove("playing");
        badge.Classes.Remove("done");
        string? c = status switch
        {
            "Oynanacak" => "planned",
            "Oynanıyor" => "playing",
            "Bitirildi" => "done",
            _ => null
        };
        if (c != null) badge.Classes.Add(c);
    }

    private void FillForm(Game g)
    {
        ClearInvalid();
        TitleBox.Text = g.Title;
        PlatformBox.SelectedItem = g.Platform;
        GenreBox.SelectedItem = g.Genre;
        YearBox.Text = g.ReleaseYear.ToString();
        RatingBox.Text = g.Rating.ToString();
        StatusBox.SelectedItem = g.Status;
        NotesBox.Text = g.Notes;
        _formCover = g.CoverFile;
        UpdateFormCover();
    }

    private void ClearForm()
    {
        ClearInvalid();
        TitleBox.Text = "";
        PlatformBox.SelectedIndex = -1;
        GenreBox.SelectedIndex = -1;
        YearBox.Text = "";
        RatingBox.Text = "";
        StatusBox.SelectedIndex = 0;
        NotesBox.Text = "";
        _formCover = "";
        UpdateFormCover();
    }

    private void ClearInvalid()
    {
        foreach (Control c in _fields) c.Classes.Remove("invalid");
    }

    /// <summary>Hatalı alanı kırmızı çerçeveyle işaretler, imleci oraya götürür ve false döner.</summary>
    private bool Fail(Control field, string message, out string error)
    {
        if (!field.Classes.Contains("invalid")) field.Classes.Add("invalid");
        field.Focus();
        error = message;
        return false;
    }

    /// <summary>Formu okur ve doğrular. Hata varsa ilk hatayı error içinde döner.</summary>
    private bool TryReadForm(out Game? game, out string error)
    {
        game = null;
        ClearInvalid();

        string title = TitleBox.Text?.Trim() ?? "";
        string? platform = PlatformBox.SelectedItem as string;
        string? genre = GenreBox.SelectedItem as string;
        string? status = StatusBox.SelectedItem as string;
        string yearText = YearBox.Text?.Trim() ?? "";
        string ratingText = RatingBox.Text?.Trim() ?? "";

        // 1) Oyun adı: boş olamaz, sadece rakamlardan oluşamaz, çok uzun olamaz
        if (title.Length == 0)
            return Fail(TitleBox, "Oyun adı boş bırakılamaz.", out error);
        if (!title.Any(char.IsLetter))
            return Fail(TitleBox, "Oyun adı sadece rakam veya sembollerden oluşamaz, en az bir harf içermeli.", out error);
        if (title.Length > 60)
            return Fail(TitleBox, "Oyun adı en fazla 60 karakter olabilir.", out error);

        // 2) Seçim alanları
        if (platform == null) return Fail(PlatformBox, "Lütfen bir platform seçin.", out error);
        if (genre == null) return Fail(GenreBox, "Lütfen bir tür seçin.", out error);

        // 3) Çıkış yılı: boş olamaz, sayı olmalı, aralıkta olmalı
        if (yearText.Length == 0)
            return Fail(YearBox, "Çıkış yılı boş bırakılamaz.", out error);
        if (!int.TryParse(yearText, NumberStyles.None, CultureInfo.InvariantCulture, out int year))
            return Fail(YearBox, "Çıkış yılı sadece rakamlardan oluşmalı (örnek: 2020). Yazı girilemez.", out error);
        int maxYear = DateTime.Now.Year + 1;
        if (year < 1970 || year > maxYear)
            return Fail(YearBox, $"Çıkış yılı 1970 ile {maxYear} arasında olmalı.", out error);

        // 4) Puan: boş olamaz, sayı olmalı, 1-10 arası olmalı
        if (ratingText.Length == 0)
            return Fail(RatingBox, "Puan boş bırakılamaz.", out error);
        if (!int.TryParse(ratingText, NumberStyles.None, CultureInfo.InvariantCulture, out int rating))
            return Fail(RatingBox, "Puan sadece rakamlardan oluşmalı (1 ile 10 arası). Yazı girilemez.", out error);
        if (rating < 1 || rating > 10)
            return Fail(RatingBox, "Puan 1 ile 10 arasında olmalı.", out error);

        if (status == null) return Fail(StatusBox, "Lütfen bir durum seçin.", out error);

        error = "";
        game = new Game
        {
            Title = title,
            Platform = platform,
            Genre = genre,
            ReleaseYear = year,
            Rating = rating,
            Status = status,
            Notes = NotesBox.Text?.Trim() ?? "",
            CoverFile = _formCover
        };
        return true;
    }

    /// <summary>Aynı ad ve platformda başka bir oyun var mı? Büyük/küçük harf fark etmez.</summary>
    private bool IsDuplicate(string title, string platform, Guid? ownId) =>
        _all.Any(g => g.Id != ownId && g.Platform == platform &&
                      string.Equals(g.Title.Trim(), title, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Tüm listeyi JSON dosyasına yazar. Başarısızsa mesaj gösterir.</summary>
    private bool Persist()
    {
        if (GameStore.Save(_all, out string? error))
        {
            return true;
        }
        ShowMessage(error ?? "Dosyaya yazılamadı.", false);
        return false;
    }

    private void ShowMessage(string text, bool success)
    {
        MessageText.Text = text;
        MessageText.Foreground = Brush.Parse(success ? "#86EFAC" : "#FCA5A5");
        MessageBar.Background = Brush.Parse(success ? "#0B2E1F" : "#3B1219");
    }
}
