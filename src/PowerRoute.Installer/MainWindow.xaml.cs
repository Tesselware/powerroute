using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Diagnostics;
using System.IO;

namespace PowerRoute.Installer;

public partial class MainWindow : Window
{
    private const string Version = "0.3.0";
    private readonly string _defaultInstallPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs",
        "Tesselware",
        "PowerRoute");

    public MainWindow()
    {
        InitializeComponent();
        InstallPathTextBox.Text = _defaultInstallPath;
    }

    private async void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        InstallProgress.Visibility = Visibility.Visible;
        StatusText.Text = "Распаковываю PowerRoute…";

        try
        {
            var installPath = Path.GetFullPath(InstallPathTextBox.Text.Trim());
            ValidateInstallPath(installPath);
            await Task.Run(() => InstallPayload(installPath));
            StatusText.Text = $"PowerRoute установлен в {installPath}";
            InstallProgress.Visibility = Visibility.Collapsed;
            InstallButton.Content = "Готово";
            if (LaunchAfterInstallCheckBox.IsChecked == true)
            {
                var executable = Path.Combine(installPath, "PowerRoute.exe");
                Process.Start(new ProcessStartInfo(executable) { UseShellExecute = true });
            }
        }
        catch (Exception exception)
        {
            InstallProgress.Visibility = Visibility.Collapsed;
            InstallButton.IsEnabled = true;
            StatusText.Text = "Установка не завершена. " + exception.Message;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private static void ValidateInstallPath(string installPath)
    {
        if (string.IsNullOrWhiteSpace(installPath) || Path.GetPathRoot(installPath) is null || installPath.Length < 8)
        {
            throw new InvalidOperationException("Укажите корректную папку установки.");
        }
    }
    private static void InstallPayload(string installPath)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var payload = assembly.GetManifestResourceStream("PowerRoute.Installer.Payload.zip")
            ?? throw new InvalidOperationException("В installer EXE не найден payload PowerRoute.");
        using var archive = new ZipArchive(payload, ZipArchiveMode.Read, leaveOpen: false);
        Directory.CreateDirectory(installPath);
        var root = Path.GetFullPath(installPath) + Path.DirectorySeparatorChar;

        foreach (var entry in archive.Entries)
        {
            var destination = Path.GetFullPath(Path.Combine(installPath, entry.FullName));
            if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Архив содержит небезопасный путь.");
            }

            if (string.IsNullOrEmpty(entry.Name))
            {
                Directory.CreateDirectory(destination);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            entry.ExtractToFile(destination, overwrite: true);
        }

        var uninstallScript = Path.Combine(installPath, "uninstall.ps1");
        var escapedPath = installPath.Replace("'", "''");
        File.WriteAllText(uninstallScript, $"$p = '{escapedPath}'; if (Test-Path -LiteralPath $p) {{ Remove-Item -LiteralPath $p -Recurse -Force }}");
        var manifest = new
        {
            product = "Tesselware PowerRoute",
            version = Version,
            installedAt = DateTimeOffset.UtcNow,
            installPath,
            payloadFiles = archive.Entries.Count
        };
        File.WriteAllText(Path.Combine(installPath, "install-manifest.json"), JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    }
}

