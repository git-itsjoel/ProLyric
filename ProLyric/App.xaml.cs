using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using ProLyric.Services;
using SQLitePCL;

namespace ProLyric;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private const string DotNet8DesktopDownloadUrl = "https://dotnet.microsoft.com/en-us/download/dotnet/8.0/runtime";
    private const string VcRedistDownloadUrl = "https://aka.ms/vs/17/release/vc_redist.x64.exe";

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        if (!VerifyRequiredPackages())
        {
            Shutdown(1);
            return;
        }

        base.OnStartup(e);

        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded));
    }

    private static bool VerifyRequiredPackages()
    {
        try
        {
            Batteries_V2.Init();
            return true;
        }
        catch (Exception ex) when (IsMissingDependencyException(ex))
        {
            PromptPackageDownload(ex);
            return false;
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (IsMissingDependencyException(e.Exception))
        {
            e.Handled = true;
            PromptPackageDownload(e.Exception);
            Shutdown(1);
        }
    }

    private static bool IsMissingDependencyException(Exception? ex)
    {
        while (ex is not null)
        {
            if (ex is DllNotFoundException or FileNotFoundException or BadImageFormatException)
                return true;

            ex = ex.InnerException;
        }
        return false;
    }

    private static void PromptPackageDownload(Exception ex)
    {
        bool needsVcRedist = ex.Message.Contains("e_sqlite3", StringComparison.OrdinalIgnoreCase) ||
                             ex.Message.Contains("vcruntime", StringComparison.OrdinalIgnoreCase);

        string packageName = needsVcRedist
            ? "Microsoft Visual C++ Redistributable (x64) / SQLite native package"
            : "Microsoft .NET 8.0 Desktop Runtime (x64)";

        string downloadUrl = needsVcRedist ? VcRedistDownloadUrl : DotNet8DesktopDownloadUrl;

        var result = MessageBox.Show(
            $"A required package is missing or failed to load:\n\n" +
            $"Package: {packageName}\n" +
            $"Details: {ex.Message}\n\n" +
            $"Would you like to open the download page now?",
            "ProLyric - Missing Required Package",
            MessageBoxButton.YesNo,
            MessageBoxImage.Error);

        if (result == MessageBoxResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(downloadUrl) { UseShellExecute = true });
            }
            catch
            {
                MessageBox.Show(
                    $"Could not open browser automatically. Please download from:\n{downloadUrl}",
                    "Download Package",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Window window)
        {
            WindowThemeHelper.ApplyPitchBlackTitleBar(window);
        }
    }
}
