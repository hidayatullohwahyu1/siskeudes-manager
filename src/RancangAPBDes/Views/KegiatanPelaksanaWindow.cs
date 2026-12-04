using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Kegiatan yang dipegang seorang Pelaksana Kegiatan Anggaran (PKA) di skenario aktif.</summary>
public class KegiatanPelaksanaWindow : Window
{
    readonly AppState S = AppState.Instance;
    readonly ComboBox _nama = new() { MinWidth = 280, Margin = new Thickness(0, 0, 12, 0) };
    readonly TextBlock _ringkas = new() { VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    readonly DataGrid _tabel = new() { IsReadOnly = true, AutoGenerateColumns = false, Margin = new Thickness(0, 10, 0, 0) };

    /// <summary>Membuka kegiatan (kode) di Isian Data Anggaran.</summary>
    public Action<string>? BukaKegiatan { get; set; }

    public KegiatanPelaksanaWindow(string? namaAwal = null)
    {
        Title = "Kegiatan per Pelaksana (PKA)";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 1020; Height = 620; MinWidth = 720; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var akar = new DockPanel { Margin = new Thickness(14) };
        var atas = new DockPanel();
        DockPanel.SetDock(atas, Dock.Top);
        atas.Children.Add(new TextBlock { Text = "Pelaksana:", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        atas.Children.Add(_nama);
        atas.Children.Add(_ringkas);
        akar.Children.Add(atas);

        var bawah = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(bawah, Dock.Bottom);
        var tombol = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(tombol, Dock.Right);
        var cetak = new Button { Content = "Cetak…", MinWidth = 100, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Laporan Kegiatan per Pelaksana (semua pelaksana) — bisa disimpan PDF" };
        cetak.Click += (_, _) => { if (!AppState.ModeUji) new PratinjauWindow(Laporan.PerPelaksana) { Owner = this }.ShowDialog(); };
        var tutup = new Button { Content = "Tutup", MinWidth = 100, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        tutup.Click += (_, _) => Close();
        tombol.Children.Add(cetak);
        tombol.Children.Add(tutup);
        bawah.Children.Add(tombol);
        bawah.Children.Add(new TextBlock
        {
            Text = "Klik dua kali kegiatan untuk membukanya di Isian Data Anggaran. Nama pelaksana diisi di data kegiatan (Isian Data Anggaran › 1. Kegiatan).",
            Style = (Style)Application.Current.FindResource("TeksRedup"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
        });
        akar.Children.Add(bawah);

        Kolom("Kode", "Kode", 80, true, true);
        Kolom("Nama Kegiatan", "Nama", 0, true);
        Kolom("Waktu", "Waktu", 90, true);
        Kolom("Sumber Dana", "KodeSumberDana", 130, true);
        Kolom("Pagu (Rp)", "Total", 140, false, true);
        akar.Children.Add(_tabel);
        Content = akar;

        _tabel.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject d && UiBantu.Leluhur<DataGridRow>(d) != null && _tabel.SelectedItem is Kegiatan k)
            {
                BukaKegiatan?.Invoke(k.Kode);
                Close();
            }
        };

        var daftar = S.Data == null ? new List<string>() : KegiatanPelaksana.SemuaNama(S.Data, S.Desa);
        _nama.ItemsSource = daftar;
        _nama.SelectionChanged += (_, _) => Muat();
        _nama.SelectedItem = daftar.FirstOrDefault(n => string.Equals(n, (namaAwal ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) ?? daftar.FirstOrDefault();
        if (_nama.SelectedItem == null) Muat();
    }

    internal string NamaTerpilih => _nama.SelectedItem as string ?? "";
    internal int JumlahTampil => _tabel.Items.Count;

    void Muat()
    {
        if (S.Data == null || _nama.SelectedItem is not string n)
        {
            _ringkas.Text = "Belum ada pelaksana.";
            _tabel.ItemsSource = null;
            return;
        }
        var list = KegiatanPelaksana.Daftar(S.Data, n);
        var total = list.Sum(k => k.Total);
        var sd = list.SelectMany(k => k.PerSumberDana()).GroupBy(x => x.Kode).Select(g => (g.Key, g.Sum(x => x.Nilai))).OrderByDescending(x => x.Item2).ToList();
        _ringkas.Text = $"{list.Count} kegiatan  ·  Pagu {Kalkulasi.Rp(total)}" +
                        (sd.Count > 0 ? "  ·  " + string.Join(", ", sd.Select(x => $"{(x.Key == "" ? "?" : x.Key)} {Kalkulasi.Ringkas(x.Item2)}")) : "");
        _tabel.ItemsSource = list;
    }

    void Kolom(string judul, string path, double lebar, bool teks, bool tebal = false)
    {
        var b = new Binding(path) { Mode = BindingMode.OneWay };
        if (!teks) b.StringFormat = "{0:#,##0}";
        var k = new DataGridTextColumn
        {
            Header = judul, Binding = b,
            ElementStyle = (Style)Application.Current.FindResource(teks ? "SelTeks" : tebal ? "SelAngkaTebal" : "SelAngka")
        };
        if (lebar > 0) { k.Width = new DataGridLength(lebar); k.MinWidth = lebar; }
        else { k.Width = new DataGridLength(1, DataGridLengthUnitType.Star); k.MinWidth = 220; }
        if (teks && tebal) k.FontWeight = FontWeights.SemiBold;
        _tabel.Columns.Add(k);
    }
}
