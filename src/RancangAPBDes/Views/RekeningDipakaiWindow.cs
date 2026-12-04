using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Parameter › Rekening APB Desa › klik dua kali: kode rekening ini dipakai di kegiatan/rincian apa saja.</summary>
public class RekeningDipakaiWindow : Window
{
    readonly AppState S = AppState.Instance;
    readonly DataGrid _perKeg = Tabel(), _rinci = Tabel();

    /// <summary>Membuka kegiatan (kode) di Isian Data Anggaran.</summary>
    public Action<string>? BukaKegiatan { get; set; }
    /// <summary>Membuka bagian Pendapatan / Pembiayaan.</summary>
    public Action<string>? BukaBagian { get; set; }

    sealed class BarisKeg
    {
        public string Kode { get; init; } = "";
        public string Nama { get; init; } = "";
        public int JumlahRinci { get; init; }
        public string SumberDana { get; init; } = "";
        public decimal Jumlah { get; init; }
    }

    public RekeningDipakaiWindow(string kode)
    {
        kode = Batas.Kode(kode);
        var nama = Lookup.NamaRekening(kode);
        Title = $"Rekening {kode} Dipakai di Kegiatan";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 1040; Height = 620; MinWidth = 720; MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var list = S.Data == null ? new List<BarisPenggunaanSd>() : PenggunaanSumberDana.PemakaianRekening(S.Data, kode);
        var perKeg = list.GroupBy(x => x.KodeKegiatan != "" ? x.KodeKegiatan : x.Kelompok)
            .Select(g => new BarisKeg
            {
                Kode = g.First().KodeKegiatan != "" ? g.Key : "–",
                Nama = g.First().KodeKegiatan != "" ? g.First().NamaKegiatan : g.Key,
                JumlahRinci = g.Count(),
                SumberDana = string.Join(", ", g.Select(x => x.SumberDana).Where(s => s != "").Distinct()),
                Jumlah = g.Sum(x => x.Jumlah)
            }).ToList();
        JumlahKegiatan = perKeg.Count(x => x.Kode != "–");
        JumlahRincian = list.Count;

        var akar = new DockPanel { Margin = new Thickness(14) };
        var atas = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
        atas.Children.Add(new TextBlock { Text = $"{kode}  {nama}", FontSize = Huruf.Judul, FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("PrimerGelap"), TextWrapping = TextWrapping.Wrap });
        var skenario = S.SkenarioAktif == null ? "-" : $"{S.SkenarioAktif.Tahun} – {S.SkenarioAktif.Nama}";
        atas.Children.Add(new TextBlock
        {
            Text = list.Count == 0
                ? $"Belum dipakai di skenario {skenario}."
                : $"Skenario {skenario}: dipakai di {JumlahKegiatan} kegiatan" + (perKeg.Count > JumlahKegiatan ? " dan pendapatan/pembiayaan" : "") +
                  $", {list.Count} rincian, total {Kalkulasi.Rp(list.Sum(x => x.Jumlah))}." + (kode.Split('.').Length < 4 ? " Termasuk semua kode turunannya." : ""),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0)
        });
        DockPanel.SetDock(atas, Dock.Top);
        akar.Children.Add(atas);

        var bawah = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(bawah, Dock.Bottom);
        var tutup = new Button { Content = "Tutup", MinWidth = 100, IsCancel = true, IsDefault = true };
        tutup.Click += (_, _) => Close();
        DockPanel.SetDock(tutup, Dock.Right);
        bawah.Children.Add(tutup);
        bawah.Children.Add(new TextBlock
        {
            Text = "Klik dua kali baris kegiatan untuk membukanya di Isian Data Anggaran. Hanya skenario aktif yang dihitung; ganti skenario di bilah alat untuk melihat skenario lain.",
            Style = (Style)Application.Current.FindResource("TeksRedup"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center
        });
        akar.Children.Add(bawah);

        Kolom(_perKeg, "Kode", "Kode", 80, teks: true, tebal: true);
        Kolom(_perKeg, "Kegiatan / Bagian", "Nama", 0, teks: true);
        Kolom(_perKeg, "Jml Rinci", "JumlahRinci", 90, format: "{0:0}");
        Kolom(_perKeg, "Sumber Dana", "SumberDana", 130, teks: true);
        Kolom(_perKeg, "Jumlah (Rp)", "Jumlah", 150, tebal: true);
        _perKeg.ItemsSource = perKeg;

        Kolom(_rinci, "Kegiatan / Bagian", "Tempat", 0, teks: true, min: 220);
        Kolom(_rinci, "Paket", "Paket", 0, teks: true, min: 150);
        Kolom(_rinci, "Kode Rek.", "KodeRekening", 90, teks: true);
        Kolom(_rinci, "Uraian", "Uraian", 0, teks: true, min: 180);
        Kolom(_rinci, "Volume", "VolumeSatuan", 95, teks: true);
        Kolom(_rinci, "Harga Satuan", "HargaSatuan", 115);
        Kolom(_rinci, "SD", "SumberDana", 60, teks: true);
        Kolom(_rinci, "Jumlah (Rp)", "Jumlah", 125, tebal: true);
        _rinci.ItemsSource = list;

        var tab = new TabControl();
        tab.Items.Add(new TabItem { Header = $"Dipakai di Kegiatan ({perKeg.Count})", Content = _perKeg });
        tab.Items.Add(new TabItem { Header = $"Rincian ({list.Count})", Content = _rinci });
        akar.Children.Add(tab);
        Content = akar;

        _perKeg.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is not DependencyObject d || UiBantu.Leluhur<DataGridRow>(d) == null || _perKeg.SelectedItem is not BarisKeg b) return;
            if (b.Kode != "–") BukaKegiatan?.Invoke(b.Kode);
            else BukaBagian?.Invoke(b.Nama.StartsWith("Pendapatan") ? "pendapatan" : "pembiayaan");
            Close();
        };
    }

    internal int JumlahKegiatan { get; }
    internal int JumlahRincian { get; }

    static DataGrid Tabel() => new() { IsReadOnly = true, AutoGenerateColumns = false, Margin = new Thickness(0, 6, 0, 0) };

    static void Kolom(DataGrid g, string judul, string path, double lebar, bool teks = false, bool tebal = false, string? format = null, double min = 0)
    {
        var b = new Binding(path) { Mode = BindingMode.OneWay };
        if (format != null) b.StringFormat = format;
        else if (!teks) b.StringFormat = "{0:#,##0}";
        var k = new DataGridTextColumn
        {
            Header = judul, Binding = b,
            ElementStyle = (Style)Application.Current.FindResource(teks ? "SelTeks" : tebal ? "SelAngkaTebal" : "SelAngka")
        };
        if (lebar > 0) { k.Width = new DataGridLength(lebar); k.MinWidth = lebar; }
        else { k.Width = new DataGridLength(1, DataGridLengthUnitType.Star); k.MinWidth = min > 0 ? min : 200; }
        if (teks && tebal) k.FontWeight = FontWeights.SemiBold;
        g.Columns.Add(k);
    }
}
