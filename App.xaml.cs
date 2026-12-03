using System.Windows;

namespace PoniKu;

public partial class App : System.Windows.Application
{
    private static Mutex? _kunci;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Cegah PoniKu terbuka dua kali
        _kunci = new Mutex(true, "PoniKuMutex", out var baru);
        if (!baru) Environment.Exit(0);
        base.OnStartup(e);
    }
}
