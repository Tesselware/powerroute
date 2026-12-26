using System.Windows;

namespace PowerRoute.App;

public partial class App : Application
{
    public void ApplyTheme(string theme)
    {
        var resourceName = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase)
            ? "Dark.xaml"
            : "Light.xaml";

        Resources.MergedDictionaries.Clear();
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"Themes/{resourceName}", UriKind.Relative)
        });
    }
}
