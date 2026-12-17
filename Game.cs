using System;
using System.IO;
using System.Text.Json.Serialization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace OyunArsivi;

/// <summary>Arşivdeki tek bir oyun kaydı.</summary>
public class Game
{
    // Her kaydın benzersiz kimliği. Aynı adlı iki oyun olsa bile doğru kaydı bulmak için kullanılır.
    public Guid Id { get; set; } = Guid.NewGuid();

    private string _title = "";
    private string _coverFile = "";
    private Bitmap? _bitmap;
    private bool _bitmapLoaded;
    private IBrush? _poster;

    public string Title
    {
        get => _title;
        set { _title = value ?? ""; _poster = null; }
    }

    public string Platform { get; set; } = "";
    public string Genre { get; set; } = "";
    public int ReleaseYear { get; set; }
    public int Rating { get; set; }          // 1-10 arası kişisel puan
    public string Status { get; set; } = ""; // Oynanacak / Oynanıyor / Bitirildi
    public string Notes { get; set; } = "";
    public DateTime DateAdded { get; set; } = DateTime.Now;   // "Son eklenen" sıralaması için

    /// <summary>Kapak görselinin dosya adı (Covers klasöründe). Boşsa kapak yok demektir.</summary>
    public string CoverFile
    {
        get => _coverFile;
        set { _coverFile = value ?? ""; _bitmap = null; _bitmapLoaded = false; }
    }

    // ---------- Sadece ekranda göstermek için (JSON'a yazılmaz) ----------
    [JsonIgnore] public string Subtitle => $"{Genre}  ·  {Platform}";
    [JsonIgnore] public string RatingText => $"{Rating}/10";
    [JsonIgnore] public bool IsPlanned => Status == "Oynanacak";
    [JsonIgnore] public bool IsPlaying => Status == "Oynanıyor";
    [JsonIgnore] public bool IsDone => Status == "Bitirildi";

    [JsonIgnore]
    public Bitmap? CoverImage
    {
        get
        {
            if (!_bitmapLoaded)
            {
                _bitmap = LoadCover(CoverFile, 420);
                _bitmapLoaded = true;
            }
            return _bitmap;
        }
    }

    [JsonIgnore] public bool NoCover => CoverImage == null;

    // Kapak yoksa başlıktan üretilen renkli gradyan afiş
    [JsonIgnore] public IBrush PosterBrush => _poster ??= MakePoster(Title);

    [JsonIgnore]
    public string Initials
    {
        get
        {
            string[] w = Title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 0) return "?";
            if (w.Length == 1) return w[0].Substring(0, Math.Min(2, w[0].Length)).ToUpper();
            return (w[0][0].ToString() + w[1][0]).ToUpper();
        }
    }

    public override string ToString() => $"{Title}  ·  {Platform}  ·  {ReleaseYear}";

    // ---------- Yardımcılar ----------

    /// <summary>Covers klasöründeki görseli verilen genişlikte okur. Bulunamazsa/bozuksa null döner.</summary>
    public static Bitmap? LoadCover(string file, int width)
    {
        if (string.IsNullOrEmpty(file)) return null;
        try
        {
            string path = Path.Combine(GameStore.CoversDir, file);
            if (!File.Exists(path)) return null;
            using FileStream fs = File.OpenRead(path);
            return Bitmap.DecodeToWidth(fs, width);
        }
        catch
        {
            return null;
        }
    }

    public static IBrush MakePoster(string title)
    {
        int hash = 17;
        foreach (char c in title) hash = (hash * 31 + c) & 0x7fffffff;
        double hue = hash % 360;
        return Gradient(Hsl(hue, 0.65, 0.40), Hsl((hue + 45) % 360, 0.70, 0.18));
    }

    public static IBrush DefaultPoster() => Gradient(Color.Parse("#4C1D95"), Color.Parse("#0F172A"));

    private static IBrush Gradient(Color a, Color b) => new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(a, 0),
            new GradientStop(b, 1)
        }
    };

    private static Color Hsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
        double m = l - c / 2;
        double r, g, b;
        if (h < 60) { r = c; g = x; b = 0; }
        else if (h < 120) { r = x; g = c; b = 0; }
        else if (h < 180) { r = 0; g = c; b = x; }
        else if (h < 240) { r = 0; g = x; b = c; }
        else if (h < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }
}
