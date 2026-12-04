using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RancangAPBDes.Views;

/// <summary>Jendela pencarian & pemilihan kode (rekening, kegiatan, dll.) seperti tombol "..." di Siskeudes.</summary>
public class DialogPilih : Window
{
    readonly List<PilihanKode> _semua;
    readonly TextBox _cari = new() { Margin = new Thickness(0, 0, 0, 8) };
    readonly ListBox _daftar = new();
    readonly TextBlock _kosong = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), FontWeight = FontWeights.SemiBold };
    PilihanKode? _hasil;

    readonly Func<Window, string, PilihanKode?>? _tambah;

    DialogPilih(string judul, IEnumerable<PilihanKode> pilihan, string? labelTambah = null, Func<Window, string, PilihanKode?>? tambah = null)
    {
        _tambah = tambah;
        _semua = pilihan.ToList();
        Title = judul;
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = 13;
        Width = 680;
        Height = 520;
        MinWidth = 420;
        MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarApp");

        var akar = new DockPanel { Margin = new Thickness(12) };
        var atas = new StackPanel();
        atas.Children.Add(new TextBlock { Text = "Cari kode atau nama:", Margin = new Thickness(0, 0, 0, 4) });
        atas.Children.Add(_cari);
        DockPanel.SetDock(atas, Dock.Top);
        akar.Children.Add(atas);

        var bawah = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var ok = new Button { Content = "Pilih", IsDefault = true, Style = (Style)Application.Current.FindResource("TombolUtama"), MinWidth = 90 };
        ok.Click += (_, _) => Selesai();
        var batal = new Button { Content = "Batal", IsCancel = true, MinWidth = 90 };
        batal.Click += (_, _) => { if (IsLoaded) Close(); };
        bawah.Children.Add(ok);
        bawah.Children.Add(batal);
        var bawahDock = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        bawah.Margin = new Thickness(0);
        DockPanel.SetDock(bawah, Dock.Right);
        bawahDock.Children.Add(bawah);
        if (tambah != null)
        {
            var bTambah = new Button { Content = labelTambah ?? "+ Baru…", MinWidth = 130, HorizontalAlignment = HorizontalAlignment.Left,
                ToolTip = "Kode yang dicari tidak ada? Tambahkan kode baru lalu langsung pilih" };
            bTambah.Click += (_, _) =>
            {
                var q = _cari.Text.Trim();
                var p = _tambah!(this, System.Text.RegularExpressions.Regex.IsMatch(q, @"^[\d.]+$") ? q : "");
                if (p == null) return;
                _hasil = p;
                DialogResult = true;
            };
            bawahDock.Children.Add(bTambah);
        }
        DockPanel.SetDock(bawahDock, Dock.Bottom);
        akar.Children.Add(bawahDock);
        _kosong.Visibility = Visibility.Collapsed;
        DockPanel.SetDock(_kosong, Dock.Bottom);
        akar.Children.Add(_kosong);

        _daftar.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        _daftar.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _daftar.ItemTemplate = BuatTemplate();
        _daftar.MouseDoubleClick += (_, e) => { if (e.OriginalSource is DependencyObject d && UiBantu.Leluhur<ListBoxItem>(d) != null) Selesai(); };
        akar.Children.Add(_daftar);
        Content = akar;

        _cari.TextChanged += (_, _) => Saring();
        _cari.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Down && _daftar.Items.Count > 0)
            {
                _daftar.SelectedIndex = Math.Min(_daftar.SelectedIndex + 1, _daftar.Items.Count - 1);
                _daftar.ScrollIntoView(_daftar.SelectedItem);
                e.Handled = true;
            }
            else if (e.Key == Key.Up && _daftar.SelectedIndex > 0)
            {
                _daftar.SelectedIndex--;
                _daftar.ScrollIntoView(_daftar.SelectedItem);
                e.Handled = true;
            }
        };
        Loaded += (_, _) => { Saring(); _cari.Focus(); };
    }

    static DataTemplate BuatTemplate()
    {
        var f = new FrameworkElementFactory(typeof(Grid));
        var c1 = new FrameworkElementFactory(typeof(ColumnDefinition));
        c1.SetValue(ColumnDefinition.WidthProperty, new GridLength(90));
        var c2 = new FrameworkElementFactory(typeof(ColumnDefinition));
        c2.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        f.AppendChild(c1);
        f.AppendChild(c2);
        var kode = new FrameworkElementFactory(typeof(TextBlock));
        kode.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(PilihanKode.Kode)));
        kode.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        kode.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        var nama = new FrameworkElementFactory(typeof(TextBlock));
        nama.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(PilihanKode.Nama)));
        nama.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        nama.SetValue(Grid.ColumnProperty, 1);
        f.AppendChild(kode);
        f.AppendChild(nama);
        f.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 2, 2, 2));
        return new DataTemplate { VisualTree = f };
    }

    void Saring()
    {
        var kata = _cari.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hasil = kata.Length == 0
            ? _semua
            : _semua.Where(p => kata.All(k => (p.Kode + " " + p.Nama).Contains(k, StringComparison.OrdinalIgnoreCase))).ToList();
        _daftar.ItemsSource = hasil;
        if (hasil.Count > 0) _daftar.SelectedIndex = 0;
        _kosong.Text = hasil.Count == 0
            ? (_tambah != null ? "Tidak ditemukan. Tekan tombol + Baru di kiri bawah untuk menambahkan kode baru." : "Tidak ditemukan. Coba kata lain.")
            : "";
        _kosong.Foreground = (Brush)Application.Current.FindResource("Merah");
        _kosong.Visibility = hasil.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Selesai()
    {
        if (_daftar.SelectedItem is not PilihanKode p) return;
        _hasil = p;
        DialogResult = true;
    }

    public static PilihanKode? Tampil(Window? pemilik, string judul, IEnumerable<PilihanKode> pilihan,
        string? labelTambah = null, Func<Window, string, PilihanKode?>? tambah = null)
    {
        if (RancangAPBDes.Core.AppState.ModeUji) return null;
        var d = new DialogPilih(judul, pilihan, labelTambah, tambah);
        if (pemilik != null && pemilik.IsLoaded) d.Owner = pemilik;
        return d.ShowDialog() == true ? d._hasil : null;
    }
}
