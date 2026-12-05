using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using RancangAPBDes.Core;
using RancangAPBDes.Views;

namespace RancangAPBDes;

public partial class MainWindow : Window
{
    readonly AppState S = AppState.Instance;
    readonly Dictionary<string, FrameworkElement> _halaman = new();
    WindowState _stateSebelumPenuh;
    bool _layarPenuh;

    public static readonly string[] DaftarHalaman = { "beranda", "perencanaan", "isian", "kas", "perdes", "banding", "desa", "parameter", "bantuan" };

    public MainWindow()
    {
        InitializeComponent();
        TerapkanZoom(S.Pengaturan.Zoom);
        IsianAnggaranView.BukaLaporan = j => BukaPratinjau(j);
        DataDesaView.BukaKegiatanPelaksana = n => BukaKegiatanPelaksana(n);
        ParameterView.BukaRekeningDipakai = k =>
        {
            if (S.Data == null || AppState.ModeUji) return;
            var w = new RekeningDipakaiWindow(k) { Owner = this };
            w.BukaKegiatan = kode => ((IsianAnggaranView)Buka("isian")).BukaKegiatanCari(kode);
            w.BukaBagian = b => RingkasanView.Perintah?.Invoke(b);
            w.ShowDialog();
        };
        ParameterView.BukaSumberDanaDipakai = k => BukaPenggunaanSd(k);
        RingkasanView.Perintah = p =>
        {
            switch (p)
            {
                case "desa": ((DataDesaView)Buka("desa")).BukaTab(S.Desa.NamaDesa == "" ? 0 : 1); break;
                case "kegiatan": ((IsianAnggaranView)Buka("isian")).Buka(0, 0); break;
                case "pendapatan": ((IsianAnggaranView)Buka("isian")).Buka(1, 0); break;
                case "belanja": ((IsianAnggaranView)Buka("isian")).Buka(2, 0); break;
                case "belanja-kosong": ((IsianAnggaranView)Buka("isian")).BukaKegiatanTanpaRab(); break;
                case "pembiayaan": ((IsianAnggaranView)Buka("isian")).Buka(3, 0); break;
                case "perencanaan": ((PerencanaanView)Buka("perencanaan")).Buka(S.Perencanaan.KegiatanRkp.Any() ? 1 : 0, S.Perencanaan.KegiatanRkp.Any() ? 1 : 2); break;
                case "kas": Buka("kas"); break;
                case "periksa":
                    {
                        var rv = Buka("beranda") as RingkasanView;
                        if (S.Hasil?.JumlahKesalahan > 0) rv?.Dispatcher.BeginInvoke(new Action(() => rv.GulirKePeringatan()), System.Windows.Threading.DispatcherPriority.Loaded);
                        else rv?.GulirKePemeriksaan();
                        break;
                    }
                case "aturan": ((ParameterView)Buka("parameter")).BukaTab(6); break;
                case string sd when sd.StartsWith("sd:"): BukaPenggunaanSd(sd[3..]); break;
                case string c when c.StartsWith("cari:"): ((IsianAnggaranView)Buka("isian")).BukaKegiatanCari(c[5..]); break;
                case "posting": Posting_Click(this, new RoutedEventArgs()); break;
                case "cetak": BukaPratinjau(Laporan.SiapInput); break;
            }
        };
        S.HasilBerubah += PerbaruiStatus;
        S.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AppState.SkenarioAktif) or nameof(AppState.SkenarioFinal) or nameof(AppState.BisaUbah)) PerbaruiStatus();
        };
        PreviewKeyDown += SaatTombol;
        PreviewMouseWheel += SaatRoda;
        SourceInitialized += (_, _) => PulihkanJendela();
        Loaded += (_, _) => PerbaruiStatus();
    }

    // ------------------------------------------------------------ file awal

    public void BukaFileAwal(string? dariArgumen)
    {
        var kandidat = new[] { dariArgumen, S.Pengaturan.FileTerakhir }
            .Where(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p))
            .Cast<string>();
        foreach (var f in kandidat)
            if (S.BukaFile(f)) { Buka("beranda"); return; }

        var def = Path.Combine(Folder.DokumenDefault, "Data APBDes.apbdes");
        if (File.Exists(def) && S.BukaFile(def)) { Buka("beranda"); return; }
        if (!File.Exists(def) && S.BukaFile(def)) { Buka("desa"); TampilkanSelamatDatang(def); return; }

        var cadangan = Path.Combine(Folder.DataAplikasi, $"Data APBDes {DateTime.Now:yyyyMMdd_HHmmss}.apbdes");
        if (S.BukaFile(cadangan)) Buka("desa");
    }

    void TampilkanSelamatDatang(string path)
    {
        Pesan.Info("Selamat datang di Siskeudes Manager Merden.\n\n" +
                   "File data baru sudah dibuat di:\n" + path + "\n\n" +
                   "Langkah awal:\n" +
                   "1. Data Entri › Data Umum Desa: isi nama desa dan pelaksana kegiatan.\n" +
                   "2. Data Entri › Penganggaran › Isian Data Anggaran: isi Pendapatan, Kegiatan, lalu Belanja (RAB).\n" +
                   "3. Laporan: lihat Ringkasan, cetak, atau ekspor ke Excel.\n\n" +
                   "Semua perubahan tersimpan otomatis.");
    }

    // ------------------------------------------------------------ navigasi

    public FrameworkElement Buka(string kunci)
    {
        AkhiriIsian();
        if (Isi.Content is ParameterView or DataDesaView) S.PerbaruiDaftarReferensi();
        if (!_halaman.TryGetValue(kunci, out var h))
        {
            Action tutup = () => Buka("beranda");
            h = kunci switch
            {
                "beranda" => new BingkaiForm("Beranda – Ringkasan APBDes", new RingkasanView(), null, "Laporan › Ringkasan APBDes"),
                "isian" => new BingkaiForm("Isian Data Anggaran", new IsianAnggaranView(), tutup, "Data Entri › Penganggaran › Isian Data Anggaran"),
                "perencanaan" => new BingkaiForm("RPJMDes dan RKPDes", new PerencanaanView(), tutup, "Data Entri › Perencanaan › RPJMDes dan RKPDes"),
                "kas" => new BingkaiForm("Anggaran Kas Desa", new AnggaranKasView(), tutup, "Data Entri › Penganggaran › Anggaran Kas Desa"),
                "perdes" => new BingkaiForm("Peraturan APBDes", new PeraturanView(), tutup, "Data Entri › Penganggaran › Peraturan APBDes"),
                "banding" => new BingkaiForm("Perbandingan Anggaran Semula – Menjadi", new BandingView(), tutup, "Simulasi › Bandingkan Skenario"),
                "desa" => new BingkaiForm("Data Umum Desa", new DataDesaView(), tutup, "Data Entri › Data Umum Desa"),
                "parameter" => new BingkaiForm("Parameter", new ParameterView(), tutup, "Parameter"),
                _ => new BingkaiForm("Petunjuk Penggunaan", new BantuanView(), tutup, "Bantuan › Petunjuk Penggunaan"),
            };
            _halaman[kunci] = h;
        }
        Isi.Content = h;
        return ((BingkaiForm)h).Isi;
    }

    /// <summary>Batalkan isian yang belum disimpan sebelum pindah halaman/skenario.</summary>
    void AkhiriIsian()
    {
        if (Isi.Content is FrameworkElement fe)
            foreach (var h in UiBantu.Turunan<HalamanData>(fe))
                if (h.SedangMengisi)
                {
                    if (Pesan.Tanya($"Isian \"{h.JudulData}\" belum disimpan. Simpan sekarang?")) { if (!h.Simpan()) h.Batal(); }
                    else h.Batal();
                }
    }

    void Beranda_Click(object sender, RoutedEventArgs e) => Buka("beranda");
    void Isian_Click(object sender, RoutedEventArgs e) => Buka("isian");
    void Banding_Click(object sender, RoutedEventArgs e) => Buka("banding");
    void DataUmum_Click(object sender, RoutedEventArgs e) => ((DataDesaView)Buka("desa")).BukaTab(0);
    void Pelaksana_Click(object sender, RoutedEventArgs e) => ((DataDesaView)Buka("desa")).BukaTab(1);
    void Bantuan_Click(object sender, RoutedEventArgs e) => Buka("bantuan");
    void DasarHukum_Click(object sender, RoutedEventArgs e) { if (!AppState.ModeUji) new DasarHukumWindow { Owner = this }.ShowDialog(); }
    void Tentang_Click(object sender, RoutedEventArgs e) { if (!AppState.ModeUji) new TentangWindow { Owner = this }.ShowDialog(); }
    void Perencanaan_Click(object sender, RoutedEventArgs e) => Buka("perencanaan");
    void Kas_Click(object sender, RoutedEventArgs e) => Buka("kas");
    void Perdes_Click(object sender, RoutedEventArgs e) => Buka("perdes");

    void Parameter_Click(object sender, RoutedEventArgs e)
    {
        var tab = int.TryParse((sender as FrameworkElement)?.Tag as string, out var i) ? i : 0;
        ((ParameterView)Buka("parameter")).BukaTab(tab);
    }

    // ------------------------------------------------------------ skenario

    void SkenarioBaru_Click(object sender, RoutedEventArgs e) => BuatSkenario(false);
    void SkenarioSalin_Click(object sender, RoutedEventArgs e) => BuatSkenario(true);

    void BuatSkenario(bool salin)
    {
        if (salin && S.SkenarioAktif == null) return;
        AkhiriIsian();
        var d = new DialogSkenario(salin, S.SkenarioAktif) { Owner = this };
        if (d.ShowDialog() == true) S.BuatSkenario(d.NamaSkenario, d.Tahun, salin);
    }

    void TahunBaru_Click(object sender, RoutedEventArgs e)
    {
        if (S.SkenarioAktif == null || S.Data == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        var d = new DialogTahunBaru(S.SkenarioAktif, S.Data) { Owner = this };
        if (d.ShowDialog() != true) return;
        var data = TahunBaru.Buat(S.Data, d.Hasil);
        if (S.BuatSkenarioDari(d.NamaSkenario, d.Tahun, data, pilih: true) != null)
            Pesan.Info($"Skenario \"{d.NamaSkenario}\" tahun {d.Tahun} dibuat dengan {data.Kegiatan.Count} kegiatan.\n\n" +
                       "Lanjutkan di Data Entri › Penganggaran › Isian Data Anggaran untuk menambah kegiatan baru atau menyesuaikan nilai.");
    }

    /// <summary>Perubahan APBDes di tengah tahun: salin skenario aktif (Semula) menjadi skenario Perubahan yang tertaut.</summary>
    void PerubahanBaru_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null || S.Data == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        if (!a.IsFinal && !Pesan.Tanya($"Skenario \"{a.Nama}\" belum diposting.\n\nPerubahan APBDes biasanya dibuat dari APBDes yang sudah diposting/ditetapkan. Tetap jadikan skenario ini sebagai APBDes SEMULA?"))
            return;
        var sudah = S.SemuaSkenario.Count(s => s.Tahun == a.Tahun && s.Id != a.Id && S.MuatDataSkenarioLain(s)?.SemulaId == a.Id);
        var usul = sudah == 0 ? $"Perubahan APBDes {a.Tahun}" : $"Perubahan APBDes {a.Tahun} ke-{sudah + 1}";
        var nama = DialogInput.Tanya(this, "Buat Perubahan APBDes", $"Semula = \"{a.Nama}\". Seluruh isinya disalin ke skenario Perubahan; Semula tetap utuh.\n\nNama skenario Perubahan:", usul);
        if (string.IsNullOrWhiteSpace(nama)) return;
        var data = PerubahanApbdes.BuatDari(S.Data, a.Id);
        if (S.BuatSkenarioDari(nama, a.Tahun, data, pilih: true) == null) return;
        Buka("beranda");
        Pesan.Info("Skenario Perubahan APBDes dibuat dan ditautkan ke APBDes Semula.\n\n" +
                   "• Tambah kegiatan baru sesuai regulasi di Isian Data Anggaran › 1. Kegiatan (kode kegiatan resmi tersedia di tombol …), lalu isi RAB-nya di 3. Belanja dengan kode rekening yang diperlukan.\n" +
                   "• Ubah pendapatan/pembiayaan bila ada tambahan dana.\n" +
                   "• Beranda otomatis menampilkan Semula – Menjadi – Bertambah/(Berkurang), kegiatan baru/berubah, dan kecukupan dana per sumber dana.");
    }

    void TautkanSemula_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null || S.Data == null) return;
        AkhiriIsian();
        if (!S.BisaUbah) { Pesan.Peringatan("Skenario ini sudah diposting. Batalkan posting dulu untuk mengubah tautan APBDes Semula."); return; }
        var pilihan = new List<PilihanKode> { new("", "–", "Bukan perubahan (hapus tautan)") };
        pilihan.AddRange(S.SemuaSkenario.Where(s => s.Id != a.Id).OrderByDescending(s => s.Tahun == a.Tahun).ThenByDescending(s => s.IsFinal)
            .Select(s => new PilihanKode(s.Id, s.Tahun.ToString(), $"Semula = {s.Nama}{(s.IsFinal ? " [POSTING]" : "")}")));
        var p = DialogPilih.Tampil(this, $"Skenario \"{a.Nama}\" adalah perubahan dari:", pilihan);
        if (p == null) return;
        S.Data.SemulaId = p.Nilai;
        S.Hitung();
        Buka("beranda");
    }

    void SkenarioNama_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null) return;
        var nama = DialogInput.Tanya(this, "Ganti nama skenario", "Nama skenario:", a.Nama);
        if (!string.IsNullOrWhiteSpace(nama)) S.GantiNama(a, nama);
    }

    void SkenarioHapus_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null) return;
        if (!Pesan.Tanya($"Hapus skenario \"{a.Nama}\" (tahun {a.Tahun})?\n\nSkenario yang dihapus tidak bisa dikembalikan dengan Batalkan, " +
                         "tetapi masih ada di cadangan otomatis (File › Buka Folder Cadangan Otomatis).")) return;
        AkhiriIsian();
        S.HapusSkenario(a);
    }

    void Posting_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null) return;
        AkhiriIsian();
        if (a.IsFinal)
        {
            if (Pesan.Tanya($"Batalkan posting skenario \"{a.Nama}\" sehingga bisa diubah kembali?")) S.SetFinal(a, false);
            return;
        }
        S.Hitung();
        var salah = S.Hasil?.JumlahKesalahan ?? 0;
        var peringatan = salah > 0 ? $"\n\nPerhatian: masih ada {salah} kesalahan di Beranda (mis. belanja melebihi pagu)." : "";
        if (Pesan.Tanya($"Posting skenario \"{a.Nama}\" sebagai hasil kesepakatan?\n\nSkenario yang sudah diposting dikunci dan siap diinput ke Siskeudes.{peringatan}"))
            S.SetFinal(a, true);
    }

    void PerbaruiStatus()
    {
        var a = S.SkenarioAktif;
        MenuPosting.Header = a?.IsFinal == true ? "Batalkan Posting APBDes…" : "Posting APBDes (kunci skenario)…";
        if (a == null) { LencanaStatus.Visibility = Visibility.Collapsed; }
        else
        {
            LencanaStatus.Visibility = Visibility.Visible;
            TxtStatus.Text = a.IsFinal ? "POSTING" : "DRAFT";
            LencanaStatus.Background = (Brush)FindResource(a.IsFinal ? "HijauMuda" : "PrimerMuda");
            TxtStatus.Foreground = (Brush)FindResource(a.IsFinal ? "Hijau" : "PrimerGelap");
            LencanaStatus.ToolTip = a.IsFinal ? "Skenario sudah diposting (terkunci)" : "Skenario masih bisa diubah";
        }

        var h = S.Hasil;
        if (h == null) { TxtSisaAnggaran.Text = ""; return; }
        var v = h.SisaAnggaran;
        TxtSisaAnggaran.Text = v == 0 ? "· Seimbang" : v > 0 ? $"· Belum dialokasikan {Kalkulasi.Ringkas(v)}" : $"· DEFISIT {Kalkulasi.Ringkas(-v)}";
        TxtSisaAnggaran.ToolTip = v == 0 ? "Anggaran seimbang" : v > 0 ? $"Belum dialokasikan {Kalkulasi.Rp(v)}" : $"Defisit {Kalkulasi.Rp(-v)} — lihat Beranda untuk solusinya";
        TxtSisaAnggaran.Foreground = (Brush)FindResource(v < 0 ? "Merah" : "WarnaRedup");
        TxtSisaAnggaran.FontWeight = v < 0 ? FontWeights.SemiBold : FontWeights.Normal;
    }

    void Batalkan_Click(object sender, RoutedEventArgs e) { AkhiriIsian(); S.Batalkan(); }

    SejarahWindow? _sejarah;
    /// <summary>Panel Sejarah tidak modal (seperti History Photoshop): tetap terbuka sambil bekerja.</summary>
    void Sejarah_Click(object sender, RoutedEventArgs e)
    {
        if (S.SkenarioAktif == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        if (AppState.ModeUji) return;
        if (_sejarah is { IsLoaded: true }) { _sejarah.Activate(); return; }
        _sejarah = new SejarahWindow { Owner = this };
        _sejarah.Show();
    }
    void Ulangi_Click(object sender, RoutedEventArgs e) { AkhiriIsian(); S.Ulangi(); }

    // ------------------------------------------------------------ laporan

    void Ekspor_Click(object sender, RoutedEventArgs e)
    {
        if (S.Data == null || S.SkenarioAktif == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        S.Hitung();
        var dlg = PilihFileEkspor($"APBDes {S.Desa.NamaDesa} {S.SkenarioAktif.Tahun} - {S.SkenarioAktif.Nama}");
        if (dlg == null) return;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            EksporExcel.Simpan(dlg.FileName, S.Desa, S.SkenarioAktif, S.Data, S.Hasil!);
            Mouse.OverrideCursor = null;
            if (Pesan.Tanya("File Excel berhasil dibuat:\n" + dlg.FileName + "\n\nBuka sekarang?"))
                UiBantu.BukaDenganWindows(dlg.FileName);
        }
        catch (IOException ex)
        {
            Mouse.OverrideCursor = null;
            Log.Error(ex, "Ekspor");
            Pesan.Galat("File Excel tidak dapat disimpan. Jika file itu sedang dibuka di Excel, tutup dulu lalu coba lagi.", ex);
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Log.Error(ex, "Ekspor");
            Pesan.Galat("Ekspor Excel gagal.", ex);
        }
    }

    void EksporSiskeudes_Click(object sender, RoutedEventArgs e) => EksporSemulaMenjadi("RAB", "Excel format Siskeudes",
        (path, semula, dSemula) => EksporSiskeudes.Simpan(path, S.Desa, S.SkenarioAktif!, S.Data!, semula, dSemula));

    void EksporAppApbdes_Click(object sender, RoutedEventArgs e) => EksporSemulaMenjadi("APP APBDES", "Excel APP APBDes",
        (path, semula, dSemula) => EksporAppApbdes.Simpan(path, S.Desa, S.SkenarioAktif!, S.Data!, semula, dSemula));

    /// <summary>
    /// Dialog simpan Excel dengan nama usulan = nama skenario aktif. Bila pengguna memilih/mengetik nama file yang
    /// tidak memuat nama skenario aktif (mis. mengklik file lama dari skenario lain), aplikasi bertanya dulu agar
    /// file tidak tertukar antarsimulasi.
    /// </summary>
    SaveFileDialog? PilihFileEkspor(string usulan)
    {
        var nama = UiBantu.NamaFileAman(usulan);
        var namaSkenario = UiBantu.NamaFileAman(S.SkenarioAktif?.Nama ?? "");
        while (true)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "File Excel (*.xlsx)|*.xlsx",
                FileName = nama + ".xlsx",
                InitialDirectory = Folder.DokumenDefault,
                OverwritePrompt = true,
                Title = $"Simpan Excel — skenario {S.SkenarioAktif?.Tahun} {S.SkenarioAktif?.Nama}"
            };
            if (dlg.ShowDialog(this) != true) return null;
            if (CocokNamaSkenario(Path.GetFileNameWithoutExtension(dlg.FileName), namaSkenario)) return dlg;
            if (Pesan.Tanya($"Nama file \"{Path.GetFileName(dlg.FileName)}\" tidak memuat nama skenario yang sedang dikerjakan:\n\n    {S.SkenarioAktif?.Tahun} – {S.SkenarioAktif?.Nama}\n\n" +
                            "File ini bisa tertukar dengan simulasi lain.\n\nYa = tetap simpan dengan nama itu\nTidak = kembali dan pakai nama sesuai skenario"))
                return dlg;
        }
    }

    /// <summary>Nama file memuat nama skenario (huruf besar/kecil dan spasi ganda diabaikan).</summary>
    internal static bool CocokNamaSkenario(string namaFile, string namaSkenario)
    {
        static string N(string x) => System.Text.RegularExpressions.Regex.Replace(x ?? "", @"\s+", " ").Trim().ToUpperInvariant();
        return N(namaSkenario) == "" || N(namaFile).Contains(N(namaSkenario));
    }

    /// <summary>Pilih skenario SEMULA (opsional), pilih lokasi file, lalu jalankan ekspor.</summary>
    void EksporSemulaMenjadi(string awalanFile, string jenis, Action<string, SkenarioInfo?, DataSkenario?> ekspor)
    {
        if (S.Data == null || S.SkenarioAktif == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        var pilihan = new List<PilihanKode> { new("", "–", "Tanpa pembanding (SEMULA = MENJADI = skenario aktif)") };
        var tertaut = S.InfoSemula;
        if (tertaut != null) pilihan.Insert(0, new PilihanKode(tertaut.Id, tertaut.Tahun.ToString(), $"Semula = {tertaut.Nama} (APBDes Semula yang tertaut)"));
        pilihan.AddRange(S.SemuaSkenario.Where(s => !ReferenceEquals(s, S.SkenarioAktif) && !ReferenceEquals(s, tertaut))
            .Select(s => new PilihanKode(s.Id, s.Tahun.ToString(), $"Semula = {s.Nama}{(s.IsFinal ? " [POSTING]" : "")}")));
        var p = pilihan.Count == 1 ? pilihan[0] : DialogPilih.Tampil(this, "Format perubahan? Pilih skenario SEMULA (Menjadi = skenario aktif)", pilihan);
        if (p == null) return;
        var semula = p.Nilai == "" ? null : S.SemuaSkenario.First(s => s.Id == p.Nilai);
        var dSemula = semula == null ? null : S.MuatDataSkenarioLain(semula);
        var dlg = PilihFileEkspor($"{(semula == null ? awalanFile : "Perubahan " + awalanFile)} {S.Desa.NamaDesa} {S.SkenarioAktif.Tahun} - {S.SkenarioAktif.Nama}");
        if (dlg == null) return;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            ekspor(dlg.FileName, semula, dSemula);
            Mouse.OverrideCursor = null;
            if (Pesan.Tanya($"File {jenis} berhasil dibuat:\n" + dlg.FileName + "\n\nBuka sekarang?")) UiBantu.BukaDenganWindows(dlg.FileName);
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Log.Error(ex, "Ekspor Siskeudes");
            Pesan.Galat("Ekspor gagal. Jika file itu sedang dibuka di Excel, tutup dulu lalu coba lagi.", ex);
        }
    }

    void Cetak_Click(object sender, RoutedEventArgs e) => BukaPratinjau(null);

    void PenggunaanSd_Click(object sender, RoutedEventArgs e) => BukaPenggunaanSd(null);

    void KegiatanPelaksana_Click(object sender, RoutedEventArgs e) => BukaKegiatanPelaksana(null);

    /// <summary>Jendela Kegiatan per Pelaksana (PKA).</summary>
    void BukaKegiatanPelaksana(string? nama)
    {
        if (S.Data == null || S.SkenarioAktif == null) return;
        AkhiriIsian();
        if (AppState.ModeUji) return;
        var w = new KegiatanPelaksanaWindow(nama) { Owner = this };
        w.BukaKegiatan = k => ((IsianAnggaranView)Buka("isian")).BukaKegiatanCari(k);
        w.ShowDialog();
    }

    void ChipSd_Klik(object sender, MouseButtonEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string k) BukaPenggunaanSd(k == "(kosong)" ? "" : k);
    }

    /// <summary>Jendela Penggunaan Sumber Dana: asal dana dan dipakai untuk kegiatan apa saja.</summary>
    void BukaPenggunaanSd(string? kode)
    {
        if (S.Data == null || S.SkenarioAktif == null) return;
        AkhiriIsian();
        S.Hitung();
        if (AppState.ModeUji) return;
        var w = new PenggunaanSdWindow(kode) { Owner = this };
        w.BukaKegiatan = k => ((IsianAnggaranView)Buka("isian")).BukaKegiatanCari(k);
        w.ShowDialog();
    }

    void BukaPratinjau(string? jenis)
    {
        if (S.Data == null || S.SkenarioAktif == null) return;
        AkhiriIsian();
        S.SimpanSegera();
        S.Hitung();
        if (AppState.ModeUji) return;
        new PratinjauWindow(jenis) { Owner = this }.ShowDialog();
    }

    // ------------------------------------------------------------ file

    void BukaFile_Click(object sender, RoutedEventArgs e)
    {
        AkhiriIsian();
        var dlg = new OpenFileDialog
        {
            Filter = "File data Siskeudes Manager Merden (*.apbdes)|*.apbdes|Semua file (*.*)|*.*",
            InitialDirectory = Path.GetDirectoryName(S.FilePath ?? Folder.DokumenDefault)
        };
        if (dlg.ShowDialog(this) != true) return;
        if (string.Equals(dlg.FileName, S.FilePath, StringComparison.OrdinalIgnoreCase)) return;
        var lama = S.FilePath;
        if (!S.BukaFile(dlg.FileName) && lama != null && S.FilePath == null) S.BukaFile(lama);
        ResetHalaman();
    }

    void FileBaru_Click(object sender, RoutedEventArgs e)
    {
        AkhiriIsian();
        var dlg = new SaveFileDialog
        {
            Filter = "File data Siskeudes Manager Merden (*.apbdes)|*.apbdes",
            FileName = "Data APBDes Baru.apbdes",
            InitialDirectory = Folder.DokumenDefault,
            OverwritePrompt = true
        };
        if (dlg.ShowDialog(this) != true) return;
        var lama = S.FilePath;
        if (!S.BuatFileBaru(dlg.FileName) && lama != null && S.FilePath == null) S.BukaFile(lama);
        ResetHalaman();
        Buka("desa");
    }

    void SimpanSalinan_Click(object sender, RoutedEventArgs e)
    {
        if (S.FilePath == null) return;
        AkhiriIsian();
        var dlg = new SaveFileDialog
        {
            Filter = "File data Siskeudes Manager Merden (*.apbdes)|*.apbdes",
            FileName = UiBantu.NamaFileAman($"Salinan {Path.GetFileNameWithoutExtension(S.FilePath)} {DateTime.Now:yyyy-MM-dd}") + ".apbdes",
            OverwritePrompt = true
        };
        if (dlg.ShowDialog(this) != true) return;
        if (string.Equals(dlg.FileName, S.FilePath, StringComparison.OrdinalIgnoreCase))
        {
            Pesan.Peringatan("Pilih nama atau lokasi yang berbeda dari file yang sedang dibuka.");
            return;
        }
        try
        {
            S.SalinFileKe(dlg.FileName);
            Pesan.Info("Salinan berhasil disimpan:\n" + dlg.FileName + "\n\nFile yang sedang dibuka tetap file yang lama.");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Simpan salinan");
            Pesan.Galat("Salinan gagal disimpan.", ex);
        }
    }

    void Impor_Click(object sender, RoutedEventArgs e)
    {
        if (S.FilePath == null) return;
        AkhiriIsian();
        var dlg = new OpenFileDialog
        {
            Filter = "File Excel (*.xlsx)|*.xlsx",
            Multiselect = true,
            Title = "Pilih file Excel APBDes: ekspor Siskeudes (RAB, Pendapatan, Pembiayaan) atau buku kerja APP APBDes"
        };
        if (dlg.ShowDialog(this) != true) return;
        ImporSiskeudes.Hasil h;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            h = ImporSiskeudes.Baca(dlg.FileNames);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Impor Siskeudes");
            Pesan.Galat("File tidak dapat dibaca. Pastikan formatnya .xlsx dan file tidak sedang dibuka di Excel.", ex);
            return;
        }
        finally { Mouse.OverrideCursor = null; }

        bool kosong = h.Versi.Values.All(d => d.Kegiatan.Count == 0 && d.Pendapatan.Count == 0 && d.PenerimaanPembiayaan.Count == 0 && d.PengeluaranPembiayaan.Count == 0);
        if (kosong)
        {
            Pesan.Peringatan("Tidak ada data anggaran yang dikenali di file tersebut.\n\nFile yang didukung: RAB per kegiatan, Rencana Anggaran Pendapatan, dan Rencana Anggaran Pembiayaan " +
                             "dengan kolom KODE, URAIAN, SUMBER DANA, VOLUME, HARGA SATUAN, JUMLAH.");
            return;
        }
        var d = new DialogImpor(h, S.SkenarioAktif?.Tahun ?? DateTime.Today.Year) { Owner = this };
        if (d.ShowDialog() != true) return;

        if (d.TambahReferensi)
        {
            foreach (var (k, n) in h.RekeningBaru) if (!S.Referensi.Rekening.Any(r => r.Kode == k)) S.Referensi.Rekening.Add(new RefRekening { Kode = k, Nama = n });
            foreach (var (k, n) in h.KegiatanBaru) if (!S.Referensi.Kegiatan.Any(r => r.Kode == k)) S.Referensi.Kegiatan.Add(new RefKegiatan { Kode = k, Nama = n });
        }
        if (d.TambahPelaksana)
            foreach (var nama in h.Pelaksana.Values.Distinct(StringComparer.OrdinalIgnoreCase))
                if (!S.Desa.Perangkat.Any(p => string.Equals(p.Nama, nama, StringComparison.OrdinalIgnoreCase)))
                    S.Desa.Perangkat.Add(new Perangkat { Nama = nama, Jabatan = "Pelaksana Kegiatan" });
        S.PerbaruiDaftarReferensi();

        // Semula dibuat lebih dulu agar skenario Menjadi bisa ditautkan kepadanya.
        var pilihan = d.Pilihan.OrderBy(x => x.versi == "Semula" ? 0 : 1).ToList();
        SkenarioInfo? infoSemula = null;
        for (int i = 0; i < pilihan.Count; i++)
        {
            var data = h.Versi[pilihan[i].versi];
            foreach (var k in data.Kegiatan)
            {
                if (string.IsNullOrWhiteSpace(k.Lokasi)) k.Lokasi = S.Desa.NamaDesa;
                foreach (var p in k.Paket) if (string.IsNullOrWhiteSpace(p.Lokasi)) p.Lokasi = k.Lokasi;
            }
            if (pilihan[i].versi == "Menjadi" && infoSemula != null) using (ChangeTracker.Suspend()) data.SemulaId = infoSemula.Id;
            var dibuat = S.BuatSkenarioDari(pilihan[i].nama, d.Tahun, data, pilih: i == pilihan.Count - 1);
            if (pilihan[i].versi == "Semula") infoSemula = dibuat;
        }
        Buka("beranda");
        Pesan.Info($"{pilihan.Count} skenario berhasil diimpor ke tahun {d.Tahun}." +
                   (pilihan.Count > 1 ? "\n\nGunakan Simulasi › Bandingkan Skenario atau Laporan › Perubahan APBDes untuk melihat Semula – Menjadi." : ""));
    }

    /// <summary>Perbarui skenario aktif dari Excel hasil ekspor yang sudah diedit (bisa dibatalkan dengan Ctrl+Z).</summary>
    void PerbaruiExcel_Click(object sender, RoutedEventArgs e)
    {
        var a = S.SkenarioAktif;
        if (a == null || S.Data == null) return;
        AkhiriIsian();
        if (!S.BisaUbah) { Pesan.Peringatan($"Skenario \"{a.Nama}\" sudah diposting (terkunci). Batalkan posting dulu, atau pilih skenario lain."); return; }
        var dlg = new OpenFileDialog
        {
            Filter = "File Excel (*.xlsx)|*.xlsx",
            Multiselect = true,
            Title = $"Pilih Excel hasil ekspor yang sudah diedit — akan memperbarui skenario \"{a.Nama}\"",
            InitialDirectory = Folder.DokumenDefault
        };
        if (dlg.ShowDialog(this) != true) return;
        ImporSiskeudes.Hasil h;
        PerbaruiDariExcel.Hasil hasil;
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            h = ImporSiskeudes.Baca(dlg.FileNames);
            hasil = PerbaruiDariExcel.Gabung(S.Data, h, S.Desa.NamaDesa);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Perbarui dari Excel");
            Pesan.Galat("File tidak dapat dibaca sebagai APBDes. Pastikan file hasil ekspor aplikasi (.xlsx) dan sudah disimpan di Excel.", ex);
            return;
        }
        finally { Mouse.OverrideCursor = null; }

        var ringkas = PerbaruiDariExcel.Ringkasan(S.Data, hasil, h, S.Referensi);
        if (!Pesan.Tanya($"Perbarui skenario \"{a.Nama}\" ({a.Tahun}) dari Excel?\n\n{ringkas}\n" +
                         "Lokasi, pola/PKTD paket, catatan, Anggaran Kas, dan Perdes tetap seperti di aplikasi.\nPerubahan bisa dikembalikan dengan Batalkan (Ctrl+Z).")) return;
        foreach (var (k, n) in h.RekeningBaru) if (!S.Referensi.Rekening.Any(r => r.Kode == k)) S.Referensi.Rekening.Add(new RefRekening { Kode = k, Nama = n });
        foreach (var (k, n) in h.KegiatanBaru) if (!S.Referensi.Kegiatan.Any(r => r.Kode == k)) S.Referensi.Kegiatan.Add(new RefKegiatan { Kode = k, Nama = n });
        S.PerbaruiDaftarReferensi();
        S.GantiIsiSkenario(hasil.Data);
        Buka("beranda");
        Pesan.Info($"Skenario \"{a.Nama}\" sudah diperbarui dari Excel. Tekan Batalkan (Ctrl+Z) bila ingin mengembalikan.");
    }

    void FolderData_Click(object sender, RoutedEventArgs e) => UiBantu.BukaFolder(Path.GetDirectoryName(S.FilePath ?? Folder.DokumenDefault)!);
    void FolderCadangan_Click(object sender, RoutedEventArgs e) => UiBantu.BukaFolder(Folder.Cadangan);
    void Keluar_Click(object sender, RoutedEventArgs e) => Close();

    void ResetHalaman()
    {
        _halaman.Clear();
        Isi.Content = null;
        Buka("beranda");
    }

    // ------------------------------------------------------------ tampilan

    void TerapkanZoom(double z)
    {
        z = Math.Round(Math.Clamp(z, 0.8, 1.8), 2);
        Skala.ScaleX = z;
        Skala.ScaleY = z;
        TxtZoom.Text = $"{z * 100:0}%";
        S.Pengaturan.Zoom = z;
    }

    internal void AturZoomUji(double z) => TerapkanZoom(z);

    void Perbesar_Click(object sender, RoutedEventArgs e) => TerapkanZoom(Skala.ScaleX + 0.1);
    void Perkecil_Click(object sender, RoutedEventArgs e) => TerapkanZoom(Skala.ScaleX - 0.1);
    void Normal_Click(object sender, RoutedEventArgs e) => TerapkanZoom(1.0);
    void LayarPenuh_Click(object sender, RoutedEventArgs e) => AlihLayarPenuh();

    void AlihLayarPenuh()
    {
        if (!_layarPenuh)
        {
            _stateSebelumPenuh = WindowState;
            WindowStyle = WindowStyle.None;
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
            _layarPenuh = true;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = _stateSebelumPenuh;
            _layarPenuh = false;
        }
    }

    void SaatTombol(object sender, KeyEventArgs e)
    {
        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        if (e.Key == Key.F11) { AlihLayarPenuh(); e.Handled = true; return; }
        if (e.Key == Key.Escape && _layarPenuh && Keyboard.FocusedElement is not TextBox) { AlihLayarPenuh(); e.Handled = true; return; }
        if (!ctrl && Keyboard.FocusedElement is not TextBox)
        {
            if (e.Key == Key.F1) { Buka("bantuan"); e.Handled = true; }
            else if (e.Key == Key.F3) { Buka("isian"); e.Handled = true; }
            return;
        }
        if (!ctrl) return;
        if (e.Key is Key.OemPlus or Key.Add) { TerapkanZoom(Skala.ScaleX + 0.1); e.Handled = true; }
        else if (e.Key is Key.OemMinus or Key.Subtract) { TerapkanZoom(Skala.ScaleX - 0.1); e.Handled = true; }
        else if (e.Key is Key.D0 or Key.NumPad0) { TerapkanZoom(1.0); e.Handled = true; }
        else if (e.Key == Key.O) { BukaFile_Click(this, e); e.Handled = true; }
        else if (e.Key == Key.P) { Cetak_Click(this, e); e.Handled = true; }
        else if (Keyboard.FocusedElement is not TextBox && Keyboard.FocusedElement is not ComboBox)
        {
            if (e.Key == Key.Z) { AkhiriIsian(); S.Batalkan(); e.Handled = true; }
            else if (e.Key == Key.Y) { AkhiriIsian(); S.Ulangi(); e.Handled = true; }
            else if (e.Key == Key.H) { Sejarah_Click(this, new RoutedEventArgs()); e.Handled = true; }
        }
    }

    void SaatRoda(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        TerapkanZoom(Skala.ScaleX + (e.Delta > 0 ? 0.1 : -0.1));
        e.Handled = true;
    }

    /// <summary>Pertama kali: maksimal (paling lega, seperti Siskeudes). Berikutnya: ukuran & posisi terakhir.</summary>
    void PulihkanJendela()
    {
        if (AppState.ModeUji) return;
        var p = S.Pengaturan;
        var layar = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var simpan = new Rect(p.Kiri, p.Atas, p.Lebar, p.Tinggi);
        if (p.JendelaMaksimal != null && p.Lebar >= MinWidth && p.Tinggi >= MinHeight && layar.IntersectsWith(simpan)
            && simpan.Left >= layar.Left - 50 && simpan.Top >= layar.Top - 20 && simpan.Right <= layar.Right + 50)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = p.Kiri; Top = p.Atas; Width = p.Lebar; Height = p.Tinggi;
            if (p.JendelaMaksimal == true) WindowState = WindowState.Maximized;
        }
        else
        {
            var kerja = SystemParameters.WorkArea;
            Width = Math.Min(1400, kerja.Width);
            Height = Math.Min(860, kerja.Height);
            WindowState = WindowState.Maximized;
        }
    }

    void SimpanUkuranJendela()
    {
        if (AppState.ModeUji || _layarPenuh) return;
        var p = S.Pengaturan;
        var b = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        p.JendelaMaksimal = WindowState == WindowState.Maximized;
        if (!b.IsEmpty) { p.Kiri = b.Left; p.Atas = b.Top; p.Lebar = b.Width; p.Tinggi = b.Height; }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SimpanUkuranJendela();
        AkhiriIsian();
        if (!S.SimpanSegera() &&
            !Pesan.Tanya("Sebagian perubahan GAGAL disimpan ke file (misalnya flashdisk terlepas).\n\n" +
                         "Pilih \"No\" untuk kembali lalu simpan salinan ke lokasi lain lewat File › Simpan Salinan Sebagai.\n" +
                         "Pilih \"Yes\" untuk tetap menutup (perubahan terakhir bisa hilang)."))
        {
            e.Cancel = true;
            return;
        }
        S.TutupFile();
        S.Pengaturan.Simpan();
        base.OnClosing(e);
    }
}
