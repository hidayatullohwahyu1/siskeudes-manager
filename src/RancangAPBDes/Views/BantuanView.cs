using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RancangAPBDes.Core;

namespace RancangAPBDes.Views;

/// <summary>Bantuan › Petunjuk Penggunaan.</summary>
public class BantuanView : UserControl
{
    public BantuanView()
    {
        var sp = new StackPanel { Margin = new Thickness(16, 12, 16, 16), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };


        void Bagian(string judul, params string[] butir)
        {
            sp.Children.Add(new TextBlock { Text = judul, Style = (Style)Application.Current.FindResource("SubJudul") });
            foreach (var b in butir)
            {
                var g = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.Children.Add(new TextBlock { Text = "•", FontWeight = FontWeights.Bold });
                var t = new TextBlock { Text = b, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(t, 1);
                g.Children.Add(t);
                sp.Children.Add(g);
            }
        }

        Bagian("Tujuan aplikasi",
            "Siskeudes Manager Merden dipakai untuk menyusun dan mencoba-coba rencana anggaran desa saat musyawarah, SEBELUM diinput dan diposting di Siskeudes.",
            "Aplikasi ini tidak terhubung ke Siskeudes dan tidak mengubah data Siskeudes. Penatausahaan (SPP, pencairan, dll.) tetap dilakukan di Siskeudes.",
            "Bekerja penuh tanpa internet. Semua perubahan tersimpan otomatis.");

        Bagian("Urutan kerja (sama seperti Siskeudes)",
            "1. Data Entri › Data Umum Desa: nama desa, kepala desa, dan daftar Pelaksana Kegiatan (PKA). Tabel pelaksana menampilkan jumlah kegiatan & pagu tiap orang; klik dua kali nama untuk melihat kegiatannya (juga lewat Laporan › Kegiatan per Pelaksana).",
            "2. Data Entri › Penganggaran › Isian Data Anggaran (F3):",
            "    • Kegiatan: Bidang › Sub Bidang › Kegiatan › Paket Kegiatan.",
            "    • Pendapatan: RAP (pilih rekening) › RAP Rinci (uraian, volume, satuan, harga, sumber dana).",
            "    • Belanja: Kegiatan › Paket › RAB (pilih rekening) › RAB Rinci.",
            "    • Satu kegiatan boleh memakai beberapa sumber dana (mis. ADD, PBH, PAD, DLL): buat satu paket per sumber dana, atau pilih sumber dana per baris RAB Rinci. Kolom Sumber Dana dan isian \"Sumber Dana\" di data kegiatan menampilkan komposisinya otomatis.",
            "    • Pembiayaan 1 (penerimaan, mis. SiLPA) dan Pembiayaan 2 (pengeluaran, mis. penyertaan modal).",
            "Sumber dana dipakai untuk apa saja: klik kode di bilah \"Sisa dana\" (bawah layar), klik dua kali baris di Beranda › Dana per Sumber Dana, atau menu Laporan › Penggunaan Sumber Dana. Tersedia juga laporan cetak \"Penggunaan per Sumber Dana\".",
            "3. Beranda: lihat sisa dana per sumber dana, keseimbangan APBDes, dan peringatan. Setiap kesalahan disertai Solusi (angka yang perlu dikurangi/ditambah) dan tombol untuk langsung ke tempat perbaikannya.",
            "4. Data Entri › Penganggaran › Posting APBDes: kunci skenario yang sudah disepakati.",
            "5. Laporan: cetak/PDF atau ekspor Excel, termasuk Daftar Siap Input Siskeudes dan Perubahan APBDes (Semula – Menjadi).");

        Bagian("Perencanaan (sebelum penganggaran)",
            "Data Entri › Perencanaan › RPJMDes dan RKPDes: isi periode & visi, misi, lalu Kegiatan RPJMDes beserta tahun pelaksanaannya.",
            "RKPDes mengikuti tahun skenario aktif: isi Pagu Indikatif per sumber dana, lalu tekan \"Ambil dari RPJMDes\" dan tandai kegiatan Disepakati atau Cadangan.",
            "Tekan \"Kirim ke Isian Data Anggaran\" untuk membuat kegiatan & paket di skenario aktif; rincian RAB diisi di Isian Data Anggaran › 3. Belanja.");

        Bagian("Anggaran Kas Desa",
            "Data Entri › Penganggaran › Anggaran Kas Desa: jadwalkan anggaran setiap kegiatan dan rekening pendapatan per bulan.",
            "Klik dua kali sel bulan untuk mengisi, atau gunakan \"Bagi Rata 12 Bulan\". Kolom Belum Dijadwalkan harus 0 (hijau).");

        Bagian("Mulai dari APBDes yang sudah ada",
            "File › Impor APBDes dari Excel: pilih file RAB per kegiatan, Rencana Anggaran Pendapatan, dan Rencana Anggaran Pembiayaan dari Siskeudes (boleh sekaligus), atau buku kerja APP APBDes.",
            "Jika file berisi kolom SEMULA dan MENJADI, aplikasi membuat dua skenario sehingga bisa langsung dibandingkan.",
            "Baris yang jumlahnya tidak sama dengan Volume × Harga Satuan ditampilkan untuk dicek, karena Siskeudes selalu memakai rumus tersebut.");

        Bagian("Pemeriksaan regulasi otomatis (TA 2027)",
            "Permendes PDT Nomor 11 Tahun 2026 (Rincian Prioritas Penggunaan Dana Desa): Beranda memberi peringatan bila Dana Desa (DDS) dipakai untuk honorarium/Siltap/jaminan sosial Kepala Desa, perangkat, atau BPD; perjalanan dinas luar kabupaten (5.2.3.02); tempat ibadah; bimtek/studi banding aparatur; kantor/balai Desa lebih dari Rp25 juta atau memuat upah; serta upah Padat Karya Tunai di luar 30%–50% dari biaya kegiatan (paket bertanda PKTD).",
            "PMK Nomor 82 Tahun 2026: ADD hasil pemotongan DAU diprioritaskan untuk Penghasilan Tetap. Beranda mengingatkan bila Siltap dibiayai selain ADD padahal ADD dipakai untuk belanja lain.",
            "Laporan › Publikasi Penggunaan Dana Desa: daftar kegiatan, lokasi, besaran Dana Desa, dan sumber dana untuk baliho/papan informasi (Permendes Pasal 15).",
            "Pemeriksaan ini membantu, bukan pengganti verifikasi pendamping/kecamatan. Hal yang butuh dokumen (berita acara Musdes, rekomendasi APIP, data penerima) tetap dicek manual.");

        Bagian("Perubahan APBDes di tengah tahun (regulasi/kebijakan baru)",
            "Pilih APBDes yang sudah diposting, lalu Simulasi › Buat Perubahan APBDes. Seluruh isi disalin ke skenario Perubahan yang tertaut ke APBDes Semula; Semula tetap utuh.",
            "Tambahkan kegiatan baru di Isian Data Anggaran (kode kegiatan resmi tersedia lewat tombol …) dan isi RAB dengan kode rekening yang diperlukan; ubah pendapatan/pembiayaan bila ada tambahan dana.",
            "Beranda otomatis menghitung Semula – Menjadi – Bertambah/(Berkurang), daftar kegiatan baru/berubah beserta rekening barunya, kecukupan dana per sumber dana, dan apakah APBDes Perubahan masih seimbang.",
            "Skenario hasil impor Semula/Menjadi otomatis tertaut. Untuk skenario lain gunakan Simulasi › Tautkan ke APBDes Semula. Laporan Perubahan dan ekspor Excel otomatis memakai Semula yang tertaut.");

        Bagian("Membuat APBDes tahun baru",
            "Pilih skenario tahun berjalan (mis. APBDes yang sudah diposting), lalu Simulasi › Buat APBDes Tahun Baru.",
            "Centang kode rekening yang tetap direncanakan: pendapatan, rekening belanja per kegiatan (mis. 5.1.1.01 Siltap), dan pembiayaan. Kegiatan ikut terbawa bila ada rekening belanjanya yang dicentang.",
            "Pilih membawa nilai (volume & harga) atau hanya kode dan uraian (volume 0, harga satuan tetap sebagai acuan).",
            "Anggaran Kas, nomor Perdes, dan catatan tidak dibawa. Skenario sumber tidak berubah. Kegiatan baru ditambah di Isian Data Anggaran.");

        Bagian("Edit di Excel lalu perbarui aplikasi",
            "Ekspor Excel APP APBDes, edit di Excel (volume, satuan, harga satuan, sumber dana, uraian, tambah/hapus baris rincian, pendapatan & pembiayaan), lalu SIMPAN file di Excel.",
            "Di aplikasi pilih skenario yang sama, lalu File › Perbarui Skenario Aktif dari Excel. Aplikasi menampilkan ringkasan perubahan (pendapatan, belanja, kegiatan berubah/baru/dihapus) sebelum diterapkan.",
            "Edit kolom MENJADI (bila hanya kolom SEMULA yang diubah pada APBDes murni, aplikasi memakai kolom SEMULA). Jumlah selalu dihitung Volume × Harga Satuan.",
            "Lokasi, pola/PKTD paket, catatan, Anggaran Kas, dan Perdes tetap dari aplikasi. Lembar kegiatan yang dihapus di Excel ikut menghapus kegiatannya. Semua perubahan bisa dikembalikan dengan Batalkan (Ctrl+Z).");

        Bagian("Ekspor Excel APP APBDes",
            "Laporan › Ekspor Excel APP APBDes: membuat buku kerja berisi BERANDA (dashboard & menu navigasi), Ringkasan APBDes, Tracking Triwulan (TW I–IV), satu lembar RAB per kegiatan, serta Pendapatan & Pembiayaan.",
            "Pilih skenario SEMULA untuk format perubahan; tanpa pembanding, kolom SEMULA sama dengan MENJADI sehingga file siap dipakai saat perubahan APBDes.",
            "Angka rekap memakai rumus Excel yang merujuk ke lembar RAB. Isi realisasi triwulan dan progres fisik pada sel berwarna kuning.");

        Bagian("Referensi kode",
            "Seluruh daftar kegiatan resmi (Bidang 1–5, ±300 kegiatan) sudah tersimpan di aplikasi dan otomatis tersedia untuk setiap tahun anggaran.",
            "Kode tambahan dari APBDes yang diimpor juga ikut tersimpan. Lihat atau ubah di menu Parameter (Rekening APB Desa, Bidang, Sub Bidang, Referensi Kegiatan).",
            "Kotak Cari di kanan atas tabel: ketik kode (mis. 5.2.1) atau kata dalam nama (mis. jalan desa). Ctrl+F untuk mencari, Esc untuk mengosongkan.",
            "Tombol Cetak… mencetak atau menyimpan PDF daftar kode; Ekspor… menyimpan seluruh daftar kode ke Excel, yang bisa diimpor kembali lewat Impor… di halaman yang sama.");

        Bagian("Cara mengisi tabel",
            "Pilih baris di tabel, isinya tampil lengkap di bawah tabel.",
            "Kotak Cari di kanan atas setiap tabel (Ctrl+F): ketik kode atau kata dari nama/uraian. Di daftar Kegiatan, pencarian menyisir semua bidang; pilih hasilnya lalu lanjut ke Paket › RAB. Esc untuk mengosongkan.",
            "Tambah (Insert) untuk data baru, Ubah (F2) untuk mengubah, Hapus (Delete) untuk menghapus.",
            "Menghapus kegiatan: Belanja › Kegiatan › Hapus Kegiatan… (atau 1. Kegiatan › Hapus). Paket, RAB, RAB Rinci, dan jadwal Anggaran Kas ikut terhapus; konfirmasi menampilkan sumber dana yang kembali tersedia dan sisa barunya. Tombol Hapus Semua Pagu 0… menghapus sekaligus kegiatan yang belum ada RAB. Bisa dibatalkan dengan Ctrl+Z.",
            "Klik dua kali (atau Enter) pada baris untuk masuk ke tingkat berikutnya: Bidang › Sub Bidang › Kegiatan › Paket, dan di Belanja: Bidang › Kegiatan › Paket › RAB › RAB Rinci (Pendapatan/Pembiayaan: RAP › RAP Rinci). Di tabel paling bawah (mis. RAB Rinci), klik dua kali = Ubah.",
            "Saat mengisi, tekan Simpan (Ctrl+S) untuk menyimpan atau Batal (Esc) untuk membatalkan.",
            "Tombol … di samping kode membuka daftar pilihan yang bisa dicari (rekening, referensi kegiatan).",
            "Angka desimal memakai koma, contoh 2,5. Arahkan kursor ke teks yang terpotong untuk melihat isi lengkapnya.");

        Bagian("Simulasi dengan skenario",
            "Satu tahun anggaran boleh punya beberapa skenario, misalnya \"Usulan Kades\", \"Hasil Musdes\", \"Alternatif DD turun\".",
            "Simulasi › Salin Skenario Ini sebelum mencoba perubahan besar; skenario asli tetap aman.",
            "Simulasi › Bandingkan Skenario menampilkan Semula – Menjadi – Bertambah/(Berkurang).",
            "↶ Batalkan (Ctrl+Z) dan ↷ Ulangi (Ctrl+Y) untuk mengembalikan perubahan.",
            "☰ Sejarah (Ctrl+H, atau Simulasi › Sejarah Perubahan): daftar 10 langkah terakhir beserta jam dan keterangannya (mis. \"Ubah rincian … volume 12 → 13\", \"Hapus kegiatan 1.4.10\"). Klik satu langkah untuk kembali ke keadaan itu sekaligus; langkah sesudahnya tampil abu-abu dan masih bisa diklik untuk maju lagi sampai Anda membuat perubahan baru.");

        Bagian("Keamanan data",
            "File data .apbdes tersimpan di Dokumen\\Rancang APBDes (bisa dipindah lewat File › Simpan Salinan Sebagai).",
            "Setiap kali file dibuka, cadangan otomatis dibuat (30 terakhir disimpan): File › Buka Folder Cadangan Otomatis.");

        Bagian("Tampilan untuk rapat",
            "Tampilan › Perbesar / Perkecil (Ctrl + roda mouse), Ctrl+0 kembali ke 100%.",
            "Tampilan › Layar Penuh (F11) untuk proyektor; tekan F11 atau Esc untuk keluar.");

        sp.Children.Add(new TextBlock
        {
            Text = $"{TentangWindow.NamaAplikasi} versi {TentangWindow.Versi}  ·  dikembangkan oleh {TentangWindow.Pengembang}  ·  Bantuan › Tentang untuk ringkasan alur kerja, Bantuan › Dasar Hukum untuk peraturan  ·  Log: {Log.FilePath}",
            TextWrapping = TextWrapping.Wrap,
            Style = (Style)Application.Current.FindResource("TeksRedup"),
            Margin = new Thickness(0, 16, 0, 0),
            FontSize = Huruf.Kecil
        });

        Content = new Border
        {
            Background = Brushes.White, BorderBrush = (Brush)Application.Current.FindResource("Garis"), BorderThickness = new Thickness(1),
            Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp }
        };
    }
}
