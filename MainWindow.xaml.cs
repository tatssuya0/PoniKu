using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;

namespace PoniKu;

public partial class MainWindow : Window
{
    private readonly CultureInfo _indonesia = new("id-ID");
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };

    private GlobalSystemMediaTransportControlsSessionManager? _manajer;
    private GlobalSystemMediaTransportControlsSession? _spotify;

    private bool _disorot, _memutar, _sedangCek;
    private DateTime _terakhirMemutar = DateTime.MinValue;
    private string _lagu = "";
    private int _cobaFoto;
    private string _tampilan = "";

    private bool _menarik;
    private double _bagianTarik;
    private TimeSpan _durasiLagu;
    private DateTime _tahanSampai = DateTime.MinValue;
    private List<BarisLirik> _lirik = new();

    // Satu warna aksen untuk irama dan garis waktu
    private readonly SolidColorBrush _aksen = new(Color.FromRgb(29, 185, 84));

    public MainWindow()
    {
        InitializeComponent();

        Besar1.Fill = Besar2.Fill = Besar3.Fill = Besar4.Fill = Besar5.Fill = _aksen;
        GarisProgres.Background = _aksen;
        Kecil1.Fill = Kecil2.Fill = Kecil3.Fill = Kecil4.Fill = _aksen;

        // Posisi diatur setelah jendela dibuat (lihat Layar.cs)
        SourceInitialized += (_, _) => SiapkanLayar();

        _timer.Tick += async (_, _) => await Perbarui();
        Loaded += async (_, _) =>
        {
            AturTampilan();
            await Perbarui();
            _timer.Start();
        };
    }

    // ---------- Jam dan Spotify ----------

    private async Task Perbarui()
    {
        var sekarang = DateTime.Now;
        JamKecil.Text = JamMini.Text = sekarang.ToString("HH:mm", CultureInfo.InvariantCulture);
        JamBesar.Text = sekarang.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        Tanggal.Text = sekarang.ToString("dddd, d MMMM yyyy", _indonesia);

        if (_sedangCek) return;
        _sedangCek = true;
        try
        {
            await CekSpotify();
        }
        catch (Exception ex)
        {
            // Spotify bisa saja baru ditutup; coba lagi di putaran berikutnya
            Console.WriteLine("Gagal membaca Spotify: " + ex.Message);
        }
        finally
        {
            _sedangCek = false;
        }
        AturTampilan();
    }

    private async Task CekSpotify()
    {
        _manajer ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

        _spotify = _manajer.GetSessions().FirstOrDefault(s =>
            s.SourceAppUserModelId.Contains("Spotify", StringComparison.OrdinalIgnoreCase));

        var memutar = _spotify?.GetPlaybackInfo().PlaybackStatus ==
                      GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        if (memutar) _terakhirMemutar = DateTime.Now;
        AturIrama(memutar);
        TombolPutar.Content = memutar ? "" : "";

        if (_spotify == null)
        {
            _lagu = "";
            _lirik = new();
            TulisLirik("");
            return;
        }

        AturProgres(_spotify, memutar);

        var info = await _spotify.TryGetMediaPropertiesAsync();
        var lagu = info.Title + "|" + info.Artist;
        if (lagu != _lagu)
        {
            _lagu = lagu;
            _cobaFoto = 4; // foto album kadang telat, jadi dibaca beberapa kali
            Judul.Text = info.Title;
            Penyanyi.Text = info.Artist;
            AnimasiLaguBaru();
            _lirik = new();
            TulisLirik("");
            _ = AmbilLirik(info.Title, info.Artist, lagu);
            AlbumKecil.Background = AlbumBesar.Background = new SolidColorBrush(Color.FromRgb(51, 51, 51));
        }

        if (_cobaFoto > 0 && info.Thumbnail != null)
        {
            _cobaFoto--;
            using var sumber = await info.Thumbnail.OpenReadAsync();
            using var memori = new MemoryStream();
            await sumber.AsStreamForRead().CopyToAsync(memori);
            memori.Position = 0;

            var gambar = new BitmapImage();
            gambar.BeginInit();
            gambar.CacheOption = BitmapCacheOption.OnLoad;
            gambar.StreamSource = memori;
            gambar.EndInit();
            gambar.Freeze();

            AlbumKecil.Background = AlbumBesar.Background =
                new ImageBrush(gambar) { Stretch = Stretch.UniformToFill };
            GantiWarna(AmbilWarna(gambar));
        }
    }

    // ---------- Tampilan dan animasi ----------

    private void AturTampilan()
    {
        // Setelah di-pause, tampilan musik kecil bertahan 5 detik
        var adaMusik = _spotify != null && (DateTime.Now - _terakhirMemutar).TotalSeconds < 5;

        string tampilan;
        if (_disorot) tampilan = _spotify != null ? "musik" : "jamBesar";
        else if (!adaMusik) tampilan = "jam";
        else tampilan = MenuLirik.IsChecked && _lirik.Count > 0 ? "miniLirik" : "mini";

        if (tampilan == _tampilan) return;
        var tetapMini = _tampilan.StartsWith("mini") && tampilan.StartsWith("mini");
        _tampilan = tampilan;

        var (lebar, tinggi) = tampilan switch
        {
            "musik" => (360.0, 144.0),
            "jamBesar" => (290.0, 80.0),
            "mini" => (230.0, 32.0),
            "miniLirik" => (440.0, 32.0),
            _ => (160.0, 32.0)
        };

        Ubah(Poni, WidthProperty, lebar);
        Ubah(Poni, HeightProperty, tinggi);

        if (tetapMini) return;

        Pudar(LapisanJam, tampilan == "jam");
        Pudar(LapisanMini, tampilan.StartsWith("mini"));
        Pudar(LapisanJamBesar, tampilan == "jamBesar");
        Pudar(LapisanMusik, tampilan == "musik");
    }

    private static void Ubah(FrameworkElement elemen, DependencyProperty sifat, double tujuan)
    {
        // Sedikit membal di akhir supaya terasa halus
        var animasi = new DoubleAnimation(tujuan, TimeSpan.FromMilliseconds(420))
        {
            EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut }
        };
        elemen.BeginAnimation(sifat, animasi);
    }

    private static void Pudar(UIElement lapisan, bool tampil)
    {
        if (tampil) lapisan.Visibility = Visibility.Visible;
        lapisan.IsHitTestVisible = tampil;

        var animasi = new DoubleAnimation(tampil ? 1 : 0, TimeSpan.FromMilliseconds(tampil ? 280 : 120))
        {
            BeginTime = TimeSpan.FromMilliseconds(tampil ? 100 : 0)
        };
        if (!tampil)
            animasi.Completed += (_, _) =>
            {
                if (!lapisan.IsHitTestVisible) lapisan.Visibility = Visibility.Hidden;
            };
        lapisan.BeginAnimation(OpacityProperty, animasi);
    }

    private void AturIrama(bool memutar)
    {
        if (memutar == _memutar) return;
        _memutar = memutar;

        // Foto album membesar saat diputar, mengecil saat di-pause
        var ukuran = memutar ? 1.0 : 0.88;
        var membal = new DoubleAnimation(ukuran, TimeSpan.FromMilliseconds(450))
        {
            EasingFunction = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut }
        };
        SkalaAlbum.BeginAnimation(ScaleTransform.ScaleXProperty, membal);
        SkalaAlbum.BeginAnimation(ScaleTransform.ScaleYProperty, membal);

        ScaleTransform[] batang =
        {
            Irama1, Irama2, Irama3, Irama4,
            SkalaBesar1, SkalaBesar2, SkalaBesar3, SkalaBesar4, SkalaBesar5
        };
        int[] kecepatan = { 420, 310, 500, 360, 380, 520, 290, 450, 340 };

        for (var i = 0; i < batang.Length; i++)
        {
            DoubleAnimation? animasi = null;
            if (memutar)
                animasi = new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(kecepatan[i]))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
            batang[i].BeginAnimation(ScaleTransform.ScaleYProperty, animasi);
        }
    }

    private void AturProgres(GlobalSystemMediaTransportControlsSession sesi, bool memutar)
    {
        var waktu = sesi.GetTimelineProperties();
        var durasi = waktu.EndTime - waktu.StartTime;
        var posisi = waktu.Position - waktu.StartTime;

        // Windows tidak memperbarui posisi terus-menerus, jadi dihitung sendiri
        if (memutar) posisi += DateTimeOffset.Now - waktu.LastUpdatedTime;
        if (posisi < TimeSpan.Zero) posisi = TimeSpan.Zero;
        if (posisi > durasi) posisi = durasi;

        _durasiLagu = durasi;

        if (!_menarik && DateTime.Now >= _tahanSampai) PerbaruiLirik(posisi);

        // Jangan ditimpa saat sedang ditarik, atau sesaat setelah dilepas
        if (_menarik || DateTime.Now < _tahanSampai) return;

        var bagian = durasi.TotalSeconds > 0 ? posisi.TotalSeconds / durasi.TotalSeconds : 0;
        var halus = TimeSpan.FromMilliseconds(500);
        IsiProgres.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(bagian, halus));
        PosisiBulat.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(bagian * AreaGeser.ActualWidth, halus));

        PosisiTeks.Text = posisi.ToString(@"m\:ss");
        DurasiTeks.Text = durasi.ToString(@"m\:ss");
    }

    private void AnimasiLaguBaru()
    {
        var halus = new CubicEase { EasingMode = EasingMode.EaseOut };
        var durasi = TimeSpan.FromMilliseconds(450);
        GeserInfo.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(30, 0, durasi) { EasingFunction = halus });
        InfoLagu.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, durasi));
        AlbumBesar.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, durasi));
        AlbumKecil.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, durasi));
    }

    // Cari warna paling mencolok dari foto album
    private static Color AmbilWarna(BitmapSource gambar)
    {
        var data = new FormatConvertedBitmap(gambar, PixelFormats.Bgra32, null, 0);
        int lebar = data.PixelWidth, tinggi = data.PixelHeight;
        var piksel = new byte[lebar * tinggi * 4];
        data.CopyPixels(piksel, lebar * 4, 0);

        double r = 0, g = 0, b = 0, total = 0;
        for (var i = 0; i < piksel.Length; i += 4 * 7)
        {
            byte biru = piksel[i], hijau = piksel[i + 1], merah = piksel[i + 2];
            var maks = Math.Max(merah, Math.Max(hijau, biru));
            var min = Math.Min(merah, Math.Min(hijau, biru));
            double bobot = (maks - min) * (maks - min) + 1;
            r += merah * bobot;
            g += hijau * bobot;
            b += biru * bobot;
            total += bobot;
        }
        if (total == 0) return Color.FromRgb(29, 185, 84);
        r /= total; g /= total; b /= total;

        // Terangkan supaya tetap kelihatan di latar hitam
        var terang = Math.Max(r, Math.Max(g, b));
        if (terang < 1) return Colors.White;
        var kali = 230 / terang;
        return Color.FromRgb((byte)Math.Min(255, r * kali), (byte)Math.Min(255, g * kali),
            (byte)Math.Min(255, b * kali));
    }

    private void GantiWarna(Color warna)
    {
        var durasi = TimeSpan.FromMilliseconds(600);
        _aksen.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(warna, durasi));
        Cahaya.BeginAnimation(GradientStop.ColorProperty,
            new ColorAnimation(Color.FromArgb(90, warna.R, warna.G, warna.B), durasi));
    }

    // ---------- Lirik ----------

    private async Task AmbilLirik(string judul, string penyanyi, string lagu)
    {
        if (!MenuLirik.IsChecked) return;
        try
        {
            await Task.Delay(800); // tunggu durasi lagu baru terbaca
            if (lagu != _lagu) return;
            var hasil = await Lirik.Cari(judul, penyanyi, () => _durasiLagu.TotalSeconds);
            if (lagu == _lagu) _lirik = hasil; // abaikan kalau lagunya sudah ganti
        }
        catch (Exception ex)
        {
            Console.WriteLine("Lirik tidak bisa diambil: " + ex.Message);
        }
    }

    private void PerbaruiLirik(TimeSpan posisi)
    {
        if (!MenuLirik.IsChecked || _lirik.Count == 0)
        {
            TulisLirik("");
            return;
        }
        var baris = _lirik.LastOrDefault(b => b.Waktu <= posisi);
        TulisLirik(string.IsNullOrEmpty(baris?.Teks) ? "\u266A" : baris.Teks);
    }

    private void TulisLirik(string teks)
    {
        if (LirikMini.Text == teks) return;
        LirikMini.Text = LirikBesar.Text = teks;

        // Baris baru melayang naik sambil muncul
        var durasi = TimeSpan.FromMilliseconds(350);
        var naik = new DoubleAnimation(10, 0, durasi) { EasingFunction = new CubicEase() };
        GeserLirikMini.BeginAnimation(TranslateTransform.YProperty, naik);
        GeserLirikBesar.BeginAnimation(TranslateTransform.YProperty, naik);
        var muncul = new DoubleAnimation(0, 1, durasi);
        LirikMini.BeginAnimation(OpacityProperty, muncul);
        LirikBesar.BeginAnimation(OpacityProperty, muncul);
    }

    private void Lirik_Click(object sender, RoutedEventArgs e)
    {
        if (!MenuLirik.IsChecked) TulisLirik("");
        else _lagu = ""; // paksa lirik diambil ulang
        AturTampilan();
    }

    // ---------- Tarik garis waktu ----------

    private void Geser_Mulai(object sender, MouseButtonEventArgs e)
    {
        if (_spotify == null || _durasiLagu <= TimeSpan.Zero) return;
        _menarik = true;
        AreaGeser.CaptureMouse();
        TampilkanTarikan(e.GetPosition(AreaGeser).X);
    }

    private void Geser_Gerak(object sender, MouseEventArgs e)
    {
        if (_menarik) TampilkanTarikan(e.GetPosition(AreaGeser).X);
    }

    private void TampilkanTarikan(double x)
    {
        var lebar = AreaGeser.ActualWidth;
        if (lebar <= 0) return;
        _bagianTarik = Math.Clamp(x / lebar, 0, 1);

        // Matikan animasi dulu supaya garisnya langsung mengikuti kursor
        IsiProgres.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        PosisiBulat.BeginAnimation(TranslateTransform.XProperty, null);
        IsiProgres.ScaleX = _bagianTarik;
        PosisiBulat.X = _bagianTarik * lebar;
        PosisiTeks.Text = (_durasiLagu * _bagianTarik).ToString(@"m\:ss");
    }

    private async void Geser_Selesai(object sender, MouseButtonEventArgs e)
    {
        if (!_menarik) return;
        var tujuan = _durasiLagu * _bagianTarik;
        _tahanSampai = DateTime.Now.AddSeconds(1.5);
        AreaGeser.ReleaseMouseCapture();

        if (_spotify != null)
        {
            var mulai = _spotify.GetTimelineProperties().StartTime;
            await _spotify.TryChangePlaybackPositionAsync((mulai + tujuan).Ticks);
        }
    }

    private void Geser_Lepas(object sender, MouseEventArgs e)
    {
        _menarik = false;
        if (!Poni.IsMouseOver)
        {
            _disorot = false;
            AturTampilan();
        }
    }

    // ---------- Kejadian dari mouse ----------

    private void Poni_MouseEnter(object sender, MouseEventArgs e)
    {
        _disorot = true;
        AturTampilan();
    }

    private void Poni_MouseLeave(object sender, MouseEventArgs e)
    {
        if (_menarik) return; // jangan mengecil saat masih menarik
        _disorot = false;
        AturTampilan();
    }

    private async void Sebelumnya_Click(object sender, RoutedEventArgs e)
    {
        if (_spotify != null) await _spotify.TrySkipPreviousAsync();
    }

    private async void Putar_Click(object sender, RoutedEventArgs e)
    {
        if (_spotify != null) await _spotify.TryTogglePlayPauseAsync();
    }

    private async void Berikutnya_Click(object sender, RoutedEventArgs e)
    {
        if (_spotify != null) await _spotify.TrySkipNextAsync();
    }

    private void Keluar_Click(object sender, RoutedEventArgs e) => Close();
}
