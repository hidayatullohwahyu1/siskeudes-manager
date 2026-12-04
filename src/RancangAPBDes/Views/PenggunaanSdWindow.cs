using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Penggunaan Sumber Dana: dari mana dana berasal dan dipakai untuk kegiatan/rincian apa saja.</summary>
public class PenggunaanSdWindow : Window
{
    readonly AppState S = AppState.Instance;
    readonly ComboBox _sd = new() { MinWidth = 320, Margin = new Thickness(0, 0, 12, 0) };
    readonly TextBlock _ringkas = new() { VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    readonly DataGrid _perKeg = Tabel(), _rinci = Tabel(), _asal = Tabel();
    readonly TabControl _tab = new() { Margin = new Thickness(0, 10, 0, 0) };

    /// <summary>Dipanggil bila pengguna ingin membuka kegiatan (kode) di Isian Data Anggaran.</summary>
    public Action<string>? BukaKegiatan { get; set; }

    public PenggunaanSdWindow(string? kodeAwal = null)
    {
        Title = "Penggunaan Sumber Dana";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 1080; Height = 700; MinWidth = 720; MinHeight = 460;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var akar = new DockPanel { Margin = new Thickness(14) };
        var atas = new DockPanel();
        DockPanel.SetDock(atas, Dock.Top);
        var label = new TextBlock { Text = "Sumber Dana:", FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        atas.Children.Add(label);
        atas.Children.Add(_sd);
        atas.Children.Add(_ringkas);
        akar.Children.Add(atas);

        var bawah = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(bawah, Dock.Bottom);
        var tombol = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(tombol, Dock.Right);
        var cetak = new Button { Content = "Cetak…", MinWidth = 100, Margin = new Thickness(8, 0, 0, 0), ToolTip = "Laporan Penggunaan per Sumber Dana (semua sumber dana) — bisa disimpan PDF" };
        cetak.Click += (_, _) =>
        {
            if (AppState.ModeUji) return;
            new PratinjauWindow(Laporan.PerSumberDana) { Owner = this }.ShowDialog();
        };
        var tutup = new Button { Content = "Tutup", MinWidth = 100, Margin = new Thickness(8, 0, 0, 0), IsCancel = true };
        tutup.Click += (_, _) => Close();
        tombol.Children.Add(cetak);
        tombol.Children.Add(tutup);
        bawah.Children.Add(tombol);
        bawah.Children.Add(new TextBlock
        {
            Text = "Klik dua kali baris kegiatan untuk membukanya di Isian Data Anggaran. Rincian tanpa sumber dana memakai sumber dana paketnya.",
            Style = (Style)Application.Current.FindResource("TeksRedup"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
        });
        akar.Children.Add(bawah);

        // Per kegiatan
        Kolom(_perKeg, "Kode", "Kode", 80, teks: true, tebal: true);
        Kolom(_perKeg, "Kegiatan", "Nama", 0, teks: true);
        Kolom(_perKeg, "Dari sumber dana ini (Rp)", "Jumlah", 170, tebal: true);
        Kolom(_perKeg, "Pagu Kegiatan (Rp)", "PaguKegiatan", 150);
        Kolom(_perKeg, "% dari Kegiatan", "PersenDariKegiatan", 120, format: "{0:0.#}%");
        Kolom(_perKeg, "% dari Sumber Dana", "PersenDariSd", 135, format: "{0:0.#}%");
        // Rincian penggunaan
        Kolom(_rinci, "Kegiatan", "Tempat", 0, teks: true, min: 220);
        Kolom(_rinci, "Paket", "Paket", 0, teks: true, min: 150);
        Kolom(_rinci, "Kode Rek.", "KodeRekening", 90, teks: true);
        Kolom(_rinci, "Uraian", "Uraian", 0, teks: true, min: 180);
        Kolom(_rinci, "Volume", "VolumeSatuan", 95, teks: true);
        Kolom(_rinci, "Harga Satuan", "HargaSatuan", 120);
        Kolom(_rinci, "Jumlah (Rp)", "Jumlah", 130, tebal: true);
        // Asal dana
        Kolom(_asal, "Kelompok", "Kelompok", 170, teks: true);
        Kolom(_asal, "Kode Rek.", "KodeRekening", 90, teks: true);
        Kolom(_asal, "Nama Rekening", "NamaRekening", 0, teks: true, min: 200);
        Kolom(_asal, "Uraian", "Uraian", 0, teks: true, min: 200);
        Kolom(_asal, "Jumlah (Rp)", "Jumlah", 140, tebal: true);

        _tab.Items.Add(new TabItem { Header = "Dipakai untuk Kegiatan", Content = _perKeg });
        _tab.Items.Add(new TabItem { Header = "Rincian Penggunaan (RAB Rinci)", Content = _rinci });
        _tab.Items.Add(new TabItem { Header = "Asal Dana (Pendapatan/Pembiayaan)", Content = _asal });
        akar.Children.Add(_tab);
        Content = akar;

        _perKeg.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject d && UiBantu.Leluhur<DataGridRow>(d) != null && _perKeg.SelectedItem is BarisKegiatanSd k && k.Kode != "6.2")
            {
                BukaKegiatan?.Invoke(k.Kode);
                Close();
            }
        };

        var daftar = S.Data == null ? new List<string>() : PenggunaanSumberDana.DaftarKode(S.Data, S.Referensi);
        _sd.ItemsSource = daftar.Select(k => new PilihanKode(k, k, $"{k} – {Lookup.NamaSumberDana(k)}")).ToList();
        _sd.DisplayMemberPath = "Nama";
        _sd.SelectionChanged += (_, _) => Muat();
        var awal = ((IEnumerable<PilihanKode>)_sd.ItemsSource).FirstOrDefault(p => string.Equals(p.Nilai, kodeAwal, StringComparison.OrdinalIgnoreCase));
        _sd.SelectedItem = awal ?? ((IEnumerable<PilihanKode>)_sd.ItemsSource).FirstOrDefault();
        if (_sd.SelectedItem == null) Muat();
    }

    public string KodeTerpilih => (_sd.SelectedItem as PilihanKode)?.Nilai ?? "";
    internal int JumlahKegiatan => _perKeg.Items.Count;
    internal int JumlahRincian => _rinci.Items.Count;

    void Muat()
    {
        if (S.Data == null || _sd.SelectedItem is not PilihanKode p)
        {
            _ringkas.Text = "Belum ada sumber dana yang dipakai di skenario ini.";
            return;
        }
        var h = PenggunaanSumberDana.Hitung(S.Data, p.Nilai);
        _ringkas.Text = $"Pagu {Kalkulasi.Rp(h.Pagu)}  ·  Dipakai {Kalkulasi.Rp(h.Dipakai)}  ·  " +
                        (h.Sisa < 0 ? $"KURANG {Kalkulasi.Rp(-h.Sisa)}" : $"Sisa {Kalkulasi.Rp(h.Sisa)}") +
                        $"  ·  {h.PerKegiatan.Count(x => x.Kode != "6.2")} kegiatan";
        _ringkas.Foreground = (Brush)Application.Current.FindResource(h.Sisa < 0 ? "Merah" : "TeksUtama");
        _perKeg.ItemsSource = h.PerKegiatan;
        _rinci.ItemsSource = h.Penggunaan;
        _asal.ItemsSource = h.Asal;
        ((TabItem)_tab.Items[0]).Header = $"Dipakai untuk Kegiatan ({h.PerKegiatan.Count})";
        ((TabItem)_tab.Items[1]).Header = $"Rincian Penggunaan ({h.Penggunaan.Count})";
        ((TabItem)_tab.Items[2]).Header = $"Asal Dana ({h.Asal.Count})";
    }

    static DataGrid Tabel() => new() { IsReadOnly = true, AutoGenerateColumns = false, Margin = new Thickness(0, 6, 0, 0) };

    static void Kolom(DataGrid g, string judul, string path, double lebar, bool teks = false, bool tebal = false, string? format = null, double min = 0)
    {
        var b = new Binding(path) { Mode = BindingMode.OneWay };
        if (format != null) b.StringFormat = format;
        else if (!teks) b.StringFormat = "{0:#,##0}";
        var gaya = (Style)Application.Current.FindResource(teks ? "SelTeks" : tebal ? "SelAngkaTebal" : "SelAngka");
        var k = new DataGridTextColumn { Header = judul, Binding = b, ElementStyle = gaya };
        if (lebar > 0) { k.Width = new DataGridLength(lebar); k.MinWidth = lebar; }
        else { k.Width = new DataGridLength(1, DataGridLengthUnitType.Star); k.MinWidth = min > 0 ? min : 160; }
        if (tebal && teks) k.FontWeight = FontWeights.SemiBold;
        g.Columns.Add(k);
    }
}
