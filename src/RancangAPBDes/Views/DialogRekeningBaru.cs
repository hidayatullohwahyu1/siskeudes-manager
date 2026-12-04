using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Tambah kode rekening rincian baru (dan induknya bila belum ada) tanpa keluar dari pengisian RAB/RAP.</summary>
public class DialogRekeningBaru : Window
{
    readonly AppState S = AppState.Instance;
    readonly string _awalan;
    readonly TextBox _kode = new() { MinWidth = 140 };
    readonly TextBox _nama = new();
    readonly TextBlock _jalur = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
    readonly StackPanel _induk = new();
    readonly Dictionary<string, TextBox> _namaInduk = new();
    public PilihanKode? Hasil { get; private set; }

    public DialogRekeningBaru(string awalan, string judulBagian, string kodeAwal)
    {
        _awalan = awalan;
        Title = $"Rekening {judulBagian} Baru";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 560; SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;

        var sp = new StackPanel { Margin = new Thickness(18) };
        sp.Children.Add(new TextBlock
        {
            Text = $"Kode yang belum ada di Parameter bisa ditambahkan di sini. Kode tersimpan permanen di Parameter › Rekening APB Desa dan bisa dipakai di semua tahun. Kode harus 4 tingkat dan diawali {awalan}, contoh {(awalan.StartsWith("5") ? "5.2.1.99" : awalan.StartsWith("4") ? "4.1.4.90" : awalan + ".1.01")}.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12)
        });
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        void Baris(int r, string label, FrameworkElement isi)
        {
            var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 8, 4) };
            Grid.SetRow(l, r); Grid.SetRow(isi, r); Grid.SetColumn(isi, 1);
            isi.Margin = new Thickness(0, 4, 0, 4);
            g.Children.Add(l); g.Children.Add(isi);
        }
        _kode.Text = string.IsNullOrWhiteSpace(kodeAwal) ? awalan + "." : kodeAwal;
        _kode.HorizontalAlignment = HorizontalAlignment.Left;
        Baris(0, "Kode Rekening *", _kode);
        Baris(1, "Nama Rekening *", _nama);
        sp.Children.Add(g);
        sp.Children.Add(_jalur);
        sp.Children.Add(_induk);

        var tombol = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var ok = new Button { Content = "Simpan & Pilih", IsDefault = true, MinWidth = 120, Style = (Style)Application.Current.FindResource("TombolUtama") };
        ok.Click += (_, _) => Simpan();
        var batal = new Button { Content = "Batal", IsCancel = true, MinWidth = 100, Margin = new Thickness(8, 0, 0, 0) };
        batal.Click += (_, _) => { if (IsLoaded) Close(); };
        tombol.Children.Add(ok);
        tombol.Children.Add(batal);
        sp.Children.Add(tombol);
        Content = sp;

        _kode.TextChanged += (_, _) => PerbaruiJalur();
        Loaded += (_, _) => { PerbaruiJalur(); _kode.Focus(); _kode.CaretIndex = _kode.Text.Length; };
    }

    void PerbaruiJalur()
    {
        var kode = Batas.Kode(_kode.Text);
        var s = kode.Split('.');
        var bagian = new List<string>();
        for (int n = 1; n <= Math.Min(3, s.Length); n++)
        {
            var k = string.Join('.', s.Take(n));
            var ada = S.Referensi.Rekening.FirstOrDefault(x => x.Kode == k);
            bagian.Add($"{k} {(ada?.Nama ?? "(baru)")}");
        }
        _jalur.Text = s.Length >= 2 ? "Induk: " + string.Join("  ›  ", bagian) : "";
        _jalur.Foreground = (Brush)Application.Current.FindResource("WarnaRedup");

        // Isian nama untuk induk yang belum ada.
        var hilang = s.Length == 4 ? RekeningBaru.IndukHilang(S.Referensi, kode) : new List<string>();
        foreach (var k in _namaInduk.Keys.Where(k => !hilang.Contains(k)).ToList()) _namaInduk.Remove(k);
        _induk.Children.Clear();
        foreach (var k in hilang)
        {
            if (!_namaInduk.TryGetValue(k, out var tb)) _namaInduk[k] = tb = new TextBox();
            var baris = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            baris.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            baris.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var l = new TextBlock { Text = $"Nama {RekeningBaru.NamaTingkat(k)} {k} *", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            Grid.SetColumn(tb, 1);
            baris.Children.Add(l); baris.Children.Add(tb);
            _induk.Children.Add(baris);
        }
    }

    void Simpan()
    {
        var nama = _namaInduk.ToDictionary(x => x.Key, x => x.Value.Text);
        var salah = RekeningBaru.Periksa(S.Referensi, _awalan, _kode.Text, _nama.Text, nama, out var kode, out var tambah);
        if (salah != null) { Pesan.Peringatan(salah); return; }
        RekeningBaru.Simpan(S, tambah);
        Hasil = new PilihanKode(kode, kode + ".", _nama.Text.Trim());
        DialogResult = true;
    }

    /// <summary>Tampilkan dialog; mengembalikan rekening baru yang langsung dipilih, atau null bila batal.</summary>
    public static PilihanKode? Tampil(Window? pemilik, string awalan, string judulBagian, string kodeAwal)
    {
        if (AppState.ModeUji) return null;
        var d = new DialogRekeningBaru(awalan, judulBagian, kodeAwal);
        if (pemilik != null && pemilik.IsLoaded) d.Owner = pemilik;
        return d.ShowDialog() == true ? d.Hasil : null;
    }
}
