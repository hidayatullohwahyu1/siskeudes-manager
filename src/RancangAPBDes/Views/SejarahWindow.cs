using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>
/// Panel Sejarah (seperti History di Photoshop): 10 langkah terakhir beserta keterangan dan jamnya.
/// Klik satu langkah untuk kembali ke keadaan itu sekaligus; langkah sesudahnya tampil abu-abu dan masih bisa
/// dipilih lagi sampai ada perubahan baru.
/// </summary>
public class SejarahWindow : Window
{
    readonly AppState S = AppState.Instance;
    readonly ListBox _daftar = new() { BorderThickness = new Thickness(1), HorizontalContentAlignment = HorizontalAlignment.Stretch };
    readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
    readonly Button _bBatal = new() { Content = "↶ Batalkan", MinWidth = 100, Margin = new Thickness(0, 0, 6, 0) };
    readonly Button _bUlang = new() { Content = "↷ Ulangi", MinWidth = 100, Margin = new Thickness(0, 0, 6, 0) };
    bool _mengisi;

    public SejarahWindow()
    {
        Title = "Sejarah Perubahan";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 560; Height = 600; MinWidth = 420; MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var akar = new DockPanel { Margin = new Thickness(12) };
        var atas = new TextBlock
        {
            Text = "Klik salah satu langkah untuk kembali ke keadaan itu. Langkah sesudahnya tampil abu-abu (dibatalkan) dan masih bisa diklik untuk maju lagi, sampai Anda membuat perubahan baru.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
        };
        DockPanel.SetDock(atas, Dock.Top);
        akar.Children.Add(atas);
        DockPanel.SetDock(_status, Dock.Top);
        akar.Children.Add(_status);

        var bawah = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(bawah, Dock.Bottom);
        var tutup = new Button { Content = "Tutup", MinWidth = 100, IsCancel = true };
        tutup.Click += (_, _) => Close();
        DockPanel.SetDock(tutup, Dock.Right);
        bawah.Children.Add(tutup);
        var kiri = new StackPanel { Orientation = Orientation.Horizontal };
        _bBatal.Click += (_, _) => S.Batalkan();
        _bUlang.Click += (_, _) => S.Ulangi();
        kiri.Children.Add(_bBatal);
        kiri.Children.Add(_bUlang);
        bawah.Children.Add(kiri);
        akar.Children.Add(bawah);

        ScrollViewer.SetVerticalScrollBarVisibility(_daftar, ScrollBarVisibility.Visible);
        ScrollViewer.SetHorizontalScrollBarVisibility(_daftar, ScrollBarVisibility.Disabled);
        _daftar.SelectionChanged += (_, _) =>
        {
            if (_mengisi || _daftar.SelectedItem is not ListBoxItem { Tag: BarisRiwayat b } || b.Sekarang) return;
            if (!S.BisaUbah) { Pesan.Peringatan("Skenario ini sudah diposting (terkunci), sejarahnya tidak bisa dipakai untuk kembali."); Isi(); return; }
            S.LompatKe(b.Posisi);
        };
        akar.Children.Add(_daftar);
        Content = akar;

        PropertyChangedEventHandler h = (_, e) => { if (e.PropertyName is nameof(AppState.RiwayatTampil) or nameof(AppState.SkenarioAktif)) Dispatcher.BeginInvoke(new Action(Isi)); };
        Loaded += (_, _) => { S.PropertyChanged += h; Isi(); };
        Closed += (_, _) => S.PropertyChanged -= h;
        PreviewKeyDown += (_, e) =>
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
            if (e.Key == Key.Z) { S.Batalkan(); e.Handled = true; }
            else if (e.Key == Key.Y) { S.Ulangi(); e.Handled = true; }
        };
    }

    internal int JumlahLangkah => _daftar.Items.Count;

    void Isi()
    {
        _mengisi = true;
        try
        {
            _daftar.Items.Clear();
            var list = S.RiwayatTampil;
            var a = S.SkenarioAktif;
            _status.Text = a == null ? "Belum ada skenario." : $"Skenario: {a.Tahun} – {a.Nama}" + (S.BisaUbah ? "" : "  (diposting/terkunci)");
            ListBoxItem? sekarang = null;
            foreach (var b in list)
            {
                var g = new Grid { Margin = new Thickness(2, 3, 2, 3) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                var warna = b.DiBatalkan ? (Brush)Application.Current.FindResource("WarnaRedup") : (Brush)Application.Current.FindResource("TeksUtama");
                var tanda = new TextBlock { Text = b.Penanda, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("PrimerGelap") };
                var jam = new TextBlock { Text = b.Jam, Foreground = warna };
                var isi = new StackPanel();
                isi.Children.Add(new TextBlock
                {
                    Text = b.Keterangan, TextWrapping = TextWrapping.Wrap, Foreground = warna,
                    FontWeight = b.Sekarang ? FontWeights.SemiBold : FontWeights.Normal, FontStyle = b.DiBatalkan ? FontStyles.Italic : FontStyles.Normal
                });
                if (b.Ringkas != "") isi.Children.Add(new TextBlock { Text = b.Ringkas, FontSize = Huruf.Kecil, Foreground = (Brush)Application.Current.FindResource("WarnaRedup") });
                Grid.SetColumn(jam, 1); Grid.SetColumn(isi, 2);
                g.Children.Add(tanda); g.Children.Add(jam); g.Children.Add(isi);
                var item = new ListBoxItem
                {
                    Content = g, Tag = b, Cursor = b.Sekarang ? Cursors.Arrow : Cursors.Hand,
                    ToolTip = b.Sekarang ? "Keadaan sekarang" : b.Posisi < 0 ? $"Kembali {-b.Posisi} langkah ke keadaan ini" : $"Maju {b.Posisi} langkah (ulangi) ke keadaan ini"
                };
                if (b.Sekarang) { item.Background = (Brush)Application.Current.FindResource("Pilihan"); sekarang = item; }
                _daftar.Items.Add(item);
            }
            if (list.Count <= 1) _status.Text += " · belum ada perubahan yang tercatat.";
            _daftar.SelectedItem = sekarang;
            if (sekarang != null) _daftar.ScrollIntoView(sekarang);
            _bBatal.IsEnabled = S.BisaBatalkan;
            _bUlang.IsEnabled = S.BisaUlangi;
        }
        finally { _mengisi = false; }
    }
}
