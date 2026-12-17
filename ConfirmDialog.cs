using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace OyunArsivi;

/// <summary>Silme onayı için küçük Evet/Vazgeç penceresi. ShowDialog&lt;bool&gt; ile kullanılır.</summary>
public class ConfirmDialog : Window
{
    public ConfirmDialog(string message)
    {
        Title = "Silme onayı";
        Width = 420;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        RequestedThemeVariant = ThemeVariant.Dark;
        Background = Brush.Parse("#111827");

        var yes = new Button
        {
            Content = "Evet, sil",
            Background = Brush.Parse("#DC2626"),
            Foreground = Brushes.White,
            Padding = new Thickness(18, 9),
            CornerRadius = new CornerRadius(10)
        };
        var no = new Button
        {
            Content = "Vazgeç",
            Padding = new Thickness(18, 9),
            CornerRadius = new CornerRadius(10)
        };
        yes.Click += (_, _) => Close(true);
        no.Click += (_, _) => Close(false);

        Content = new StackPanel
        {
            Margin = new Thickness(26),
            Spacing = 22,
            Children =
            {
                new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 16,
                    Foreground = Brushes.White
                },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { no, yes }
                }
            }
        };
    }
}
