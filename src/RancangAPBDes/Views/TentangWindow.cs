using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Bantuan › Tentang: versi, pengembang, tanggal, dan ringkasan alur kerja.</summary>
public class TentangWindow : Window
{
    public const string NamaAplikasi = "Siskeudes Manager Merden";
    public const string Pengembang = "Wahyu Hidayatulloh, S.Pd";
    public static readonly DateTime MulaiDikembangkan = new(2026, 11, 17);

    public static string Versi
    {
        get
        {
            var v = typeof(TentangWindow).Assembly.GetName().Version;
            return v == null ? "-" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }

    public static DateTime? TanggalBuild =>
        typeof(TentangWindow).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Where(a => a.Key == "TanggalBuild")
            .Select(a => DateTime.TryParseExact(a.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateTime?)null)
            .FirstOrDefault();

    static string Tgl(DateTime d) => d.ToString("dd MMMM yyyy", Budaya.Id);

    /// <summary>Ringkasan alur kerja (sama urutannya dengan Siskeudes).</summary>
    public static readonly string[] AlurKerja =
    {
        "Data Umum Desa & Pelaksana Kegiatan (PKA)",
        "Perencanaan: RPJMDes › RKPDes (opsional)",
        "Isian Data Anggaran: Kegiatan › Paket, lalu Pendapatan, Belanja (RAB › RAB Rinci), Pembiayaan",
        "Anggaran Kas Desa (opsional)",
        "Beranda: periksa sisa dana per sumber dana, kesalahan, solusi, dan aturan (Permendes PDT 11/2026, PMK 82/2026)",
        "Simulasi: salin skenario, bandingkan Semula–Menjadi, Perubahan APBDes, APBDes tahun baru",
        "Posting APBDes (kunci hasil kesepakatan musyawarah)",
        "Laporan & ekspor Excel (APP APBDes, format Siskeudes), lalu input ke Siskeudes resmi",
    };

    public TentangWindow()
    {
        Title = "Tentang " + NamaAplikasi;
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 640; SizeToContent = SizeToContent.Height; MaxHeight = 760;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = Brushes.White;

        var sp = new StackPanel { Margin = new Thickness(22, 18, 22, 16) };
        var kepala = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        try
        {
            var ikon = new Image { Width = 64, Height = 64, Margin = new Thickness(0, 0, 14, 0), Source = new BitmapImage(new Uri("pack://application:,,,/Assets/app.ico")) };
            kepala.Children.Add(ikon);
        }
        catch (Exception ex) { Log.Error(ex, "Ikon Tentang"); }
        var judul = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        judul.Children.Add(new TextBlock { Text = NamaAplikasi, FontSize = Huruf.Besar, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("PrimerGelap") });
        judul.Children.Add(new TextBlock { Text = "Simulasi perencanaan & penganggaran desa untuk musyawarah, sebelum input ke Siskeudes", TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.FindResource("TeksRedup") });
        kepala.Children.Add(judul);
        sp.Children.Add(kepala);

        var info = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        info.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
        info.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        void Baris(string label, string isi)
        {
            int r = info.RowDefinitions.Count;
            info.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var l = new TextBlock { Text = label, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 8, 2) };
            var v = new TextBlock { Text = isi, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
            Grid.SetRow(l, r); Grid.SetRow(v, r); Grid.SetColumn(v, 1);
            info.Children.Add(l); info.Children.Add(v);
        }
        Baris("Versi", Versi);
        Baris("Dikembangkan oleh", Pengembang);
        Baris("Mulai dikembangkan", Tgl(MulaiDikembangkan));
        if (TanggalBuild is DateTime tb) Baris("Tanggal versi ini", Tgl(tb));
        Baris("Untuk", "Pemerintah Desa Merden, Kec. Purwanegara, Kab. Banjarnegara");
        Baris("Dasar hukum terbaru", $"{DasarHukum.Permendes11.Singkat} dan {DasarHukum.Pmk82.Singkat} (lihat Bantuan › Dasar Hukum)");
        sp.Children.Add(info);

        sp.Children.Add(new TextBlock { Text = "Ringkasan alur kerja", Style = (Style)Application.Current.FindResource("SubJudul") });
        for (int i = 0; i < AlurKerja.Length; i++)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new TextBlock { Text = $"{i + 1}.", FontWeight = FontWeights.SemiBold });
            var t = new TextBlock { Text = AlurKerja[i], TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            sp.Children.Add(g);
        }
        sp.Children.Add(new TextBlock
        {
            Text = "Aplikasi ini bukan produk resmi BPKP/Kemendagri dan tidak terhubung ke Siskeudes. Data resmi tetap di Siskeudes.",
            TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.FindResource("TeksRedup"), Margin = new Thickness(0, 10, 0, 0)
        });

        var tombol = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var dasar = new Button { Content = "Dasar Hukum…", MinWidth = 120, Margin = new Thickness(0, 0, 8, 0) };
        dasar.Click += (_, _) => { if (!AppState.ModeUji) new DasarHukumWindow { Owner = this }.ShowDialog(); };
        var tutup = new Button { Content = "Tutup", MinWidth = 100, IsDefault = true, IsCancel = true, Style = (Style)Application.Current.FindResource("TombolUtama") };
        tutup.Click += (_, _) => Close();
        tombol.Children.Add(dasar);
        tombol.Children.Add(tutup);
        sp.Children.Add(tombol);
        Content = new ScrollViewer { Content = sp, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}

/// <summary>Bantuan › Dasar Hukum: daftar peraturan; arahkan kursor untuk tanggal & pokok aturan.</summary>
public class DasarHukumWindow : Window
{
    public DasarHukumWindow()
    {
        Title = "Dasar Hukum";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 820; Height = 560; MinWidth = 600; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var akar = new DockPanel { Margin = new Thickness(16) };
        var atas = new TextBlock
        {
            Text = "Arahkan kursor ke peraturan untuk melihat tanggal ditetapkan/diundangkan, masa berlaku, pokok aturan, dan pemakaiannya di aplikasi.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        };
        DockPanel.SetDock(atas, Dock.Top);
        akar.Children.Add(atas);
        var bawah = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(bawah, Dock.Bottom);
        var tutup = new Button { Content = "Tutup", MinWidth = 100, IsCancel = true, IsDefault = true };
        tutup.Click += (_, _) => Close();
        bawah.Children.Add(tutup);
        akar.Children.Add(bawah);

        var daftar = new StackPanel();
        foreach (var p in DasarHukum.Semua)
        {
            var isi = new StackPanel();
            var baris1 = new TextBlock { TextWrapping = TextWrapping.Wrap };
            baris1.Inlines.Add(new System.Windows.Documents.Run(p.Singkat) { FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("PrimerGelap") });
            baris1.Inlines.Add(new System.Windows.Documents.Run("  —  " + p.Tentang));
            isi.Children.Add(baris1);
            var tgl = p.Ditetapkan != "" ? "Ditetapkan " + p.Ditetapkan : p.Diundangkan;
            if (tgl != "") isi.Children.Add(new TextBlock { Text = tgl, Style = (Style)Application.Current.FindResource("TeksRedup"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            var kartu = new Border
            {
                Child = isi, Background = Brushes.White, BorderBrush = (Brush)Application.Current.FindResource("Garis"),
                BorderThickness = new Thickness(4, 1, 1, 1), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 6),
                ToolTip = new ToolTip { Content = new TextBlock { Text = p.Keterangan, TextWrapping = TextWrapping.Wrap, MaxWidth = 560 } },
                Cursor = System.Windows.Input.Cursors.Help
            };
            ToolTipService.SetShowDuration(kartu, 60000);
            ToolTipService.SetInitialShowDelay(kartu, 250);
            daftar.Children.Add(kartu);
        }
        akar.Children.Add(new ScrollViewer { Content = daftar, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = akar;
    }

    internal int JumlahPeraturan => DasarHukum.Semua.Length;
}
