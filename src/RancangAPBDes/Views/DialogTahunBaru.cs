using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>
/// Simulasi › Buat APBDes Tahun Baru: pilih kode rekening (pendapatan, belanja per kegiatan, pembiayaan) dari skenario
/// aktif yang tetap direncanakan di tahun baru.
/// </summary>
public class DialogTahunBaru : Window
{
    /// <summary>Satu simpul pohon centang. Daun membawa aksi untuk mengisi <see cref="TahunBaru.Pilihan"/>.</summary>
    sealed class Simpul
    {
        public CheckBox Kotak = null!;
        public TreeViewItem Item = null!;
        public Simpul? Induk;
        public List<Simpul> Anak = new();
        public decimal Nilai;
        public int JumlahKegiatan;
        public Action<TahunBaru.Pilihan>? Pilih;
    }

    readonly DataSkenario _sumber;
    readonly List<Simpul> _akar = new();
    readonly TextBox _nama;
    readonly ComboBox _tahun;
    readonly RadioButton _bawaNilai, _strukturSaja;
    readonly TextBlock _ringkas;
    bool _sibuk;

    public string NamaSkenario => _nama.Text.Trim();
    public int Tahun { get; private set; }
    public TahunBaru.Pilihan Hasil { get; private set; } = new();

    public DialogTahunBaru(SkenarioInfo info, DataSkenario sumber)
    {
        _sumber = sumber;
        Title = "Buat APBDes Tahun Baru";
        FontFamily = (FontFamily)Application.Current.FindResource("FontUtama");
        FontSize = Huruf.Isi;
        Width = 820; Height = 680; MinWidth = 640; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        Background = (Brush)Application.Current.FindResource("LatarPanel");

        var g = new Grid { Margin = new Thickness(16) };
        for (int i = 0; i < 6; i++) g.RowDefinitions.Add(new RowDefinition { Height = i == 3 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });

        g.Children.Add(Baris(0, new TextBlock
        {
            Text = $"Sumber: {info.TampilLengkap}. Centang kode rekening yang tetap direncanakan di tahun baru. " +
                   "Kegiatan ikut terbawa bila ada rekening belanjanya yang dicentang. Skenario sumber tidak berubah.",
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
        }));

        // Tahun & nama
        var atas = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        atas.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        atas.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        atas.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        atas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        atas.Children.Add(Kolom(0, new TextBlock { Text = "Tahun anggaran baru:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }));
        _tahun = new ComboBox { MinWidth = 100, Margin = new Thickness(0, 0, 16, 0) };
        for (int t = info.Tahun - 1; t <= info.Tahun + 6; t++) _tahun.Items.Add(t);
        _tahun.SelectedItem = info.Tahun + 1;
        atas.Children.Add(Kolom(1, _tahun));
        atas.Children.Add(Kolom(2, new TextBlock { Text = "Nama skenario:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }));
        _nama = new TextBox { Text = $"Rancangan APBDes {info.Tahun + 1}" };
        atas.Children.Add(Kolom(3, _nama));
        _tahun.SelectionChanged += (_, _) =>
        {
            if (_tahun.SelectedItem is int t && _nama.Text.StartsWith("Rancangan APBDes ", StringComparison.Ordinal))
                _nama.Text = $"Rancangan APBDes {t}";
        };
        g.Children.Add(Baris(1, atas));

        // Tombol pilihan cepat
        var cepat = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        Button Tombol(string teks, Action aksi)
        {
            var b = new Button { Content = teks, Margin = new Thickness(0, 0, 6, 4), Padding = new Thickness(10, 3, 10, 3) };
            b.Click += (_, _) => aksi();
            cepat.Children.Add(b);
            return b;
        }
        Tombol("Centang Semua", () => SetSemua(true));
        Tombol("Kosongkan Semua", () => SetSemua(false));
        Tombol("Buka Semua", () => Lipat(true));
        Tombol("Tutup Semua", () => Lipat(false));
        g.Children.Add(Baris(2, cepat));

        // Pohon pilihan
        var pohon = new TreeView { BorderBrush = (Brush)Application.Current.FindResource("Garis"), Background = Brushes.White, Padding = new Thickness(4) };
        VirtualizingPanel.SetIsVirtualizing(pohon, false);
        ScrollViewer.SetVerticalScrollBarVisibility(pohon, ScrollBarVisibility.Visible);
        ScrollViewer.SetHorizontalScrollBarVisibility(pohon, ScrollBarVisibility.Disabled);
        IsiPohon(pohon);
        g.Children.Add(Baris(3, pohon));

        // Cara membawa nilai
        var nilai = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        _bawaNilai = new RadioButton { Content = "Bawa uraian, volume, dan harga satuan (nilai sama seperti tahun sumber)", IsChecked = true, Margin = new Thickness(0, 0, 0, 4) };
        _strukturSaja = new RadioButton { Content = new TextBlock { Text = "Bawa kode dan uraian saja — volume diisi 0 (harga satuan tetap sebagai acuan), nilai diisi ulang saat musyawarah", TextWrapping = TextWrapping.Wrap } };
        _bawaNilai.Checked += (_, _) => PerbaruiRingkas();
        _strukturSaja.Checked += (_, _) => PerbaruiRingkas();
        nilai.Children.Add(_bawaNilai);
        nilai.Children.Add(_strukturSaja);
        g.Children.Add(Baris(4, nilai));

        // Ringkasan & tombol
        var bawah = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = true };
        var tombol = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(tombol, Dock.Right);
        var ok = new Button { Content = "Buat", IsDefault = true, MinWidth = 100, Style = (Style)Application.Current.FindResource("TombolUtama"), Margin = new Thickness(8, 0, 0, 0) };
        ok.Click += (_, _) => Setuju();
        var batal = new Button { Content = "Batal", IsCancel = true, MinWidth = 100, Margin = new Thickness(8, 0, 0, 0) };
        batal.Click += (_, _) => { if (IsLoaded) Close(); };
        tombol.Children.Add(ok);
        tombol.Children.Add(batal);
        bawah.Children.Add(tombol);
        _ringkas = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold };
        bawah.Children.Add(_ringkas);
        g.Children.Add(Baris(5, bawah));

        Content = g;
        PerbaruiRingkas();
        Loaded += (_, _) => _nama.Focus();
    }

    static UIElement Baris(int r, UIElement e) { Grid.SetRow(e, r); return e; }
    static UIElement Kolom(int c, UIElement e) { Grid.SetColumn(e, c); return e; }

    // ------------------------------------------------------------------ pohon

    void IsiPohon(TreeView pohon)
    {
        Simpul Buat(ItemsControl wadah, Simpul? induk, string kode, string nama, decimal nilai, bool tebal, bool buka)
        {
            var teks = new TextBlock { TextWrapping = TextWrapping.NoWrap };
            if (kode != "") teks.Inlines.Add(new System.Windows.Documents.Run(kode + "  ") { FontWeight = FontWeights.SemiBold });
            teks.Inlines.Add(new System.Windows.Documents.Run(nama) { FontWeight = tebal ? FontWeights.SemiBold : FontWeights.Normal });
            var angka = new TextBlock { Text = nilai == 0 ? "" : Kalkulasi.Rp(nilai), Foreground = (Brush)Application.Current.FindResource("WarnaRedup"), Margin = new Thickness(12, 0, 0, 0) };
            var isi = new StackPanel { Orientation = Orientation.Horizontal };
            isi.Children.Add(teks);
            isi.Children.Add(angka);
            var s = new Simpul { Induk = induk, Nilai = nilai };
            s.Kotak = new CheckBox { Content = isi, IsChecked = true, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(4, 1, 0, 1) };
            s.Kotak.ToolTip = (kode + " " + nama).Trim();
            s.Item = new TreeViewItem { Header = s.Kotak, IsExpanded = buka };
            s.Kotak.Click += (_, _) => Ubah(s, s.Kotak.IsChecked == true);
            wadah.Items.Add(s.Item);
            if (induk != null) induk.Anak.Add(s); else _akar.Add(s);
            return s;
        }

        void Rekening(string judul, IEnumerable<RincianAnggaran> daftar, Func<TahunBaru.Pilihan, HashSet<string>> himpunan)
        {
            var list = daftar.ToList();
            if (list.Count == 0) return;
            var akar = Buat(pohon, null, "", judul, list.Sum(r => r.Jumlah), true, true);
            foreach (var g in list.GroupBy(r => r.KodeRekening).OrderBy(g => g.Key, KodeComparer.Instance))
            {
                var kode = g.Key;
                var daun = Buat(akar.Item, akar, kode, $"{Lookup.NamaRekening(kode)}  ({g.Count()} rincian)", g.Sum(r => r.Jumlah), false, false);
                daun.Pilih = p => himpunan(p).Add(kode);
            }
        }

        Rekening("PENDAPATAN", _sumber.Pendapatan, p => p.Pendapatan);

        if (_sumber.Kegiatan.Count > 0)
        {
            var belanja = Buat(pohon, null, "", "BELANJA (per kegiatan)", _sumber.Kegiatan.Sum(k => k.Total), true, true);
            foreach (var bid in _sumber.Kegiatan.GroupBy(k => k.KodeSubBidang.Split('.')[0]).OrderBy(g => g.Key, KodeComparer.Instance))
            {
                var sb = Buat(belanja.Item, belanja, bid.Key + ".", Lookup.NamaBidang(bid.Key), bid.Sum(k => k.Total), true, false);
                foreach (var keg in bid.OrderBy(k => k.Kode, KodeComparer.Instance))
                {
                    var sk = Buat(sb.Item, sb, keg.Kode, keg.Nama, keg.Total, false, false);
                    sk.JumlahKegiatan = 1;
                    var kodeKeg = keg.Kode;
                    var rinci = keg.Paket.SelectMany(p => p.Rincian).ToList();
                    if (rinci.Count == 0)
                    {
                        sk.Pilih = p => { if (!p.Belanja.ContainsKey(kodeKeg)) p.Belanja[kodeKeg] = new(StringComparer.OrdinalIgnoreCase); };
                        continue;
                    }
                    foreach (var g in rinci.GroupBy(r => r.KodeRekening).OrderBy(g => g.Key, KodeComparer.Instance))
                    {
                        var kode = g.Key;
                        var daun = Buat(sk.Item, sk, kode, $"{Lookup.NamaRekening(kode)}  ({g.Count()} rincian)", g.Sum(r => r.Jumlah), false, false);
                        daun.Pilih = p => p.PilihBelanja(kodeKeg, kode);
                    }
                }
            }
        }

        Rekening("PENERIMAAN PEMBIAYAAN", _sumber.PenerimaanPembiayaan, p => p.PenerimaanPembiayaan);
        Rekening("PENGELUARAN PEMBIAYAAN", _sumber.PengeluaranPembiayaan, p => p.PengeluaranPembiayaan);

        if (_akar.Count == 0)
            pohon.Items.Add(new TextBlock { Text = "Skenario sumber masih kosong — tidak ada kode rekening yang bisa dibawa.", Margin = new Thickness(6) });
    }

    void Ubah(Simpul s, bool centang)
    {
        if (_sibuk) return;
        _sibuk = true;
        try
        {
            void Turun(Simpul x) { x.Kotak.IsChecked = centang; foreach (var a in x.Anak) Turun(a); }
            Turun(s);
            for (var i = s.Induk; i != null; i = i.Induk)
            {
                bool semua = i.Anak.All(a => a.Kotak.IsChecked == true), tidak = i.Anak.All(a => a.Kotak.IsChecked == false);
                i.Kotak.IsChecked = semua ? true : tidak ? false : null;
            }
        }
        finally { _sibuk = false; }
        PerbaruiRingkas();
    }

    void SetSemua(bool centang) { foreach (var a in _akar) Ubah(a, centang); }

    void Lipat(bool buka)
    {
        void L(Simpul s) { if (s.Anak.Count > 0) s.Item.IsExpanded = buka; foreach (var a in s.Anak) L(a); }
        foreach (var a in _akar) L(a);
    }

    IEnumerable<Simpul> SemuaSimpul()
    {
        var tumpuk = new Stack<Simpul>(_akar);
        while (tumpuk.Count > 0)
        {
            var s = tumpuk.Pop();
            yield return s;
            foreach (var a in s.Anak) tumpuk.Push(a);
        }
    }

    TahunBaru.Pilihan KumpulkanPilihan()
    {
        var p = new TahunBaru.Pilihan { BawaNilai = _bawaNilai.IsChecked == true };
        foreach (var s in SemuaSimpul().Where(s => s.Pilih != null && s.Kotak.IsChecked == true)) s.Pilih!(p);
        return p;
    }

    void PerbaruiRingkas()
    {
        if (_ringkas == null) return;
        var p = KumpulkanPilihan();
        var data = TahunBaru.Buat(_sumber, p);
        int rek = p.Pendapatan.Count + p.PenerimaanPembiayaan.Count + p.PengeluaranPembiayaan.Count + p.Belanja.Values.Sum(s => s.Count);
        _ringkas.Text = $"Dibawa: {data.Kegiatan.Count} kegiatan, {rek} kode rekening · " +
                        (p.BawaNilai
                            ? $"Pendapatan {Kalkulasi.Rp(data.Pendapatan.Sum(r => r.Jumlah))} · Belanja {Kalkulasi.Rp(data.Kegiatan.Sum(k => k.Total))}"
                            : "nilai diisi ulang (volume 0)");
    }

    void Setuju()
    {
        if (string.IsNullOrWhiteSpace(_nama.Text)) { Pesan.Peringatan("Nama skenario belum diisi."); _nama.Focus(); return; }
        Hasil = KumpulkanPilihan();
        Tahun = _tahun.SelectedItem is int t ? t : DateTime.Today.Year + 1;
        DialogResult = true;
    }

    /// <summary>Untuk uji otomatis: hapus centang simpul berkode tertentu.</summary>
    internal void HapusCentang(string kode)
    {
        foreach (var s in SemuaSimpul().Where(s => (s.Kotak.ToolTip as string ?? "").StartsWith(kode + " ", StringComparison.Ordinal)).ToList())
            Ubah(s, false);
    }

    internal TahunBaru.Pilihan PilihanSaatIni => KumpulkanPilihan();
}
