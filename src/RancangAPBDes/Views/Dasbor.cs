using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>
/// Dasbor Beranda: ringkasan skenario aktif dalam bentuk kartu angka, diagram batang, diagram donat, dan daftar
/// kegiatan terbesar. Semua teks berada di atas latar putih/hijau tua agar kontras tetap tinggi; batang dan donat
/// hanya berupa warna (angkanya ditulis di sampingnya), sehingga tidak ada teks yang menimpa grafik.
/// </summary>
public class Dasbor : StackPanel
{
    /// <summary>Warna seri grafik (cukup berbeda satu sama lain, juga untuk buta warna merah-hijau sebagian).</summary>
    public static readonly Color[] Palet =
    {
        C("#1F4E79"), C("#2E7D32"), C("#D9822B"), C("#6A3D9A"), C("#00838F"),
        C("#B03A2E"), C("#7D6608"), C("#546E7A"), C("#AD1457"), C("#4E342E"),
    };

    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    static Brush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    static Brush R(string kunci) => (Brush)Application.Current.FindResource(kunci);
    static readonly Brush Lintasan = B(C("#E4EAE6"));

    readonly AppState S = AppState.Instance;
    readonly Action<string> _perintah;
    readonly Action _kePeringatan;
    readonly List<Grid> _barisDua = new();
    UniformGrid? _kpi;

    /// <summary>Jumlah kartu angka & grafik yang tampil (untuk uji).</summary>
    public int JumlahGrafik { get; private set; }

    public Dasbor(Action<string> perintah, Action kePeringatan)
    {
        _perintah = perintah;
        _kePeringatan = kePeringatan;
        SizeChanged += (_, e) => { if (Math.Abs(e.NewSize.Width - e.PreviousSize.Width) > 1) AturLebar(e.NewSize.Width); };
    }

    public void Isi(int langkahSelesai, int langkahTotal)
    {
        Children.Clear();
        _barisDua.Clear();
        JumlahGrafik = 0;
        var info = S.SkenarioAktif; var h = S.Hasil; var d = S.Data;
        if (info == null || h == null || d == null) return;

        Children.Add(Pita(info, h, langkahSelesai, langkahTotal));
        Children.Add(KartuAngka(h));

        bool adaBelanja = h.TotalBelanja > 0, adaDana = h.PerSumberDana.Any(x => x.Pagu > 0);
        if (!adaBelanja && !adaDana)
        {
            Children.Add(Kotak("Grafik", "Grafik akan tampil setelah pendapatan dan belanja diisi.",
                Teks("Mulai dari Langkah Kerja di bawah: isi Kegiatan, Pendapatan, lalu RAB Belanja.", redup: true)));
            AturLebar(ActualWidth);
            return;
        }
        Children.Add(Dua(
            Kotak("Belanja per Bidang", $"Total {Kalkulasi.Rp(h.TotalBelanja)} · {h.JumlahKegiatan} kegiatan", GrafikBidang(h)),
            Kotak("Komposisi Dana per Sumber Dana", "Pagu = pendapatan + penerimaan pembiayaan", Donat(h))));
        Children.Add(Dua(
            Kotak("Serapan Sumber Dana", "Dipakai dibanding pagu · klik untuk melihat dipakai di kegiatan apa", GrafikSerapan(h)),
            Kotak("10 Kegiatan Terbesar", "Klik kegiatan untuk membukanya", GrafikKegiatan(d, h))));
        Children.Add(Dua(
            Kotak("Belanja per Jenis", "Kelompok rekening belanja (5.1 – 5.4)", GrafikJenis(d)),
            Kotak("Kesehatan Anggaran", "Hasil pemeriksaan otomatis", Kesehatan(d, h))));
        AturLebar(ActualWidth);
    }

    // ------------------------------------------------------------------ tata letak responsif

    void AturLebar(double lebar)
    {
        if (lebar <= 0) return;
        bool sempit = lebar < 860;
        foreach (var g in _barisDua)
        {
            var a = g.Children[0]; var b = g.Children[1];
            g.ColumnDefinitions[1].Width = sempit ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            Grid.SetColumn(b, sempit ? 0 : 1); Grid.SetRow(b, sempit ? 1 : 0);
            ((FrameworkElement)a).Margin = new Thickness(0, 0, sempit ? 0 : 6, 12);
            ((FrameworkElement)b).Margin = new Thickness(sempit ? 0 : 6, 0, 0, 12);
        }
        if (_kpi != null) _kpi.Columns = lebar >= 1050 ? 5 : lebar >= 640 ? 3 : 2;
    }

    Grid Dua(FrameworkElement a, FrameworkElement b)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.Children.Add(a); g.Children.Add(b);
        Grid.SetColumn(b, 1);
        _barisDua.Add(g);
        return g;
    }

    // ------------------------------------------------------------------ pita judul

    FrameworkElement Pita(SkenarioInfo info, HasilHitung h, int selesai, int total)
    {
        var putih = Brushes.White;
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var kiri = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        kiri.Children.Add(new TextBlock { Text = $"APBDes {info.Tahun}  ·  {info.Nama}", FontSize = Huruf.Besar, FontWeight = FontWeights.SemiBold, Foreground = putih, TextWrapping = TextWrapping.Wrap });
        var desa = string.IsNullOrWhiteSpace(S.Desa.NamaDesa) ? "Nama desa belum diisi" : (S.Desa.NamaDesa.Trim().StartsWith("Desa ", StringComparison.OrdinalIgnoreCase) ? S.Desa.NamaDesa.Trim() : $"Desa {S.Desa.NamaDesa.Trim()}") + (string.IsNullOrWhiteSpace(S.Desa.Kecamatan) ? "" : $", Kec. {S.Desa.Kecamatan}");
        kiri.Children.Add(new TextBlock
        {
            Text = $"{desa}  ·  {(info.IsFinal ? "Sudah diposting" : "Draft (masih bisa diubah)")}  ·  diubah {info.Diubah:dd MMM yyyy HH:mm}",
            Foreground = putih, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0)
        });
        // Kemajuan langkah kerja.
        var maju = new Grid { Height = 8, Margin = new Thickness(0, 10, 0, 0), MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left, Width = 420 };
        maju.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, selesai), GridUnitType.Star) });
        maju.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.001, total - selesai), GridUnitType.Star) });
        var isi = new Border { Background = putih, CornerRadius = new CornerRadius(4, 0, 0, 4) };
        var sisa = new Border { Background = B(C("#4F8A55")), CornerRadius = new CornerRadius(0, 4, 4, 0) };
        Grid.SetColumn(sisa, 1);
        maju.Children.Add(isi); maju.Children.Add(sisa);
        kiri.Children.Add(maju);
        kiri.Children.Add(new TextBlock { Text = $"Langkah kerja: {selesai} dari {total} selesai", Foreground = putih, FontSize = Huruf.Kecil, Margin = new Thickness(0, 4, 0, 0) });
        g.Children.Add(kiri);

        // Status pemeriksaan.
        int salah = h.JumlahKesalahan, perhatian = h.Peringatan.Count(p => p.Level == "Perhatian");
        var (ikon, teks, warna) = salah > 0 ? ("✖", $"{salah} kesalahan perlu diperbaiki", "Merah")
            : h.SisaAnggaran < 0 ? ("✖", "Belanja melebihi dana", "Merah")
            : perhatian > 0 ? ("⚠", $"Seimbang · {perhatian} perhatian", "Kuning")
            : ("✔", "Seimbang, tidak ada kesalahan", "Hijau");
        var tombol = new Button
        {
            Content = new TextBlock { Text = $"{ikon}  {teks}", FontWeight = FontWeights.SemiBold, Foreground = R(warna), TextWrapping = TextWrapping.Wrap, MaxWidth = 260 },
            Background = putih, BorderBrush = putih, Padding = new Thickness(14, 8, 14, 8), VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(16, 0, 0, 0), Cursor = Cursors.Hand, ToolTip = "Lihat daftar peringatan dan solusinya"
        };
        tombol.Click += (_, _) => _kePeringatan();
        Grid.SetColumn(tombol, 1);
        g.Children.Add(tombol);

        return new Border { Background = R("Primer"), CornerRadius = new CornerRadius(6), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 12), Child = g };
    }

    // ------------------------------------------------------------------ kartu angka

    FrameworkElement KartuAngka(HasilHitung h)
    {
        _kpi = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, -12, 0) };
        var dana = h.TotalPendapatan + h.PenerimaanPembiayaan;
        var dipakai = h.TotalBelanja + h.PengeluaranPembiayaan;
        _kpi.Children.Add(Kpi("Pendapatan", h.TotalPendapatan, $"{h.PerSumberDana.Count(x => x.Pagu > 0)} sumber dana", Palet[1], null));
        _kpi.Children.Add(Kpi("Belanja", h.TotalBelanja, $"{h.JumlahKegiatan} kegiatan", Palet[0], dana == 0 ? null : (double)(h.TotalBelanja / dana)));
        _kpi.Children.Add(Kpi(h.Surplus >= 0 ? "Surplus" : "Defisit", Math.Abs(h.Surplus), "pendapatan − belanja", h.Surplus >= 0 ? Palet[4] : Palet[2], null, h.Surplus < 0 ? "Kuning" : null));
        _kpi.Children.Add(Kpi("Pembiayaan Netto", h.PembiayaanNetto, "penerimaan − pengeluaran", Palet[3], null));
        var s = h.SisaAnggaran;
        _kpi.Children.Add(Kpi(s < 0 ? "Kekurangan Dana" : s == 0 ? "Anggaran Seimbang" : "Belum Dialokasikan", Math.Abs(s),
            s < 0 ? "belanja melebihi dana" : s == 0 ? "dana = belanja" : "sisa dana belum dipakai", s < 0 ? Palet[5] : s == 0 ? Palet[1] : Palet[7],
            dana == 0 ? null : (double)(dipakai / dana), s < 0 ? "Merah" : s == 0 ? "Hijau" : null));
        JumlahGrafik += 5;
        return _kpi;
    }

    FrameworkElement Kpi(string judul, decimal nilai, string ket, Color aksen, double? rasio, string? warnaAngka = null)
    {
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = judul.ToUpperInvariant(), FontSize = Huruf.Kecil, FontWeight = FontWeights.SemiBold, Foreground = R("WarnaRedup"), TextWrapping = TextWrapping.Wrap });
        var angka = new TextBlock { Text = Kalkulasi.Rp(nilai), FontSize = Huruf.Besar, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 2) };
        if (warnaAngka != null) angka.Foreground = R(warnaAngka);
        sp.Children.Add(angka);
        sp.Children.Add(new TextBlock { Text = ket, FontSize = Huruf.Kecil, Foreground = R("WarnaRedup"), TextWrapping = TextWrapping.Wrap });
        if (rasio is double r)
        {
            sp.Children.Add(Batang(Math.Min(1, r), r > 1.0000001 ? B(Palet[5]) : B(aksen), 6, new Thickness(0, 8, 0, 0)));
            sp.Children.Add(new TextBlock { Text = $"{r * 100:0.#}% dari total dana", FontSize = Huruf.Kecil, Foreground = R("WarnaRedup"), Margin = new Thickness(0, 3, 0, 0) });
        }
        return new Border
        {
            Background = Brushes.White, BorderBrush = R("Garis"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Margin = new Thickness(0, 0, 12, 12), Padding = new Thickness(14, 10, 12, 12),
            Child = new DockPanel
            {
                Children =
                {
                    new Border { Width = 4, CornerRadius = new CornerRadius(2), Background = B(aksen), Margin = new Thickness(0, 0, 12, 0) },
                    sp
                }
            }
        };
    }

    // ------------------------------------------------------------------ kotak grafik

    FrameworkElement Kotak(string judul, string sub, FrameworkElement isi)
    {
        JumlahGrafik++;
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock { Text = judul, FontSize = Huruf.Judul, FontWeight = FontWeights.SemiBold, Foreground = R("PrimerGelap"), TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new TextBlock { Text = sub, FontSize = Huruf.Kecil, Foreground = R("WarnaRedup"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 10) });
        sp.Children.Add(isi);
        return new Border
        {
            Background = Brushes.White, BorderBrush = R("Garis"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Padding = new Thickness(16, 12, 16, 14), Margin = new Thickness(0, 0, 0, 12), Child = sp
        };
    }

    static TextBlock Teks(string t, bool redup = false, bool tebal = false, double? ukuran = null, TextAlignment rata = TextAlignment.Left) => new()
    {
        Text = t, TextWrapping = TextWrapping.Wrap, TextAlignment = rata,
        FontWeight = tebal ? FontWeights.SemiBold : FontWeights.Normal,
        FontSize = ukuran ?? Huruf.Isi,
        Foreground = R(redup ? "WarnaRedup" : "TeksUtama")
    };

    /// <summary>Batang mendatar: bagian berwarna sepanjang <paramref name="porsi"/> (0..1) di atas lintasan abu-abu.</summary>
    static Grid Batang(double porsi, Brush warna, double tinggi, Thickness margin)
    {
        porsi = Math.Clamp(porsi, 0, 1);
        var g = new Grid { Height = tinggi, Margin = margin };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, porsi), GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 1 - porsi), GridUnitType.Star) });
        var latar = new Border { Background = Lintasan, CornerRadius = new CornerRadius(tinggi / 2) };
        Grid.SetColumnSpan(latar, 2);
        g.Children.Add(latar);
        if (porsi > 0) g.Children.Add(new Border { Background = warna, CornerRadius = new CornerRadius(tinggi / 2), MinWidth = 3 });
        return g;
    }

    /// <summary>Satu baris grafik: label di atas, batang, angka di kanan.</summary>
    static FrameworkElement BarisGrafik(string label, string angka, double porsi, Brush warna, string? tip = null, Action? klik = null, Brush? warnaAngka = null)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 9), Background = Brushes.White };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var l = Teks(label);
        l.Margin = new Thickness(0, 0, 10, 3);
        g.Children.Add(l);
        var a = Teks(angka, tebal: true, rata: TextAlignment.Right);
        a.VerticalAlignment = VerticalAlignment.Bottom; a.Margin = new Thickness(0, 0, 0, 3);
        if (warnaAngka != null) a.Foreground = warnaAngka;
        Grid.SetColumn(a, 1);
        g.Children.Add(a);
        var b = Batang(porsi, warna, 10, new Thickness(0));
        Grid.SetRow(b, 1); Grid.SetColumnSpan(b, 2);
        g.Children.Add(b);
        if (tip != null) g.ToolTip = tip;
        if (klik != null)
        {
            g.Cursor = Cursors.Hand;
            g.MouseEnter += (_, _) => g.Background = R("PrimerMuda");
            g.MouseLeave += (_, _) => g.Background = Brushes.White;
            g.MouseLeftButtonUp += (_, _) => klik();
        }
        return g;
    }

    // ------------------------------------------------------------------ grafik

    FrameworkElement GrafikBidang(HasilHitung h)
    {
        var sp = new StackPanel();
        var daftar = h.PerBidang.Where(b => b.Jumlah != 0).ToList();
        if (daftar.Count == 0) { sp.Children.Add(Teks("Belum ada belanja.", redup: true)); return sp; }
        var maks = daftar.Max(b => b.Jumlah);
        foreach (var b in daftar)
        {
            int.TryParse(b.Kode, out var n);
            var warna = B(Palet[Math.Max(0, n - 1) % Palet.Length]);
            sp.Children.Add(BarisGrafik($"{b.Kode}. {b.Nama.Replace("Bidang ", "", StringComparison.OrdinalIgnoreCase)}",
                $"{Kalkulasi.Ringkas(b.Jumlah)}  ·  {b.Persen:0.#}%", maks == 0 ? 0 : (double)(b.Jumlah / maks), warna,
                $"{b.Nama}: {Kalkulasi.Rp(b.Jumlah)} ({b.Persen:0.##}% belanja), {b.JumlahKegiatan} kegiatan"));
        }
        return sp;
    }

    FrameworkElement Donat(HasilHitung h)
    {
        var daftar = h.PerSumberDana.Where(x => x.Pagu > 0).OrderByDescending(x => x.Pagu).ToList();
        var total = daftar.Sum(x => x.Pagu);
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition());
        if (total <= 0) { g.Children.Add(Teks("Belum ada pendapatan.", redup: true)); return g; }

        const double uk = 172, tebal = 30;
        var kanvas = new Grid { Width = uk, Height = uk, Margin = new Thickness(0, 0, 18, 0), VerticalAlignment = VerticalAlignment.Top };
        double sudut = -90;
        for (int i = 0; i < daftar.Count; i++)
        {
            var porsi = (double)(daftar[i].Pagu / total);
            var p = Irisan(uk / 2, uk / 2 - tebal / 2, sudut, porsi * 360, tebal, B(Palet[i % Palet.Length]));
            p.ToolTip = $"{daftar[i].Kode} – {daftar[i].Nama}: {Kalkulasi.Rp(daftar[i].Pagu)} ({porsi * 100:0.#}%)";
            kanvas.Children.Add(p);
            sudut += porsi * 360;
        }
        var tengah = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Width = uk - 2 * tebal - 8 };
        tengah.Children.Add(Teks("Total dana", redup: true, ukuran: Huruf.Kecil, rata: TextAlignment.Center));
        tengah.Children.Add(Teks(Kalkulasi.Ringkas(total), tebal: true, ukuran: Huruf.Judul, rata: TextAlignment.Center));
        kanvas.Children.Add(tengah);
        g.Children.Add(kanvas);

        var legenda = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < daftar.Count; i++)
        {
            var x = daftar[i];
            var baris = new Grid { Margin = new Thickness(0, 0, 0, 6), Background = Brushes.White, Cursor = Cursors.Hand, ToolTip = $"{x.Nama} – klik untuk melihat dipakai di kegiatan apa saja" };
            baris.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            baris.ColumnDefinitions.Add(new ColumnDefinition());
            baris.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            baris.Children.Add(new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Background = B(Palet[i % Palet.Length]), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left });
            var nama = Teks($"{x.Kode}  {x.Nama}");
            nama.Margin = new Thickness(0, 0, 8, 0);
            Grid.SetColumn(nama, 1); baris.Children.Add(nama);
            var nilai = Teks($"{x.Pagu / total * 100:0.#}%", tebal: true, rata: TextAlignment.Right);
            Grid.SetColumn(nilai, 2); baris.Children.Add(nilai);
            var kode = x.Kode;
            baris.MouseEnter += (_, _) => baris.Background = R("PrimerMuda");
            baris.MouseLeave += (_, _) => baris.Background = Brushes.White;
            baris.MouseLeftButtonUp += (_, _) => _perintah("sd:" + (kode == "(kosong)" ? "" : kode));
            legenda.Children.Add(baris);
        }
        Grid.SetColumn(legenda, 1);
        g.Children.Add(legenda);
        return g;
    }

    /// <summary>Irisan donat (busur tebal) mulai <paramref name="mulai"/> derajat sepanjang <paramref name="sapuan"/> derajat.</summary>
    static Shape Irisan(double pusat, double jari, double mulai, double sapuan, double tebal, Brush warna)
    {
        if (sapuan >= 359.99)
            return new Ellipse { Width = jari * 2, Height = jari * 2, Stroke = warna, StrokeThickness = tebal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var celah = sapuan > 3 ? 0.8 : 0; // celah tipis antar-irisan
        double a0 = (mulai + celah / 2) * Math.PI / 180, a1 = (mulai + sapuan - celah / 2) * Math.PI / 180;
        var p0 = new Point(pusat + jari * Math.Cos(a0), pusat + jari * Math.Sin(a0));
        var p1 = new Point(pusat + jari * Math.Cos(a1), pusat + jari * Math.Sin(a1));
        var fig = new PathFigure { StartPoint = p0, IsClosed = false };
        fig.Segments.Add(new ArcSegment(p1, new Size(jari, jari), 0, sapuan - celah > 180, SweepDirection.Clockwise, true));
        var geo = new PathGeometry(); geo.Figures.Add(fig);
        return new Path { Data = geo, Stroke = warna, StrokeThickness = tebal, StrokeStartLineCap = PenLineCap.Flat, StrokeEndLineCap = PenLineCap.Flat };
    }

    FrameworkElement GrafikSerapan(HasilHitung h)
    {
        var sp = new StackPanel();
        var daftar = h.PerSumberDana.Where(x => x.Pagu != 0 || x.Dipakai != 0).ToList();
        if (daftar.Count == 0) { sp.Children.Add(Teks("Belum ada sumber dana.", redup: true)); return sp; }
        for (int i = 0; i < daftar.Count; i++)
        {
            var x = daftar[i];
            var porsi = x.Pagu == 0 ? 1 : (double)(x.Dipakai / x.Pagu);
            var lebih = x.Kurang;
            var angka = lebih ? $"KURANG {Kalkulasi.Ringkas(-x.Sisa)}" : $"{Kalkulasi.Ringkas(x.Dipakai)} / {Kalkulasi.Ringkas(x.Pagu)}  ·  {x.Persen:0.#}%";
            var kode = x.Kode;
            sp.Children.Add(BarisGrafik($"{x.Kode}  {x.Nama}", angka, porsi, lebih ? B(Palet[5]) : B(Palet[1]), x.Keterangan,
                () => _perintah("sd:" + (kode == "(kosong)" ? "" : kode)), lebih ? R("Merah") : null));
        }
        return sp;
    }

    FrameworkElement GrafikKegiatan(DataSkenario d, HasilHitung h)
    {
        var sp = new StackPanel();
        var daftar = d.Kegiatan.Where(k => k.Total > 0).OrderByDescending(k => k.Total).Take(10).ToList();
        if (daftar.Count == 0) { sp.Children.Add(Teks("Belum ada kegiatan dengan RAB.", redup: true)); return sp; }
        var maks = daftar[0].Total;
        foreach (var k in daftar)
        {
            int.TryParse(k.Kode.Split('.')[0], out var n);
            var kode = k.Kode;
            var persen = h.TotalBelanja == 0 ? 0 : k.Total / h.TotalBelanja * 100;
            sp.Children.Add(BarisGrafik($"{k.Kode}  {k.Nama}", Kalkulasi.Ringkas(k.Total), (double)(k.Total / maks), B(Palet[Math.Max(0, n - 1) % Palet.Length]),
                $"{k.Kode} {k.Nama}\n{Kalkulasi.Rp(k.Total)} ({persen:0.#}% belanja) · {k.KomposisiSumberDana}", () => _perintah("cari:" + kode)));
        }
        return sp;
    }

    FrameworkElement GrafikJenis(DataSkenario d)
    {
        var jenis = new[] { "5.1", "5.2", "5.3", "5.4" };
        var nilai = jenis.Select(j => Kalkulasi.RincianBelanja(d).Where(x => Batas.Cocok(x.R.KodeRekening, j)).Sum(x => x.R.Jumlah)).ToArray();
        var total = nilai.Sum();
        var maks = nilai.Max();
        var g = new Grid { Height = 230 };
        for (int i = 0; i < jenis.Length; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var kol = new Grid { Margin = new Thickness(6, 0, 6, 0), ToolTip = $"{jenis[i]} {Lookup.NamaRekening(jenis[i])}: {Kalkulasi.Rp(nilai[i])}" };
            kol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            kol.RowDefinitions.Add(new RowDefinition());
            kol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(58) });
            var atas = new StackPanel { Margin = new Thickness(0, 0, 0, 4) };
            atas.Children.Add(Teks(Kalkulasi.Ringkas(nilai[i]), tebal: true, rata: TextAlignment.Center));
            atas.Children.Add(Teks(total == 0 ? "0%" : $"{nilai[i] / total * 100:0.#}%", redup: true, ukuran: Huruf.Kecil, rata: TextAlignment.Center));
            kol.Children.Add(atas);
            var ruang = new Grid();
            var porsi = maks == 0 ? 0 : (double)(nilai[i] / maks);
            ruang.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Math.Max(0.0001, 1 - porsi), GridUnitType.Star) });
            ruang.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Math.Max(0.0001, porsi), GridUnitType.Star) });
            var lintas = new Border { Background = Lintasan, CornerRadius = new CornerRadius(4, 4, 0, 0), MaxWidth = 64 };
            Grid.SetRowSpan(lintas, 2);
            ruang.Children.Add(lintas);
            if (porsi > 0)
            {
                var batang = new Border { Background = B(Palet[i]), CornerRadius = new CornerRadius(4, 4, 0, 0), MaxWidth = 64, MinHeight = 3 };
                Grid.SetRow(batang, 1);
                ruang.Children.Add(batang);
            }
            Grid.SetRow(ruang, 1);
            kol.Children.Add(ruang);
            var label = Teks($"{jenis[i]}\n{Lookup.NamaRekening(jenis[i]).Replace("Belanja ", "", StringComparison.OrdinalIgnoreCase)}", ukuran: Huruf.Kecil, rata: TextAlignment.Center);
            label.Margin = new Thickness(0, 6, 0, 0);
            Grid.SetRow(label, 2);
            kol.Children.Add(label);
            Grid.SetColumn(kol, i);
            g.Children.Add(kol);
        }
        var garis = new Border { Height = 1, Background = R("GarisTegas"), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 58) };
        Grid.SetColumnSpan(garis, jenis.Length);
        g.Children.Add(garis);
        return g;
    }

    FrameworkElement Kesehatan(DataSkenario d, HasilHitung h)
    {
        var sp = new StackPanel();
        int salah = h.JumlahKesalahan, perhatian = h.Peringatan.Count(p => p.Level == "Perhatian"), info = h.Peringatan.Count(p => p.Level == "Info");
        var tanpaRab = d.Kegiatan.Count(k => k.Total == 0);
        int aturanOk = h.Aturan.Count(a => a.Terpenuhi);
        var butir = new (string ikon, string teks, string angka, string warna, bool baik)[]
        {
            ("✖", "Kesalahan", salah.ToString(), "Merah", salah == 0),
            ("⚠", "Perlu perhatian", perhatian.ToString(), "Kuning", perhatian == 0),
            ("ℹ", "Catatan informasi", info.ToString(), "PrimerGelap", true),
            ("▣", "Kegiatan belum ada RAB", tanpaRab.ToString(), "Kuning", tanpaRab == 0),
            ("§", "Aturan batas belanja terpenuhi", h.Aturan.Count == 0 ? "–" : $"{aturanOk} / {h.Aturan.Count}", "Merah", aturanOk == h.Aturan.Count),
            ("⚖", "Keseimbangan anggaran", h.SisaAnggaran < 0 ? "Kurang " + Kalkulasi.Ringkas(-h.SisaAnggaran) : h.SisaAnggaran == 0 ? "Seimbang" : "Sisa " + Kalkulasi.Ringkas(h.SisaAnggaran),
                "Merah", h.SisaAnggaran >= 0),
        };
        foreach (var (ikon, teks, angka, warna, baik) in butir)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var i = Teks(ikon, tebal: true);
            i.Foreground = R(baik ? "Hijau" : warna);
            g.Children.Add(i);
            var t = Teks(teks); Grid.SetColumn(t, 1); g.Children.Add(t);
            var a = Teks(angka, tebal: true, rata: TextAlignment.Right);
            a.Foreground = R(baik ? "Hijau" : warna);
            Grid.SetColumn(a, 2); g.Children.Add(a);
            sp.Children.Add(g);
            sp.Children.Add(new Border { Height = 1, Background = Lintasan, Margin = new Thickness(0, -2, 0, 8) });
        }
        var tombol = new Button { Content = "Lihat peringatan & solusi ›", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 4, 0, 0) };
        tombol.Click += (_, _) => _kePeringatan();
        sp.Children.Add(tombol);
        return sp;
    }
}
