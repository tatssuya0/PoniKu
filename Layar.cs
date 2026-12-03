using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PoniKu;

// Bagian jendela yang mengurus pindah layar mengikuti kursor
public partial class MainWindow
{
    private readonly TranslateTransform _luncur = new();
    private readonly DispatcherTimer _timerLayar = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private IntPtr _layar;
    private bool _pindah;

    private void SiapkanLayar()
    {
        Poni.RenderTransform = _luncur;
        _layar = LayarKursor();
        Tempatkan(_layar);
        _timerLayar.Tick += async (_, _) => await IkutiKursor();
        _timerLayar.Start();
    }

    private async Task IkutiKursor()
    {
        // Jangan pindah saat poni sedang dipakai
        if (_pindah || _disorot || _menarik || Poni.ContextMenu.IsOpen) return;

        var tujuan = LayarKursor();
        if (tujuan == _layar) return;
        _pindah = true;

        // Sembunyi ke atas, pindah, lalu turun lagi di layar baru
        var naik = new DoubleAnimation(-(Poni.ActualHeight + 8), TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        _luncur.BeginAnimation(TranslateTransform.YProperty, naik);
        await Task.Delay(200);

        _layar = tujuan;
        Tempatkan(tujuan);

        var turun = new DoubleAnimation(0, TimeSpan.FromMilliseconds(380))
        {
            EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut }
        };
        _luncur.BeginAnimation(TranslateTransform.YProperty, turun);
        _pindah = false;
    }

    private static IntPtr LayarKursor()
    {
        GetCursorPos(out var titik);
        return MonitorFromPoint(titik, 2); // 2 = layar terdekat
    }

    private void Tempatkan(IntPtr layar)
    {
        var info = new InfoLayar { Ukuran = Marshal.SizeOf<InfoLayar>() };
        if (!GetMonitorInfo(layar, ref info)) return;
        if (GetDpiForMonitor(layar, 0, out var dpi, out _) != 0) dpi = 96;

        // Dihitung dalam piksel asli, karena tiap layar bisa beda skala
        var lebar = (int)Math.Round(Width * dpi / 96.0);
        var x = info.Layar.Kiri + (info.Layar.Kanan - info.Layar.Kiri - lebar) / 2;
        var jendela = new WindowInteropHelper(this).Handle;

        // Dipanggil dua kali: Windows bisa menggeser jendela saat skalanya berubah
        for (var i = 0; i < 2; i++)
            SetWindowPos(jendela, new IntPtr(-1), x, info.Layar.Atas, 0, 0, 0x0001 | 0x0010);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Titik { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Kotak { public int Kiri, Atas, Kanan, Bawah; }

    [StructLayout(LayoutKind.Sequential)]
    private struct InfoLayar
    {
        public int Ukuran;
        public Kotak Layar;
        public Kotak AreaKerja;
        public uint Tanda;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Titik titik);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Titik titik, uint pilihan);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr layar, ref InfoLayar info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr layar, int jenis, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr jendela, IntPtr urutan, int x, int y, int lebar, int tinggi,
        uint pilihan);
}
