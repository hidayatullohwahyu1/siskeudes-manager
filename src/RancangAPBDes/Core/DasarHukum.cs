namespace RancangAPBDes.Core;

/// <summary>Satu peraturan yang menjadi dasar aplikasi.</summary>
public sealed class Peraturan
{
    public string Singkat { get; init; } = "";
    public string Nomor { get; init; } = "";
    public string Tentang { get; init; } = "";
    public string Ditetapkan { get; init; } = "";
    public string Diundangkan { get; init; } = "";
    public string Berlaku { get; init; } = "";
    public string Pokok { get; init; } = "";
    public string DiAplikasi { get; init; } = "";

    /// <summary>Teks keterangan saat kursor diarahkan (tooltip).</summary>
    public string Keterangan =>
        $"{Nomor}\ntentang {Tentang}\n\n" +
        (Ditetapkan != "" ? $"Ditetapkan: {Ditetapkan}\n" : "") +
        (Diundangkan != "" ? $"Diundangkan: {Diundangkan}\n" : "") +
        (Berlaku != "" ? $"Berlaku: {Berlaku}\n" : "") +
        (Pokok != "" ? $"\nPokok: {Pokok}" : "") +
        (DiAplikasi != "" ? $"\n\nDi aplikasi: {DiAplikasi}" : "");
}

/// <summary>Daftar dasar hukum. Tanggal diambil dari salinan peraturan yang dipelajari aplikasi.</summary>
public static class DasarHukum
{
    public static readonly Peraturan Permendes11 = new()
    {
        Singkat = "Permendes PDT 11/2026",
        Nomor = "Peraturan Menteri Desa dan Pembangunan Daerah Tertinggal Nomor 11 Tahun 2026",
        Tentang = "Rincian Prioritas Penggunaan Dana Desa",
        Ditetapkan = "Jakarta, 13 November 2026 (Menteri Desa dan PDT)",
        Diundangkan = "tanggal belum tercantum pada salinan yang dipelajari",
        Berlaku = "sejak diundangkan; prioritas yang ditetapkan sebelumnya tetap dilaksanakan s.d. akhir TA 2026 (Pasal 21). Mencabut Permendes PDTT 7/2023",
        Pokok = "Dana Desa diprioritaskan untuk pembangunan & pemberdayaan masyarakat; larangan penggunaan Dana Desa (Lampiran huruf D); rehab ringan kantor/balai Desa maks. Rp25 juta tanpa upah (huruf C); upah Padat Karya Tunai 30%–50% (Pasal 11 ayat 3); wajib publikasi nama kegiatan, lokasi, anggaran, sumber dana (Pasal 13–16)",
        DiAplikasi = "pemeriksaan otomatis di Beranda (tanda [Permendes PDT 11/2026]) dan Laporan › Publikasi Penggunaan Dana Desa"
    };

    public static readonly Peraturan Pmk82 = new()
    {
        Singkat = "PMK 82/2026",
        Nomor = "Peraturan Menteri Keuangan Nomor 82 Tahun 2026",
        Tentang = "Tata Cara Penundaan dan/atau Pemotongan Dana Alokasi Umum dan/atau Dana Bagi Hasil dalam Rangka Pemenuhan Alokasi Dana Desa",
        Ditetapkan = "Jakarta, 26 November 2026",
        Diundangkan = "tanggal belum tercantum pada salinan yang dipelajari",
        Berlaku = "sejak diundangkan; ketentuan penundaan/pemotongan untuk pemenuhan ADD mulai TA 2027 (Pasal 22). Mencabut PMK 130/2023",
        Pokok = "ADD paling sedikit 10% dari DAU dan DBH kabupaten/kota (Pasal 3); ADD hasil pemotongan DAU disalurkan setiap bulan langsung dari RKUN ke RKD dan diprioritaskan untuk Penghasilan Tetap (Pasal 5–6); Desa mencatatnya sebagai pendapatan ADD di APB Desa (Pasal 20)",
        DiAplikasi = "pemeriksaan otomatis di Beranda (tanda [PMK 82/2026]): Siltap diprioritaskan dari ADD"
    };

    public static readonly Peraturan[] Semua =
    {
        Permendes11,
        Pmk82,
        new()
        {
            Singkat = "PP 16/2026", Nomor = "Peraturan Pemerintah Nomor 16 Tahun 2026",
            Tentang = "Peraturan Pelaksanaan Undang-Undang Nomor 6 Tahun 2014 tentang Desa",
            Diundangkan = "Lembaran Negara RI Tahun 2026 Nomor 36, Tambahan LN Nomor 7169",
            Pokok = "dasar PMK 82/2026 (Pasal 115 dan 119) dan Permendes PDT 11/2026",
        },
        new()
        {
            Singkat = "PP 37/2023", Nomor = "Peraturan Pemerintah Nomor 37 Tahun 2023",
            Tentang = "Pengelolaan Transfer ke Daerah",
            Diundangkan = "Lembaran Negara RI Tahun 2023 Nomor 100, Tambahan LN Nomor 6883",
            Pokok = "Pasal 71 ayat (3) menjadi dasar pengaturan rincian prioritas penggunaan Dana Desa",
        },
        new()
        {
            Singkat = "UU 6/2014", Nomor = "Undang-Undang Nomor 6 Tahun 2014",
            Tentang = "Desa, sebagaimana telah diubah terakhir dengan Undang-Undang Nomor 3 Tahun 2024",
            Diundangkan = "LN RI Tahun 2014 Nomor 7; perubahan kedua LN RI Tahun 2024 Nomor 77",
            Pokok = "dasar penyelenggaraan pemerintahan, keuangan, dan pembangunan Desa",
        },
        new()
        {
            Singkat = "Permendagri 20/2018", Nomor = "Peraturan Menteri Dalam Negeri Nomor 20 Tahun 2018",
            Tentang = "Pengelolaan Keuangan Desa",
            Pokok = "struktur APB Desa (pendapatan, belanja per bidang, pembiayaan) dan klasifikasi kode rekening yang juga dipakai Siskeudes",
            DiAplikasi = "susunan Bidang › Sub Bidang › Kegiatan › Paket › RAB dan kode rekening",
        },
    };

    /// <summary>Peraturan yang disebut dalam teks peringatan (mis. "[Permendes PDT 11/2026] …").</summary>
    public static Peraturan? Dari(string teks) =>
        Semua.FirstOrDefault(p => teks.StartsWith("[" + p.Singkat + "]", StringComparison.Ordinal));
}
