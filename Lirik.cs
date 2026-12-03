using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PoniKu;

public record BarisLirik(TimeSpan Waktu, string Teks);

// Mengambil lirik berwaktu dari LRCLIB (gratis, tanpa akun)
public static class Lirik
{
    private static readonly HttpClient Web = BuatWeb();

    private static HttpClient BuatWeb()
    {
        var web = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        web.DefaultRequestHeaders.UserAgent.ParseAdd("PoniKu/0.5");
        return web;
    }

    public static async Task<List<BarisLirik>> Cari(string judul, string penyanyi, Func<double> durasiDetik)
    {
        var alamat = "https://lrclib.net/api/search?track_name=" + Uri.EscapeDataString(judul) +
                     "&artist_name=" + Uri.EscapeDataString(penyanyi);
        using var dokumen = JsonDocument.Parse(await Web.GetStringAsync(alamat));

        // Pilih versi yang durasinya paling mirip, supaya liriknya pas
        var durasi = durasiDetik();
        string? terbaik = null;
        var selisihTerbaik = 5.0;
        foreach (var lagu in dokumen.RootElement.EnumerateArray())
        {
            if (!lagu.TryGetProperty("syncedLyrics", out var lirik) || lirik.ValueKind != JsonValueKind.String)
                continue;
            if (!lagu.TryGetProperty("duration", out var d) || d.ValueKind != JsonValueKind.Number)
                continue;
            var selisih = Math.Abs(d.GetDouble() - durasi);
            if (selisih < selisihTerbaik)
            {
                selisihTerbaik = selisih;
                terbaik = lirik.GetString();
            }
        }
        return Pecah(terbaik ?? "");
    }

    // Format tiap baris: [menit:detik] teks
    private static List<BarisLirik> Pecah(string teks)
    {
        var hasil = new List<BarisLirik>();
        foreach (var baris in teks.Split('\n'))
        {
            var cocok = Regex.Match(baris, @"^\[(\d+):(\d+(?:\.\d+)?)\](.*)$", RegexOptions.None);
            if (!cocok.Success) continue;
            var menit = int.Parse(cocok.Groups[1].Value, CultureInfo.InvariantCulture);
            var detik = double.Parse(cocok.Groups[2].Value, CultureInfo.InvariantCulture);
            hasil.Add(new BarisLirik(TimeSpan.FromSeconds(menit * 60 + detik), cocok.Groups[3].Value.Trim()));
        }
        return hasil;
    }
}
