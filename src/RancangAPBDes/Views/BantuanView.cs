using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>
/// Bantuan › Petunjuk Penggunaan: berbab (daftar isi di kiri), kalimat singkat, langkah bernomor, dan tabel
/// "menu – kegunaan" untuk setiap menu aplikasi.
/// </summary>
public class BantuanView : UserControl
{
    readonly ListBox _nav = Gaya.Nav();
    readonly ScrollViewer _gulir = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    readonly List<(string judul, Action<StackPanel> isi)> _bab = new();

    static Brush B(string k) => (Brush)Application.Current.FindResource(k);

    public BantuanView()
    {
        Bab("Mulai Cepat", MulaiCepat);
        Bab("Layar Utama", LayarUtama);
        Bab("Menu File", MenuFile);
        Bab("Menu Parameter", MenuParameter);
        Bab("Menu Data Entri", MenuDataEntri);
        Bab("Mengisi Tabel Data", MengisiTabel);
        Bab("Menu Simulasi", MenuSimulasi);
        Bab("Menu Laporan & Excel", MenuLaporan);
        Bab("Beranda & Pemeriksaan", BerandaPemeriksaan);
        Bab("Tampilan & Bantuan", MenuTampilanBantuan);
        Bab("Pintasan Keyboard", Pintasan);
        Bab("Keamanan Data", KeamananData);
        Bab("Tanya Jawab", TanyaJawab);

        foreach (var (judul, _) in _bab) _nav.Items.Add(Gaya.ItemNav(judul));
        _nav.SelectionChanged += (_, _) => Tampilkan(_nav.SelectedIndex);
        var bingkai = new Border { Background = Brushes.White, BorderBrush = B("Garis"), BorderThickness = new Thickness(1), Child = _gulir };
        Content = Gaya.DenganNav(_nav, bingkai);
        _nav.SelectedIndex = 0;
    }

    public int JumlahBab => _bab.Count;
    public void BukaBab(int i) => _nav.SelectedIndex = Math.Clamp(i, 0, _bab.Count - 1);

    void Bab(string judul, Action<StackPanel> isi) => _bab.Add((judul, isi));

    void Tampilkan(int i)
    {
        if (i < 0 || i >= _bab.Count) return;
        var sp = new StackPanel { Margin = new Thickness(20, 14, 20, 20), MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(new TextBlock { Text = _bab[i].judul, FontSize = Huruf.Besar, FontWeight = FontWeights.SemiBold, Foreground = B("PrimerGelap"), Margin = new Thickness(0, 0, 0, 8) });
        _bab[i].isi(sp);
        sp.Children.Add(new TextBlock
        {
            Text = $"{TentangWindow.NamaAplikasi} versi {TentangWindow.Versi} · dikembangkan oleh {TentangWindow.Pengembang}",
            Style = (Style)Application.Current.FindResource("TeksRedup"), FontSize = Huruf.Kecil, Margin = new Thickness(0, 20, 0, 0), TextWrapping = TextWrapping.Wrap
        });
        _gulir.Content = sp;
        _gulir.ScrollToTop();
    }

    // ------------------------------------------------------------ blok tulisan

    static void Sub(StackPanel sp, string teks) =>
        sp.Children.Add(new TextBlock { Text = teks, Style = (Style)Application.Current.FindResource("SubJudul"), Margin = new Thickness(0, 12, 0, 6) });

    static void Par(StackPanel sp, string teks) =>
        sp.Children.Add(new TextBlock { Text = teks, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });

    /// <summary>Langkah bernomor.</summary>
    static void Langkah(StackPanel sp, params string[] langkah)
    {
        for (int i = 0; i < langkah.Length; i++)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var no = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = B("Primer"), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = (i + 1).ToString(), Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = Huruf.Kecil, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            var t = Kaya(langkah[i]);
            t.Margin = new Thickness(0, 2, 0, 0);
            Grid.SetColumn(t, 1);
            g.Children.Add(no); g.Children.Add(t);
            sp.Children.Add(g);
        }
    }

    /// <summary>Butir tanpa nomor.</summary>
    static void Butir(StackPanel sp, params string[] butir)
    {
        foreach (var b in butir)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new TextBlock { Text = "•", FontWeight = FontWeights.Bold, Foreground = B("Primer") });
            var t = Kaya(b);
            Grid.SetColumn(t, 1);
            g.Children.Add(t);
            sp.Children.Add(g);
        }
    }

    /// <summary>Tabel dua kolom: nama menu/tombol (tebal) – kegunaannya.</summary>
    static void Tabel(StackPanel sp, params (string nama, string guna)[] baris)
    {
        var g = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int i = 0; i < baris.Length; i++)
        {
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var latar = i % 2 == 0 ? B("LatarPanel") : Brushes.White;
            var a = new Border { Background = latar, Padding = new Thickness(8, 5, 8, 5), BorderBrush = B("Garis"), BorderThickness = new Thickness(0, 0, 0, 1),
                Child = new TextBlock { Text = baris[i].nama, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap } };
            var t = Kaya(baris[i].guna);
            var b = new Border { Background = latar, Padding = new Thickness(8, 5, 8, 5), BorderBrush = B("Garis"), BorderThickness = new Thickness(0, 0, 0, 1), Child = t };
            Grid.SetRow(a, i); Grid.SetRow(b, i); Grid.SetColumn(b, 1);
            g.Children.Add(a); g.Children.Add(b);
        }
        sp.Children.Add(new Border { BorderBrush = B("Garis"), BorderThickness = new Thickness(1, 1, 1, 0), Child = g, Margin = new Thickness(0, 0, 0, 8) });
    }

    /// <summary>Kotak tips/perhatian.</summary>
    static void Tips(StackPanel sp, string teks, bool perhatian = false)
    {
        sp.Children.Add(new Border
        {
            Background = B(perhatian ? "KuningMuda" : "PrimerMuda"), BorderBrush = perhatian ? new SolidColorBrush(Color.FromRgb(0xD4, 0xA0, 0x17)) : B("Primer"),
            BorderThickness = new Thickness(4, 0, 0, 0), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 4, 0, 10),
            Child = Kaya((perhatian ? "**Perhatian:** " : "**Tips:** ") + teks)
        });
    }

    /// <summary>TextBlock dengan **tebal** sederhana.</summary>
    static TextBlock Kaya(string teks)
    {
        var t = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var bagian = teks.Split("**");
        for (int i = 0; i < bagian.Length; i++)
            if (bagian[i] != "") t.Inlines.Add(new Run(bagian[i]) { FontWeight = i % 2 == 1 ? FontWeights.SemiBold : FontWeights.Normal });
        return t;
    }

    // ------------------------------------------------------------ isi bab

    static void MulaiCepat(StackPanel sp)
    {
        Par(sp, "Aplikasi ini untuk menyusun dan mencoba-coba APBDes saat musyawarah, sebelum diinput ke Siskeudes. Tidak terhubung ke Siskeudes dan tidak butuh internet. Semua perubahan tersimpan otomatis.");
        Sub(sp, "Lima langkah pertama");
        Langkah(sp,
            "Isi identitas desa dan nama pelaksana: **Data Entri › Data Umum Desa**.",
            "Pilih **Tahun** dan **Skenario** di bilah alat (atas). Satu tahun boleh punya beberapa skenario.",
            "Isi anggaran: **Data Entri › Penganggaran › Isian Data Anggaran** (F3) — kegiatan, pendapatan, belanja, pembiayaan.",
            "Periksa hasilnya di **Beranda** (tombol Beranda di bilah alat): sisa dana per sumber dana, kesalahan, dan solusinya.",
            "Setelah disepakati: **Posting APBDes**, lalu cetak di **Laporan** atau ekspor Excel untuk diinput ke Siskeudes.");
        Tips(sp, "punya APBDes dari Siskeudes? Pakai **File › Impor APBDes dari Excel** agar tidak mengetik ulang.");
        Sub(sp, "Istilah penting");
        Tabel(sp,
            ("Skenario", "Satu versi rancangan APBDes, mis. \"Usulan Kades\" atau \"Hasil Musdes\". Bebas dicoba tanpa merusak versi lain."),
            ("Posting", "Mengunci skenario yang sudah disepakati agar tidak berubah."),
            ("Semula – Menjadi", "Perbandingan APBDes sebelum dan sesudah perubahan."),
            ("Sumber dana", "Kode asal dana: DDS (Dana Desa), ADD, PAD, PBH, PBP, PBK, DLL, SWD."),
            ("PKA", "Pelaksana Kegiatan Anggaran (perangkat desa yang memegang kegiatan)."));
    }

    static void LayarUtama(StackPanel sp)
    {
        Sub(sp, "Bilah alat (di bawah menu)");
        Tabel(sp,
            ("Beranda", "Dasbor skenario aktif (kartu angka & grafik), langkah kerja, dan pemeriksaan."),
            ("Isian Data Anggaran", "Tempat mengisi kegiatan, pendapatan, belanja, dan pembiayaan."),
            ("Bandingkan", "Membandingkan dua skenario (Semula – Menjadi)."),
            ("Tahun / Skenario", "Memilih data yang sedang dikerjakan. Label DRAFT = masih bisa diubah, POSTING = terkunci."),
            ("↶ Batalkan / ↷ Ulangi", "Mundur atau maju satu langkah perubahan (Ctrl+Z / Ctrl+Y)."),
            ("☰ Sejarah", "Daftar 10 langkah terakhir; klik salah satu untuk kembali ke keadaan itu (Ctrl+H)."),
            ("Cetak / Excel", "Pratinjau laporan dan ekspor Excel."),
            ("A− 100% A+", "Memperkecil/memperbesar tampilan."));
        Sub(sp, "Bilah status (paling bawah)");
        Butir(sp,
            "**Sisa dana**: sisa setiap sumber dana. Hijau = cukup, merah = kurang. Klik kodenya untuk melihat dana itu dipakai untuk apa saja.",
            "**Status simpan** di kanan bawah: menunjukkan kapan data terakhir tersimpan otomatis.");
        Sub(sp, "Bingkai halaman");
        Par(sp, "Setiap halaman memiliki judul hijau (nama desa, tahun, skenario), judul halaman berwarna merah tua, dan jalur menunya. Tombol **Tutup** kembali ke Beranda.");
    }

    static void MenuFile(StackPanel sp)
    {
        Tabel(sp,
            ("Buka File Data… (Ctrl+O)", "Membuka file data .apbdes lain, mis. dari flashdisk."),
            ("Buat File Data Baru…", "Membuat file data kosong, mis. untuk desa lain."),
            ("Simpan Salinan Sebagai…", "Menyalin seluruh data ke lokasi lain (flashdisk, folder lain)."),
            ("Impor APBDes dari Excel…", "Membaca Excel ekspor Siskeudes (RAB, Pendapatan, Pembiayaan) atau buku kerja APP APBDes menjadi skenario baru. File berisi SEMULA dan MENJADI menjadi dua skenario."),
            ("Perbarui Skenario Aktif dari Excel…", "Membaca Excel hasil ekspor yang sudah Anda edit dan memperbarui skenario aktif. Ringkasan perubahan tampil sebelum diterapkan; bisa dibatalkan."),
            ("Buka Folder File Data", "Membuka folder Dokumen\\Rancang APBDes di Windows Explorer."),
            ("Buka Folder Cadangan Otomatis", "Membuka folder cadangan (30 cadangan terakhir)."),
            ("Keluar (Alt+F4)", "Menutup aplikasi. Data sudah tersimpan otomatis."));
        Tips(sp, "sebelum mengimpor atau memperbarui dari Excel, simpan dulu file di Excel dan tutup.");
    }

    static void MenuParameter(StackPanel sp)
    {
        Par(sp, "Parameter berisi daftar kode yang dipakai di semua tahun dan semua skenario. Biasanya cukup diisi sekali.");
        Tabel(sp,
            ("Rekening APB Desa", "Kode akun 4 (pendapatan), 5 (belanja), 6 (pembiayaan). Rincian memakai kode 4 tingkat, mis. 5.2.1.01."),
            ("Sumber Dana", "Kode sumber dana (DDS, ADD, PAD, …)."),
            ("Bidang / Sub Bidang", "Bidang 1–5 dan sub bidangnya."),
            ("Referensi Kegiatan", "±300 kode kegiatan resmi, mis. 1.4.10. Dipakai saat memilih kegiatan."),
            ("Satuan", "Satuan volume (orang, bulan, paket, m2, …)."),
            ("Aturan Batas Belanja", "Batas persen yang ingin diperiksa di Beranda, mis. maks. 30%. Bisa diaktifkan/nonaktifkan."),
            ("Pelaksana Kegiatan", "Nama perangkat desa (PKA). Tabel menampilkan jumlah kegiatan dan pagu tiap orang."));
        Sub(sp, "Tombol di halaman Parameter");
        Tabel(sp,
            ("Cari (Ctrl+F)", "Ketik kode atau kata, mis. 5.2.1 atau jalan desa. Esc untuk mengosongkan."),
            ("Dipakai di › (Rekening)", "Klik dua kali kode rekening (atau tombol Dipakai di ›) untuk melihat kegiatan dan rincian yang memakainya di skenario aktif. Kode induk, mis. 5.2.1, mencakup semua turunannya."),
            ("Dipakai di › (Sumber Dana)", "Klik dua kali sumber dana, mis. PAD atau DDS (atau tombol Dipakai di ›), untuk membuka Penggunaan Sumber Dana: asal dananya, kegiatan yang memakainya, dan sisanya."),
            ("Impor…", "Menambah/memperbarui kode dari Excel berisi kolom Kode dan Nama."),
            ("Cetak…", "Mencetak atau menyimpan PDF daftar kode."),
            ("Ekspor…", "Menyimpan seluruh daftar kode ke Excel."),
            ("Lengkapi", "Menambah kode bawaan yang belum ada (yang sudah ada tidak diubah)."));
    }

    static void MenuDataEntri(StackPanel sp)
    {
        Tabel(sp,
            ("Data Umum Desa", "Nama desa, kecamatan, kabupaten, kepala desa, sekdes, kaur keuangan, dan daftar Pelaksana Kegiatan."),
            ("Perencanaan › RPJMDes dan RKPDes", "Visi-misi, kegiatan RPJMDes, pagu indikatif, dan RKPDes tahun berjalan. Tombol \"Kirim ke Isian Data Anggaran\" membuat kegiatannya otomatis."),
            ("Penganggaran › Isian Data Anggaran (F3)", "Tempat utama mengisi APBDes (lihat bab berikut)."),
            ("Penganggaran › Impor / Perbarui dari Excel", "Sama dengan menu File."),
            ("Penganggaran › Anggaran Kas Desa", "Jadwal pencairan per bulan untuk tiap kegiatan dan pendapatan. Ada tombol Bagi Rata 12 Bulan."),
            ("Penganggaran › Peraturan APBDes", "Nomor dan tanggal Perdes APBDes dan Perkades penjabarannya."),
            ("Penganggaran › Posting APBDes", "Mengunci skenario yang sudah disepakati. Pilih lagi untuk membatalkan posting."));
        Sub(sp, "Isian Data Anggaran terdiri dari 5 bagian");
        Tabel(sp,
            ("1. Kegiatan", "Bidang › Sub Bidang › Kegiatan › Paket Kegiatan. Menambah, mengubah, menghapus kegiatan dan paket."),
            ("2. Pendapatan", "RAP (pilih kode rekening) › RAP Rinci (uraian, volume, satuan, harga, sumber dana)."),
            ("3. Belanja", "Bidang › Kegiatan › Paket › RAB (pilih rekening) › RAB Rinci. Hapus kegiatan juga bisa dari sini."),
            ("4. Pembiayaan 1", "Penerimaan pembiayaan, mis. SiLPA."),
            ("5. Pembiayaan 2", "Pengeluaran pembiayaan, mis. penyertaan modal BUMDes."));
        Tips(sp, "satu kegiatan boleh memakai beberapa sumber dana: buat satu paket per sumber dana, atau pilih sumber dana per baris RAB Rinci.");
        Tips(sp, "kode rekening tidak ada di daftar saat menambah RAB/RAP? Di jendela pilih rekening tekan **+ Rekening Baru…** (kiri bawah), isi kode 4 tingkat dan namanya, lalu **Simpan & Pilih**. Kode tersimpan permanen di Parameter.");
    }

    static void MengisiTabel(StackPanel sp)
    {
        Par(sp, "Semua halaman data memakai cara yang sama: tabel di atas, isian di bawah.");
        Langkah(sp,
            "Pilih baris di tabel. Isinya tampil lengkap di bawah.",
            "Tekan **Tambah** (Insert) untuk data baru, atau **Ubah** (F2) untuk mengubah.",
            "Isi kotak-kotaknya. Tombol **…** di samping kode membuka daftar pilihan yang bisa dicari.",
            "Tekan **Simpan** (Ctrl+S), atau **Batal** (Esc) untuk membatalkan.");
        Sub(sp, "Cara cepat");
        Tabel(sp,
            ("Klik dua kali / Enter", "Masuk ke tingkat berikutnya: Bidang › Kegiatan › Paket › RAB › RAB Rinci. Di tabel paling bawah, klik dua kali = Ubah."),
            ("Hapus (Delete)", "Menghapus baris terpilih setelah konfirmasi. Bisa dibatalkan (Ctrl+Z)."),
            ("Cari (Ctrl+F)", "Menyaring tabel. Di Belanja › Kegiatan, pencarian mencakup semua bidang."),
            ("Belum ada RAB", "Menampilkan kegiatan yang pagunya masih Rp 0."),
            ("Hapus Kegiatan… / Hapus Semua Pagu 0…", "Menghapus kegiatan beserta paket dan RAB-nya; tampil sumber dana yang kembali."));
        Tips(sp, "angka desimal memakai koma, mis. 2,5. Jumlah selalu dihitung Volume × Harga Satuan. Uraian rincian maks. 50 karakter (sama dengan Siskeudes).");
    }

    static void MenuSimulasi(StackPanel sp)
    {
        Tabel(sp,
            ("Sejarah Perubahan (Ctrl+H)", "10 langkah terakhir beserta jam dan keterangannya. Klik satu langkah untuk kembali ke keadaan itu; langkah sesudahnya masih bisa diklik untuk maju lagi."),
            ("Skenario Baru (kosong)…", "Membuat skenario tanpa isi."),
            ("Salin Skenario Ini…", "Menyalin skenario aktif untuk dicoba-coba. Yang asli tetap aman."),
            ("Buat APBDes Tahun Baru…", "Membuat APBDes tahun berikutnya dari skenario aktif. Centang kode rekening yang tetap direncanakan."),
            ("Buat Perubahan APBDes…", "Untuk perubahan di tengah tahun. Salinan tertaut ke APBDes Semula; Beranda otomatis menghitung Semula – Menjadi."),
            ("Tautkan ke APBDes Semula…", "Menandai skenario sebagai perubahan dari skenario lain."),
            ("Ganti Nama / Hapus Skenario…", "Mengganti nama atau menghapus skenario aktif."),
            ("Bandingkan Skenario", "Tabel Semula – Menjadi – Bertambah/(Berkurang) untuk dua skenario."));
        Tips(sp, "sebelum mencoba perubahan besar, pakai **Salin Skenario Ini** agar ada versi cadangan.");
    }

    static void MenuLaporan(StackPanel sp)
    {
        Tabel(sp,
            ("Ringkasan APBDes (Beranda)", "Membuka Beranda."),
            ("Pratinjau & Cetak Laporan… (Ctrl+P)", "Memilih laporan, melihat pratinjau, lalu mencetak. Pilih printer \"Microsoft Print to PDF\" untuk menyimpan PDF."),
            ("Penggunaan Sumber Dana…", "Asal dan pemakaian tiap sumber dana: kegiatan, rincian, dan persentasenya."),
            ("Kegiatan per Pelaksana (PKA)…", "Daftar kegiatan yang dipegang tiap pelaksana."),
            ("Ekspor ke Excel…", "Ringkasan, pendapatan, belanja, dan pembiayaan dalam satu file Excel."),
            ("Ekspor Excel Format Siskeudes…", "RAB per kegiatan seperti cetakan Siskeudes. Bisa memakai kolom Semula–Menjadi."),
            ("Ekspor Excel APP APBDes…", "Buku kerja lengkap: BERANDA (dashboard), Ringkasan, Tracking Triwulan, RAB per kegiatan, Pendapatan & Pembiayaan. Semua total memakai rumus Excel."));
        Sub(sp, "Daftar laporan cetak");
        Butir(sp,
            "Ringkasan APBDes, Lampiran 1a/1b/1c, RPJMDes, RKPDes.",
            "Rencana Anggaran Pendapatan, RAB per Kegiatan, Rencana Anggaran Pembiayaan, Rencana Anggaran Kas.",
            "Penggunaan per Sumber Dana, Kegiatan per Pelaksana, Publikasi Penggunaan Dana Desa.",
            "Perubahan APBDes (Semula – Menjadi), Daftar Siap Input Siskeudes.",
            "Daftar Kode Rekening dan Daftar Bidang/Kegiatan.");
        Sub(sp, "Mengedit di Excel lalu memperbarui aplikasi");
        Langkah(sp,
            "Ekspor Excel APP APBDes dari skenario yang dikerjakan.",
            "Edit di Excel pada kolom **MENJADI** (volume, satuan, harga, sumber dana, tambah/hapus baris), lalu simpan.",
            "Di aplikasi: **File › Perbarui Skenario Aktif dari Excel**. Periksa ringkasan perubahan, lalu tekan Ya.");
    }

    static void BerandaPemeriksaan(StackPanel sp)
    {
        Par(sp, "Beranda dibuka pertama kali saat aplikasi dijalankan. Bagian atasnya adalah **dasbor** skenario yang sedang aktif; ganti Tahun/Skenario di bilah alat dan dasbor langsung berubah.");
        Tabel(sp,
            ("Pita hijau", "Tahun, nama skenario, desa, status Draft/Posting, kemajuan langkah kerja, dan tombol status pemeriksaan (klik untuk melihat peringatan)."),
            ("Kartu angka", "Pendapatan, belanja (dengan % dari total dana), surplus/defisit, pembiayaan netto, dan dana belum dialokasikan / kekurangan dana."),
            ("Belanja per Bidang", "Diagram batang jumlah dan persen belanja tiap bidang."),
            ("Komposisi Dana", "Diagram donat porsi tiap sumber dana. Klik nama sumber dana untuk melihat dipakai di kegiatan apa saja."),
            ("Serapan Sumber Dana", "Batang dipakai dibanding pagu. Merah = KURANG (belanja melebihi dana). Klik untuk rinciannya."),
            ("10 Kegiatan Terbesar", "Kegiatan dengan pagu terbesar. Klik untuk membuka kegiatan itu."),
            ("Belanja per Jenis", "Diagram kolom Belanja Pegawai, Barang/Jasa, Modal, dan Tak Terduga."),
            ("Kesehatan Anggaran", "Jumlah kesalahan, perhatian, kegiatan tanpa RAB, aturan terpenuhi, dan keseimbangan anggaran."),
            ("Langkah Kerja", "Daftar 10 langkah seperti Siskeudes, dengan status selesai/belum dan tombol Buka/Lihat."),
            ("Perubahan terhadap Semula", "Tampil bila skenario adalah Perubahan APBDes: Semula – Menjadi, kecukupan dana, kegiatan baru/berubah."),
            ("Dana per Sumber Dana", "Pagu, dipakai, sisa tiap sumber dana. Klik dua kali barisnya untuk rincian pemakaian."),
            ("Belanja per Bidang", "Jumlah dan persentase belanja tiap bidang."),
            ("Cek Aturan", "Hasil Aturan Batas Belanja dari Parameter."),
            ("Peringatan & Catatan", "Kesalahan (✖), perhatian (⚠), dan info (ℹ). Setiap kesalahan disertai Solusi dan tombol menuju tempat perbaikannya."),
            ("Catatan Musyawarah", "Catatan bebas yang ikut tercetak di laporan ringkasan."));
        Sub(sp, "Pemeriksaan regulasi otomatis");
        Butir(sp,
            "**Permendes PDT 11/2026**: Dana Desa (DDS) tidak boleh untuk honor/Siltap/jaminan sosial perangkat & BPD, perjalanan dinas luar kabupaten, tempat ibadah, bimtek aparatur; kantor/balai desa maks. Rp25 juta tanpa upah; upah Padat Karya Tunai 30%–50%.",
            "**PMK 82/2026**: ADD diprioritaskan untuk Penghasilan Tetap (Siltap).",
            "Arahkan kursor ke peringatan bertanda [Permendes …] atau [PMK …] untuk melihat tanggal dan pokok aturannya.");
        Tips(sp, "agar pemeriksaan tepat, pakai kode **DDS** untuk Dana Desa dan **ADD** untuk Alokasi Dana Desa, dan tandai paket padat karya sebagai **PKTD**.", perhatian: true);
    }

    static void MenuTampilanBantuan(StackPanel sp)
    {
        Sub(sp, "Menu Tampilan");
        Tabel(sp,
            ("Perbesar / Perkecil (Ctrl + / Ctrl −)", "Mengubah ukuran tampilan. Bisa juga Ctrl + roda mouse."),
            ("Ukuran Normal (Ctrl+0)", "Kembali ke 100%."),
            ("Layar Penuh (F11)", "Untuk proyektor saat musyawarah. Tekan F11 atau Esc untuk keluar."));
        Sub(sp, "Menu Bantuan");
        Tabel(sp,
            ("Petunjuk Penggunaan (F1)", "Halaman ini."),
            ("Dasar Hukum", "Daftar peraturan. Arahkan kursor untuk tanggal ditetapkan dan pokok aturan."),
            ("Tentang", "Versi aplikasi, pengembang, tanggal, dan ringkasan alur kerja."));
    }

    static void Pintasan(StackPanel sp)
    {
        Tabel(sp,
            ("F1", "Petunjuk Penggunaan"),
            ("F3", "Isian Data Anggaran"),
            ("F11", "Layar penuh"),
            ("Ctrl+O", "Buka file data"),
            ("Ctrl+P", "Pratinjau & cetak laporan"),
            ("Ctrl+Z / Ctrl+Y", "Batalkan / Ulangi"),
            ("Ctrl+H", "Sejarah perubahan"),
            ("Ctrl+F", "Cari di tabel"),
            ("Ctrl+S", "Simpan isian"),
            ("Esc", "Batal mengisi / kosongkan pencarian"),
            ("Insert / F2 / Delete", "Tambah / Ubah / Hapus baris"),
            ("Enter / klik dua kali", "Buka tingkat berikutnya"),
            ("Ctrl + / Ctrl − / Ctrl+0", "Perbesar / perkecil / normal"));
    }

    static void KeamananData(StackPanel sp)
    {
        Butir(sp,
            "Semua perubahan **tersimpan otomatis** ke file .apbdes di folder Dokumen\\Rancang APBDes.",
            "Setiap kali file dibuka, **cadangan otomatis** dibuat (30 terakhir disimpan). Buka lewat File › Buka Folder Cadangan Otomatis.",
            "Untuk membawa data ke komputer lain: **File › Simpan Salinan Sebagai** ke flashdisk, lalu di komputer lain **File › Buka File Data**.",
            "Skenario yang sudah **diposting** terkunci dan tidak bisa berubah tanpa membatalkan posting.",
            "Data di aplikasi ini **tidak** mengubah data Siskeudes. Data resmi tetap di Siskeudes.");
        Tips(sp, "salah menghapus? Tekan Ctrl+Z, atau buka ☰ Sejarah dan klik langkah sebelum penghapusan.");
    }

    static void TanyaJawab(StackPanel sp)
    {
        void T(string tanya, string jawab)
        {
            sp.Children.Add(new TextBlock { Text = tanya, FontWeight = FontWeights.SemiBold, Foreground = B("PrimerGelap"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 2) });
            var j = Kaya(jawab);
            j.Margin = new Thickness(0, 0, 0, 4);
            sp.Children.Add(j);
        }
        T("Bagaimana tahu kegiatan mana yang belum ada RAB?", "Di Beranda langkah 5 tertulis kodenya. Tekan **Lihat**, atau di Belanja › Kegiatan tekan **Belum ada RAB**.");
        T("Sumber dana tampil merah, artinya apa?", "Belanja dari sumber dana itu melebihi pagunya. Lihat Solusi di Beranda: kurangi belanja, pindahkan ke sumber dana lain, atau tambah pendapatannya.");
        T("PAD/ADD/DDS dipakai untuk apa saja?", "Klik kodenya di bilah **Sisa dana** (bawah), atau Laporan › Penggunaan Sumber Dana.");
        T("Kegiatan seorang pelaksana apa saja?", "Data Entri › Data Umum Desa › Pelaksana Kegiatan, lalu klik dua kali namanya.");
        T("Bagaimana membuat APBDes tahun depan?", "Pilih APBDes tahun ini, lalu **Simulasi › Buat APBDes Tahun Baru**. Centang kode rekening yang tetap direncanakan.");
        T("Ada perubahan anggaran di tengah tahun?", "Pilih APBDes yang sudah diposting, lalu **Simulasi › Buat Perubahan APBDes**. Tambahkan kegiatan atau ubah nilainya; Beranda menghitung Semula – Menjadi otomatis.");
        T("Bisakah mengedit di Excel?", "Bisa. Ekspor Excel APP APBDes, edit kolom MENJADI, simpan, lalu **File › Perbarui Skenario Aktif dari Excel**.");
        T("Bagaimana menyimpan laporan sebagai PDF?", "Laporan › Pratinjau & Cetak, tekan Cetak, lalu pilih printer **Microsoft Print to PDF**.");
        T("Tombol hapus/ubah tidak aktif?", "Skenario mungkin sudah diposting (label POSTING). Batalkan posting lewat Data Entri › Penganggaran › Batalkan Posting APBDes.");
    }
}
