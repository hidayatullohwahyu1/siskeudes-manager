using System.Globalization;
using System.IO;
using ClosedXML.Excel;

namespace RancangAPBDes.Core;

/// <summary>
/// Ekspor buku kerja "APP APBDes": lembar BERANDA (dashboard + menu navigasi), Ringkasan APBDes, Tracking Triwulan
/// (TW I–IV), satu lembar RAB per kegiatan dengan kolom SEMULA / MENJADI / REALISASI, serta Pendapatan &amp; Pembiayaan.
/// Semua angka rekap memakai rumus Excel yang merujuk ke lembar RAB sehingga tetap benar bila RAB diubah di Excel.
/// Tanpa skenario pembanding, kolom SEMULA sama dengan MENJADI (titik awal untuk perubahan APBDes nanti).
/// </summary>
public static class EksporAppApbdes
{
    // Palet mengikuti buku kerja APP APBDes.
    static readonly XLColor Biru = XLColor.FromHtml("#1F497D");
    static readonly XLColor BiruMuda = XLColor.FromHtml("#4A90E2");
    static readonly XLColor Oranye = XLColor.FromHtml("#E67E22");
    static readonly XLColor Hijau = XLColor.FromHtml("#27AE60");
    static readonly XLColor HijauTua = XLColor.FromHtml("#1B5E20");
    static readonly XLColor Ungu = XLColor.FromHtml("#8E44AD");
    static readonly XLColor Merah = XLColor.FromHtml("#C0392B");
    static readonly XLColor Teal = XLColor.FromHtml("#008080");
    static readonly XLColor Latar = XLColor.FromHtml("#F4F6F8");
    static readonly XLColor LatarPita = XLColor.FromHtml("#E8EEF5");
    static readonly XLColor BarisBelanja = XLColor.FromHtml("#E9EEF4");
    static readonly XLColor BarisInduk = XLColor.FromHtml("#F2F5F8");
    static readonly XLColor BarisTotal = XLColor.FromHtml("#DCE6F1");
    static readonly XLColor Isian = XLColor.FromHtml("#FFF8DC");
    const string FmtRp = "#,##0.00;(#,##0.00);\"-\"";
    const string FmtKartu = "\"Rp\" #,##0;-\"Rp\" #,##0";
    const string LembarRingkasan = "Ringkasan APBDes";
    const string LembarTracking = "Tracking Triwulan";
    const string LembarBeranda = "BERANDA";
    const string LembarPendapatan = "Pendapatan & Pembiayaan";

    /// <summary>Nama pendek lembar seperti pada buku kerja APP APBDes (kode kegiatan → singkatan).</summary>
    static readonly Dictionary<string, string> Singkatan = new()
    {
        ["1.1.01"] = "Siltap Kades", ["1.1.02"] = "Siltap Prgkt Desa", ["1.1.03"] = "Jamsos Kades & Prgkt",
        ["1.1.04"] = "Operasional Pemdes", ["1.1.05"] = "Tunjangan BPD", ["1.1.06"] = "Operasional BPD",
        ["1.1.07"] = "Insentif RT RW", ["1.1.08"] = "Operasional DD", ["1.1.92"] = "Penerimaan Lain",
        ["1.1.93"] = "Intensifikasi Pajak", ["1.2.01"] = "Aset Perkantoran", ["1.2.02"] = "Pemeliharaan Kantor",
        ["1.2.03"] = "Rehab Gedung", ["1.3.02"] = "Profil Desa", ["1.4.01"] = "Musdes & Musrenbang",
        ["1.4.03"] = "Dok Perencanaan", ["1.4.07"] = "Laporan Kades LPPD", ["1.4.97"] = "Sosialisasi Perdes",
        ["1.5.06"] = "PBB Kas Desa", ["1.5.94"] = "Lelang TKD", ["2.2.02"] = "Posyandu & PMT",
        ["2.3.10"] = "Jalan Desa & Aspal", ["2.3.11"] = "Jalan Permukiman", ["2.3.12"] = "Jalan Usaha Tani",
        ["2.3.14"] = "Bronjong Jalan", ["2.3.93"] = "Rabat Akses BUMDes", ["2.4.14"] = "Jamban Sehat",
        ["2.4.15"] = "Mobil Sampah", ["2.5.90"] = "Penghijauan", ["2.6.02"] = "Info Publik Desa",
        ["2.6.92"] = "Internet Desa", ["3.1.90"] = "Linmas", ["3.2.03"] = "HUT RI & Kesenian",
        ["3.3.05"] = "Drainase Lapangan", ["3.3.06"] = "Karang Taruna & Olahraga", ["3.4.02"] = "Operasional LP3M",
        ["3.4.03"] = "Pembinaan PKK", ["3.4.95"] = "BPJS Ketenagakerjaan LKD", ["4.2.90"] = "Darmatirta",
        ["4.3.91"] = "Pelatihan Kader", ["4.4.93"] = "Gizi Balita Stunting", ["4.4.96"] = "Insentif PAUD & Kader",
        ["4.5.02"] = "KDMP & Koperasi", ["5.1.00"] = "Bencana Desa", ["5.2.00"] = "Keadaan Darurat",
        ["5.3.00"] = "BLT Dana Desa", ["5.1.01"] = "Bencana Desa", ["5.2.01"] = "Keadaan Darurat",
        ["5.3.01"] = "BLT Dana Desa",
    };

    static readonly (string Ikon, string Nama, XLColor Warna)[] GayaBidang =
    {
        ("🏛️", "PEMERINTAHAN DESA", BiruMuda),
        ("🏗️", "PEMBANGUNAN DESA", Hijau),
        ("🤝", "PEMBINAAN KEMASYARAKATAN", Oranye),
        ("💡", "PEMBERDAYAAN MASYARAKAT", Ungu),
        ("🚨", "PENANGGULANGAN BENCANA", Merah),
    };

    sealed class BarisKegiatan
    {
        public string Kode = "";
        public Kegiatan? Semula, Menjadi;
        public Kegiatan Info => (Menjadi ?? Semula)!;
        public string Lembar = "";
        public int BarisTotal;
    }

    public static void Simpan(string path, DataDesa desa, SkenarioInfo info, DataSkenario d,
        SkenarioInfo? infoSemula = null, DataSkenario? semula = null, DateTime? tanggal = null)
    {
        bool ubah = semula != null;
        var dSemula = semula ?? d;
        var tgl = (tanggal ?? DateTime.Today).ToString("dd MMMM yyyy", new CultureInfo("id-ID"));
        var namaDesa = (string.IsNullOrWhiteSpace(desa.NamaDesa) ? "DESA" : desa.NamaDesa.Trim()).ToUpperInvariant();
        var kop = $"PEMERINTAH DESA {namaDesa}" + (string.IsNullOrWhiteSpace(desa.Kecamatan) ? "" : $" - KECAMATAN {desa.Kecamatan.Trim().ToUpperInvariant()}");
        var awalan = ubah ? "PERUBAHAN " : "";

        using var wb = new XLWorkbook();
        wb.Style.Font.FontName = "Calibri";
        wb.Style.Font.FontSize = 10;

        var kegiatan = d.Kegiatan.Select(k => k.Kode)
            .Union(ubah ? semula!.Kegiatan.Select(k => k.Kode) : Enumerable.Empty<string>())
            .Distinct().OrderBy(k => k, KodeComparer.Instance)
            .Select(kode => new BarisKegiatan
            {
                Kode = kode,
                Menjadi = d.Kegiatan.FirstOrDefault(k => k.Kode == kode),
                Semula = dSemula.Kegiatan.FirstOrDefault(k => k.Kode == kode),
            }).ToList();

        // Urutan lembar mengikuti APP APBDes: BERANDA, Ringkasan, Tracking, lalu RAB per kegiatan.
        var beranda = wb.AddWorksheet(LembarBeranda);
        var ringkas = wb.AddWorksheet(LembarRingkasan);
        var tracking = wb.AddWorksheet(LembarTracking);
        var dipakai = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { LembarBeranda, LembarRingkasan, LembarTracking, LembarPendapatan };
        foreach (var k in kegiatan)
        {
            var nama = Singkatan.TryGetValue(k.Kode, out var s) ? s : k.Info.Nama;
            k.Lembar = NamaLembar($"{k.Kode} {nama}", dipakai);
            k.BarisTotal = LembarRab(wb.AddWorksheet(k.Lembar), k, info.Tahun, namaDesa, awalan, desa, tgl);
        }
        int barisPendapatan = LembarPendapatanPembiayaan(wb.AddWorksheet(LembarPendapatan), dSemula, d, info.Tahun, kop, awalan, desa, tgl, 10 + kegiatan.Count);

        int totRingkas = Ringkasan(ringkas, kegiatan, info, infoSemula, kop, awalan, desa, tgl);
        int totTracking = Tracking(tracking, kegiatan, info.Tahun, kop);
        Beranda(beranda, kegiatan, info.Tahun, ubah ? $"{infoSemula?.Nama ?? "Semula"} → {info.Nama}" : info.Nama, desa, ubah, totRingkas, totTracking, barisPendapatan);
        beranda.SetTabActive();
        wb.Properties.Title = $"{awalan}APP APBDes {info.Tahun} - {info.Nama}";
        wb.Properties.Subject = $"Skenario {info.Nama}" + (ubah ? $" (Semula = {infoSemula?.Nama})" : "");
        wb.Properties.Author = "Siskeudes Manager Merden";
        RapikanTautan(wb);

        var tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) wb.SaveAs(fs);
        File.Move(tmp, path, overwrite: true);
    }

    // ------------------------------------------------------------------ RAB per kegiatan

    // Kolom lembar RAB & Pendapatan: volume dan satuan terpisah; JUMLAH = VOLUME × HARGA SATUAN (rumus Excel).
    const int KVolS = 4, KSatS = 5, KHargaS = 6, KJmlS = 7, KVolM = 8, KSatM = 9, KHargaM = 10, KJmlM = 11, KSelisih = 12, KReal = 13, KSisa = 14, KPersen = 15;
    const string HJmlS = "G", HJmlM = "K", HReal = "M";

    static int LembarRab(IXLWorksheet ws, BarisKegiatan k, int tahun, string namaDesa, string awalan, DataDesa desa, string tgl)
    {
        ws.TabColor = BiruMuda;
        var info = k.Info;
        var bid = info.KodeSubBidang.Split('.')[0];
        Judul(ws, 1, KPersen, $"PEMERINTAH DESA {namaDesa}", 14, Biru);
        Judul(ws, 2, KPersen, $"{awalan}RENCANA ANGGARAN BIAYA (RAB) TAHUN ANGGARAN {tahun}", 11, XLColor.FromHtml("#333333"));
        Tautan(ws.Range(3, 1, 3, 2), "📊 Ringkasan", LembarRingkasan, BiruMuda);
        Tautan(ws.Range(3, 4, 3, 6), "🏠 Beranda", LembarBeranda, Biru);
        Tautan(ws.Range(3, 8, 3, 10), "📅 Tracking Triwulan", LembarTracking, Teal);
        void Info(int r, string label, string isi)
        {
            ws.Cell(r, 1).Value = label; ws.Cell(r, 2).Value = ":"; ws.Cell(r, 3).Value = isi;
            ws.Range(r, 1, r, 2).Style.Font.Bold = true;
            ws.Range(r, 1, r, 2).Style.Font.FontColor = XLColor.FromHtml("#2F3542");
            ws.Range(r, 3, r, KSelisih).Merge().Style.Font.FontColor = XLColor.FromHtml("#111111");
        }
        Info(4, "Bidang", $"{bid}. BIDANG {Lookup.NamaBidang(bid).Replace("Bidang ", "", StringComparison.OrdinalIgnoreCase).ToUpperInvariant()}");
        Info(5, "Sub Bidang", $"{info.KodeSubBidang}. {Lookup.NamaSubBidang(info.KodeSubBidang)}");
        Info(6, "Kegiatan", $"{k.Kode}. {info.Nama}");
        Info(7, "Waktu Pelaksanaan", info.Waktu);
        Info(8, "Output / Keluaran", info.Keluaran);
        Info(9, "Sumber Dana", (k.Menjadi ?? k.Semula)!.KomposisiSumberDana);

        string[] kepala =
        {
            "KODE REKENING", "URAIAN KEGIATAN / AKUN / RINCIAN", "SUMBER DANA",
            "VOLUME SEMULA", "SATUAN SEMULA", "HARGA SATUAN SEMULA (Rp)", "JUMLAH SEMULA (Rp)",
            "VOLUME MENJADI", "SATUAN MENJADI", "HARGA SATUAN MENJADI (Rp)", "JUMLAH MENJADI (Rp)",
            "BERTAMBAH / (BERKURANG) (Rp)", "REALISASI BELANJA (Rp)", "SISA PAGU (Rp)", "% PENYERAPAN"
        };
        KepalaTabel(ws, 10, kepala, KReal);
        ws.Row(10).Height = 42;

        int b = 11;
        var rinciDi = new Dictionary<int, List<int>>(); // baris induk → baris rincian di bawahnya
        var induk = new List<int>();
        void Baris(string kode, string uraian, XLColor latar, XLColor warna)
        {
            ws.Cell(b, 1).Value = kode; ws.Cell(b, 2).Value = uraian;
            var r = ws.Range(b, 1, b, KSelisih);
            r.Style.Font.Bold = true; r.Style.Fill.BackgroundColor = latar; r.Style.Font.FontColor = warna;
            induk.Add(b); rinciDi[b] = new();
            b++;
        }
        void CatatRinci(int baris) { foreach (var i in induk) rinciDi[i].Add(baris); }

        var ka = k.Semula; var kb = k.Menjadi;
        int belanja = b;
        Baris("5.", "BELANJA", BarisBelanja, XLColor.FromHtml("#002060"));
        int nPaket = Math.Max(ka?.Paket.Count ?? 0, kb?.Paket.Count ?? 0);
        for (int i = 0; i < nPaket; i++)
        {
            var pa = ka != null && i < ka.Paket.Count ? ka.Paket[i] : null;
            var pb = kb != null && i < kb.Paket.Count ? kb.Paket[i] : null;
            int awalPaket = induk.Count;
            Baris("", $"{i + 1:00}. {(pb ?? pa)!.Nama}", BarisInduk, XLColor.FromHtml("#333333"));
            var ra = pa?.Rincian.ToList() ?? new();
            var rb = pb?.Rincian.ToList() ?? new();
            var semuaRek = ra.Concat(rb).Select(x => x.KodeRekening).Distinct().ToList();
            foreach (var obj in semuaRek.Select(x => string.Join('.', x.Split('.').Take(3))).Distinct().OrderBy(x => x, KodeComparer.Instance))
            {
                int awalObj = induk.Count;
                Baris(obj + ".", Lookup.NamaRekening(obj), BarisInduk, XLColor.FromHtml("#333333"));
                foreach (var rek in semuaRek.Where(x => Batas.Cocok(x, obj) && x != obj).OrderBy(x => x, KodeComparer.Instance))
                {
                    var la = ra.Where(x => x.KodeRekening == rek).ToList();
                    var lb = rb.Where(x => x.KodeRekening == rek).ToList();
                    int awalRek = induk.Count;
                    Baris(rek + ".", Lookup.NamaRekening(rek), BarisInduk, XLColor.FromHtml("#333333"));
                    int n = 1;
                    foreach (var (x, y) in EksporSiskeudes.Pasangkan(la, lb))
                    {
                        var z = (y ?? x)!;
                        ws.Cell(b, 2).Value = $"{n++:00}. {z.Uraian}";
                        ws.Cell(b, 3).Value = string.IsNullOrWhiteSpace(z.SumberDana) ? (pb ?? pa)!.SumberDana : z.SumberDana;
                        Rinci(ws, b, KVolS, x, z.Satuan);
                        Rinci(ws, b, KVolM, y, z.Satuan);
                        ws.Cell(b, KReal).Style.Fill.BackgroundColor = Isian;
                        CatatRinci(b);
                        b++;
                    }
                    induk.RemoveRange(awalRek, induk.Count - awalRek);
                }
                induk.RemoveRange(awalObj, induk.Count - awalObj);
            }
            induk.RemoveRange(awalPaket, induk.Count - awalPaket);
        }
        int total = b;
        ws.Cell(b, 1).Value = "JUMLAH TOTAL (Rp)";
        ws.Range(b, 1, b, KHargaS).Merge();
        ws.Cell(b, KJmlS).FormulaA1 = $"{HJmlS}{belanja}";
        ws.Cell(b, KJmlM).FormulaA1 = $"{HJmlM}{belanja}";
        ws.Cell(b, KReal).FormulaA1 = $"{HReal}{belanja}";
        var tot = ws.Range(b, 1, b, KPersen);
        tot.Style.Font.Bold = true; tot.Style.Fill.BackgroundColor = BarisTotal;
        tot.Style.Border.TopBorder = XLBorderStyleValues.Double; tot.Style.Border.BottomBorder = XLBorderStyleValues.Double;
        ws.Cell(b, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        // Baris induk: jumlah semula, menjadi, dan realisasi = SUM rincian di bawahnya.
        foreach (var (r, anak) in rinciDi)
        {
            ws.Cell(r, KJmlS).FormulaA1 = Jumlahkan(anak, HJmlS);
            ws.Cell(r, KJmlM).FormulaA1 = Jumlahkan(anak, HJmlM);
            ws.Cell(r, KReal).FormulaA1 = Jumlahkan(anak, HReal);
        }
        // Selisih, sisa pagu, % penyerapan.
        for (int r = 11; r <= total; r++)
        {
            ws.Cell(r, KSelisih).FormulaA1 = $"K{r}-G{r}";
            ws.Cell(r, KSisa).FormulaA1 = $"K{r}-M{r}";
            ws.Cell(r, KPersen).FormulaA1 = $"IF(K{r}>0,M{r}/K{r},0)";
        }
        var isi = ws.Range(11, 1, total, KPersen);
        isi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; isi.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        isi.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Range(11, 1, total, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(11, 3, total, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        foreach (var c in new[] { KSatS, KSatM }) { ws.Range(11, c, total, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left; ws.Range(11, c, total, c).Style.Alignment.Indent = 1; }
        foreach (var c in new[] { KHargaS, KJmlS, KHargaM, KJmlM, KSelisih, KReal, KSisa }) ws.Range(11, c, total, c).Style.NumberFormat.Format = FmtRp;
        ws.Range(11, KPersen, total, KPersen).Style.NumberFormat.Format = "0.00%";
        foreach (var c in new[] { KVolS, KHargaS, KJmlS, KVolM, KHargaM, KJmlM, KSelisih, KReal, KSisa, KPersen })
            ws.Range(11, c, total, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Column(2).Style.Alignment.WrapText = true;
        Lebar(ws, 18, 40, 11, 10, 10, 15, 17, 10, 10, 15, 17, 19, 17, 17, 12);
        TinggiOtomatis(ws, 11, total, (2, 40));

        TandaTangan(ws, total + 3, new[] { 2, 6, 10 }, desa, tgl,
            ("Pelaksana Kegiatan Anggaran (PKA),", string.IsNullOrWhiteSpace(info.Pelaksana) ? "(............................)" : info.Pelaksana.ToUpperInvariant()));
        ws.SheetView.FreezeRows(10);
        AturCetak(ws, 10, KPersen);
        return total;
    }

    /// <summary>Rumus SUM untuk sekumpulan baris (baris berurutan digabung menjadi rentang).</summary>
    static string Jumlahkan(List<int> baris, string kolom) => baris.Count == 0 ? "0" : "SUM(" + string.Join(",", Rentang(baris, kolom)) + ")";

    static IEnumerable<string> Rentang(List<int> baris, string kolom)
    {
        int i = 0;
        while (i < baris.Count)
        {
            int awal = baris[i], akhir = awal;
            while (i + 1 < baris.Count && baris[i + 1] == akhir + 1) { akhir++; i++; }
            yield return awal == akhir ? $"{kolom}{awal}" : $"{kolom}{awal}:{kolom}{akhir}";
            i++;
        }
    }

    /// <summary>Volume (angka) | Satuan | Harga Satuan | Jumlah = Volume × Harga (rumus).</summary>
    static void Rinci(IXLWorksheet ws, int baris, int kolomVolume, RincianAnggaran? r, string satuan)
    {
        var vol = ws.Cell(baris, kolomVolume);
        var harga = ws.Cell(baris, kolomVolume + 2);
        if (r != null)
        {
            vol.Value = r.Volume;
            vol.Style.NumberFormat.Format = r.Volume == Math.Truncate(r.Volume) ? "#,##0" : "#,##0.##";
            ws.Cell(baris, kolomVolume + 1).Value = string.IsNullOrWhiteSpace(r.Satuan) ? satuan : r.Satuan;
            harga.Value = r.HargaSatuan;
        }
        ws.Cell(baris, kolomVolume + 3).FormulaA1 = $"{vol.Address.ToStringRelative()}*{harga.Address.ToStringRelative()}";
    }

    // ------------------------------------------------------------------ Ringkasan APBDes

    static int Ringkasan(IXLWorksheet ws, List<BarisKegiatan> keg, SkenarioInfo info, SkenarioInfo? infoSemula,
        string kop, string awalan, DataDesa desa, string tgl)
    {
        ws.TabColor = Biru;
        Judul(ws, 1, 9, kop, 14, Biru);
        Judul(ws, 2, 9, $"REKAPITULASI {awalan}RENCANA ANGGARAN BIAYA (RAB) TAHUN ANGGARAN {info.Tahun}", 11, XLColor.FromHtml("#333333"));
        var sub = infoSemula != null
            ? $"Penjabaran Perubahan APBDes: Semula = {infoSemula.Nama}, Menjadi = {info.Nama} ({tgl})"
            : $"Penjabaran APBDes: {info.Nama} ({tgl})";
        ws.Cell(3, 1).Value = sub;
        ws.Range(3, 1, 3, 6).Merge().Style.Font.Italic = true;
        Tautan(ws.Range(3, 7, 3, 8), "🏠 Beranda", LembarBeranda, Biru);
        Tautan(ws.Range(4, 1, 4, 9), "[ KLIK DI SINI UNTUK MEMBUKA LEMBAR KENDALI TRACKING TRIWULAN (TW I - TW IV) >> ]", LembarTracking, Teal);

        string[] kepala = { "NO", "KODE", "BIDANG / SUB BIDANG / NAMA KEGIATAN", "WAKTU", "PKA", "ANGGARAN SEMULA (Rp)", "ANGGARAN MENJADI (Rp)", "BERTAMBAH / (BERKURANG) (Rp)", "NAVIGASI KEGIATAN" };
        if (awalan == "") { kepala[5] = "ANGGARAN (Rp)"; kepala[6] = "ANGGARAN SETELAH PERUBAHAN (Rp)"; }
        KepalaTabel(ws, 9, kepala, 99);

        int r = 10, no = 1;
        foreach (var k in keg)
        {
            var lb = Kutip(k.Lembar);
            ws.Cell(r, 1).Value = no++;
            ws.Cell(r, 2).Value = k.Kode + ".";
            ws.Cell(r, 3).Value = k.Info.Nama;
            ws.Cell(r, 4).Value = k.Info.Waktu;
            ws.Cell(r, 5).Value = k.Info.Pelaksana;
            ws.Cell(r, 6).FormulaA1 = $"{lb}!G{k.BarisTotal}";
            ws.Cell(r, 7).FormulaA1 = $"{lb}!K{k.BarisTotal}";
            ws.Cell(r, 8).FormulaA1 = $"G{r}-F{r}";
            ws.Cell(r, 9).Value = "Buka Detail RAB >>";
            ws.Cell(r, 9).SetHyperlink(new XLHyperlink($"{lb}!A1"));
            ws.Cell(r, 9).Style.Font.FontColor = XLColor.FromHtml("#0B4F9C");
            ws.Cell(r, 9).Style.Font.Underline = XLFontUnderlineValues.Single;
            if (no % 2 == 1) ws.Range(r, 1, r, 9).Style.Fill.BackgroundColor = XLColor.FromHtml("#F7F9FC");
            r++;
        }
        int tot = r;
        ws.Cell(tot, 1).Value = "TOTAL ANGGARAN APBDES";
        ws.Range(tot, 1, tot, 5).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(tot, 6).FormulaA1 = tot > 10 ? $"SUM(F10:F{tot - 1})" : "0";
        ws.Cell(tot, 7).FormulaA1 = tot > 10 ? $"SUM(G10:G{tot - 1})" : "0";
        ws.Cell(tot, 8).FormulaA1 = $"G{tot}-F{tot}";
        var t = ws.Range(tot, 1, tot, 9);
        t.Style.Font.Bold = true; t.Style.Fill.BackgroundColor = BarisTotal;
        t.Style.Border.TopBorder = XLBorderStyleValues.Double; t.Style.Border.BottomBorder = XLBorderStyleValues.Double;

        var isi = ws.Range(10, 1, tot, 9);
        isi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; isi.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        isi.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Range(10, 1, tot, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(10, 4, tot, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(10, 6, tot, 8).Style.NumberFormat.Format = FmtRp;
        ws.Range(10, 9, tot, 9).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Column(3).Style.Alignment.WrapText = true;
        ws.Column(5).Style.Alignment.WrapText = true;

        // Kartu total di atas tabel.
        Kartu(ws, 5, 1, 3, "TOTAL ANGGARAN SEMULA", $"F{tot}", Biru, FmtKartu);
        Kartu(ws, 5, 4, 6, "TOTAL SETELAH PERUBAHAN (MENJADI)", $"G{tot}", BiruMuda, FmtKartu);
        Kartu(ws, 5, 7, 9, "TOTAL SELISIH (BERTAMBAH / BERKURANG)", $"H{tot}", Oranye, FmtKartu);

        Lebar(ws, 6, 17.6, 48.4, 12, 24, 20.3, 20.3, 20, 24);
        TinggiOtomatis(ws, 10, tot - 1, (3, 48.4), (5, 24));
        TandaTangan(ws, tot + 3, new[] { 2, 4, 7 }, desa, tgl, ("Disusun Oleh TPK / Perangkat Desa", "TIM PENYUSUN APBDES"));
        ws.SheetView.FreezeRows(9);
        AturCetak(ws, 9, 9);
        return tot;
    }

    // ------------------------------------------------------------------ Tracking Triwulan

    static int Tracking(IXLWorksheet ws, List<BarisKegiatan> keg, int tahun, string kop)
    {
        ws.TabColor = Teal;
        Judul(ws, 1, 14, kop, 14, Biru);
        Judul(ws, 2, 14, $"LEMBAR KENDALI PROGRES & REALISASI ANGGARAN TRIWULAN (TW I - TW IV) TAHUN ANGGARAN {tahun}", 11, XLColor.FromHtml("#333333"));
        Tautan(ws.Range(3, 1, 3, 3), "📊 Ringkasan APBDes", LembarRingkasan, BiruMuda);
        Tautan(ws.Range(3, 4, 3, 5), "🏠 Beranda", LembarBeranda, Biru);
        ws.Cell(3, 6).Value = "Isi realisasi per triwulan dan % progres fisik pada sel berwarna kuning.";
        ws.Range(3, 6, 3, 14).Merge().Style.Font.Italic = true;

        string[] kepala =
        {
            "NO", "KODE", "NAMA KEGIATAN ANGGARAN", "PKA", "PAGU PERUBAHAN (Rp)", "REALISASI TW I\n(Jan - Mar) (Rp)",
            "REALISASI TW II\n(Apr - Jun) (Rp)", "REALISASI TW III\n(Jul - Sep) (Rp)", "REALISASI TW IV\n(Okt - Des) (Rp)",
            "TOTAL REALISASI\nKUMULATIF (Rp)", "SISA PAGU\nANGGARAN (Rp)", "% CAPAIAN\nKEUANGAN", "% PROGRES\nFISIK", "STATUS / EVALUASI"
        };
        KepalaTabel(ws, 9, kepala, 6);
        ws.Row(9).Height = 42;

        int r = 10, no = 1;
        foreach (var k in keg)
        {
            ws.Cell(r, 1).Value = no++;
            ws.Cell(r, 2).Value = k.Kode + ".";
            ws.Cell(r, 3).Value = k.Info.Nama;
            ws.Cell(r, 4).Value = k.Info.Pelaksana;
            ws.Cell(r, 5).FormulaA1 = $"{Kutip(k.Lembar)}!K{k.BarisTotal}";
            for (int c = 6; c <= 9; c++) ws.Cell(r, c).Value = 0;
            ws.Cell(r, 10).FormulaA1 = $"SUM(F{r}:I{r})";
            ws.Cell(r, 11).FormulaA1 = $"E{r}-J{r}";
            ws.Cell(r, 12).FormulaA1 = $"IF(E{r}>0,J{r}/E{r},0)";
            ws.Cell(r, 13).Value = 0;
            ws.Cell(r, 14).FormulaA1 =
                $"IF(E{r}=0,\"PAGU NIHIL\",IF(K{r}<0,\"OVER BUDGET\",IF(L{r}>=1,\"SELESAI 100%\",IF(L{r}>=0.75,\"ON TRACK (TW IV)\",IF(L{r}>=0.5,\"ON TRACK (TW II-III)\",IF(L{r}>0,\"PROSES PENYERAPAN\",\"BELUM MULAI\"))))))";
            ws.Range(r, 6, r, 9).Style.Fill.BackgroundColor = Isian;
            ws.Cell(r, 13).Style.Fill.BackgroundColor = Isian;
            r++;
        }
        int tot = r;
        ws.Cell(tot, 1).Value = "TOTAL REALISASI APBDES";
        ws.Range(tot, 1, tot, 4).Merge().Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        foreach (var c in new[] { "E", "F", "G", "H", "I", "J", "K" })
            ws.Cell($"{c}{tot}").FormulaA1 = tot > 10 ? $"SUM({c}10:{c}{tot - 1})" : "0";
        ws.Cell(tot, 12).FormulaA1 = $"IF(E{tot}>0,J{tot}/E{tot},0)";
        ws.Cell(tot, 13).FormulaA1 = tot > 10 ? $"AVERAGE(M10:M{tot - 1})" : "0";
        ws.Cell(tot, 14).Value = "KUMULATIF TAHUNAN";
        var t = ws.Range(tot, 1, tot, 14);
        t.Style.Font.Bold = true; t.Style.Fill.BackgroundColor = BarisTotal;
        t.Style.Border.TopBorder = XLBorderStyleValues.Double; t.Style.Border.BottomBorder = XLBorderStyleValues.Double;

        var isi = ws.Range(10, 1, tot, 14);
        isi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; isi.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        isi.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Range(10, 1, tot, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(10, 5, tot, 11).Style.NumberFormat.Format = FmtRp;
        ws.Range(10, 12, tot, 13).Style.NumberFormat.Format = "0.00%";
        ws.Range(10, 14, tot, 14).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Column(3).Style.Alignment.WrapText = true;
        ws.Column(4).Style.Alignment.WrapText = true;
        // Warna status.
        if (tot > 10)
        {
        var st = ws.Range(10, 14, tot - 1, 14);
        st.AddConditionalFormat().WhenIsTrue("ISNUMBER(SEARCH(\"OVER\",N10))").Font.SetFontColor(Merah).Font.SetBold();
        st.AddConditionalFormat().WhenIsTrue("ISNUMBER(SEARCH(\"SELESAI\",N10))").Font.SetFontColor(HijauTua).Font.SetBold();
        st.AddConditionalFormat().WhenIsTrue("ISNUMBER(SEARCH(\"BELUM\",N10))").Font.SetFontColor(XLColor.FromHtml("#6B6B6B"));
            ws.Range(10, 12, tot - 1, 12).AddConditionalFormat().DataBar(Hijau).LowestValue().HighestValue();
        }

        Kartu(ws, 5, 1, 3, "TOTAL PAGU PERUBAHAN", $"E{tot}", Biru, FmtKartu);
        Kartu(ws, 5, 4, 7, "TOTAL REALISASI KUMULATIF (TW I s.d. TW IV)", $"J{tot}", Hijau, FmtKartu);
        Kartu(ws, 5, 8, 10, "SISA ANGGARAN KAS DESA", $"K{tot}", Ungu, FmtKartu);
        Kartu(ws, 5, 11, 14, "% PENYERAPAN TOTAL DESA", $"L{tot}", Merah, "0.0%");

        Lebar(ws, 5, 13.6, 44, 24, 20, 18, 18, 18, 18, 20, 18, 16, 14, 24);
        TinggiOtomatis(ws, 10, tot - 1, (3, 44), (4, 24));
        ws.SheetView.FreezeRows(9);
        AturCetak(ws, 9, 14);
        return tot;
    }

    // ------------------------------------------------------------------ BERANDA

    static void Beranda(IXLWorksheet ws, List<BarisKegiatan> keg, int tahun, string namaSkenario, DataDesa desa, bool ubah, int totRingkas, int totTracking, int barisPendapatan)
    {
        ws.TabColor = XLColor.FromHtml("#D4AC0D");
        ws.ShowGridLines = false;
        int barisAkhir = Math.Max(60, 12 + keg.Count + 8);
        ws.Range(1, 1, barisAkhir, 14).Style.Fill.BackgroundColor = Latar;

        var lokasi = string.Join(", ", new[]
        {
            string.IsNullOrWhiteSpace(desa.NamaDesa) ? "" : "Pemerintah Desa " + desa.NamaDesa.Trim(),
            string.IsNullOrWhiteSpace(desa.Kecamatan) ? "" : "Kecamatan " + desa.Kecamatan.Trim(),
            string.IsNullOrWhiteSpace(desa.Kabupaten) ? "" : "Kabupaten " + desa.Kabupaten.Trim(),
        }.Where(s => s != ""));
        var judul = ws.Range(1, 1, 3, 14).Merge();
        ws.Cell(1, 1).Value = $"  🏠 BERANDA — DASHBOARD  {(ubah ? "PERUBAHAN " : "")}APBDes {tahun}\n  {lokasi}";
        judul.Style.Fill.BackgroundColor = Biru;
        judul.Style.Font.FontColor = XLColor.White; judul.Style.Font.Bold = true; judul.Style.Font.FontSize = 16;
        judul.Style.Alignment.WrapText = true; judul.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        for (int i = 1; i <= 3; i++) ws.Row(i).Height = 21.75;

        ws.Cell(4, 2).Value = $"Skenario: {namaSkenario}";
        var sk = ws.Range(4, 2, 4, 3).Merge();
        sk.Style.Font.Italic = true; sk.Style.Font.FontColor = XLColor.FromHtml("#2F3542"); sk.Style.Alignment.WrapText = true;
        sk.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(4).Height = Math.Max(ws.Row(4).Height, namaSkenario.Length > 34 ? 30 : 18);
        Pita(ws.Range(4, 5, 4, 10), "📊  RINGKASAN APBDes");
        Pita(ws.Range(4, 11, 4, 14), "📅  TRACKING TRIWULAN (TW I - TW IV)");

        // Menu navigasi.
        var menu = ws.Range(6, 2, 6, 3).Merge();
        ws.Cell(6, 2).Value = "📁 MENU NAVIGASI";
        menu.Style.Fill.BackgroundColor = Biru; menu.Style.Font.FontColor = XLColor.White; menu.Style.Font.Bold = true; menu.Style.Font.FontSize = 11;
        Navigasi(ws, 7, "📊  Ringkasan APBDes", LembarRingkasan, LatarPita, true);
        Navigasi(ws, 8, "📅  Tracking Triwulan (TW I-IV)", LembarTracking, LatarPita, true);
        Navigasi(ws, 9, "💰  Pendapatan & Pembiayaan", LembarPendapatan, LatarPita, true);
        int r = 10;
        foreach (var g in keg.GroupBy(k => k.Kode.Split('.')[0]).OrderBy(g => g.Key, KodeComparer.Instance))
        {
            int.TryParse(g.Key, out var nb);
            var (ikon, nama, warna) = nb >= 1 && nb <= GayaBidang.Length ? GayaBidang[nb - 1] : ("📁", Lookup.NamaBidang(g.Key).ToUpperInvariant(), Biru);
            var h = ws.Range(r, 2, r, 3).Merge();
            ws.Cell(r, 2).Value = $"{ikon}  BIDANG {g.Key} — {nama}";
            h.Style.Fill.BackgroundColor = warna; h.Style.Font.FontColor = XLColor.White; h.Style.Font.Bold = true;
            h.Style.Alignment.WrapText = true;
            ws.Row(r).Height = 24;
            r++;
            foreach (var k in g)
            {
                var nm = k.Lembar.Length > k.Kode.Length ? k.Lembar[(k.Kode.Length + 1)..] : k.Info.Nama;
                Navigasi(ws, r++, $"    ▸ {k.Kode} {nm}", k.Lembar, XLColor.White, false);
            }
        }

        // Kartu ringkasan & tracking.
        var rk = Kutip(LembarRingkasan); var tr = Kutip(LembarTracking);
        Kartu(ws, 6, 5, 6, ubah ? "TOTAL ANGGARAN SEMULA" : "TOTAL ANGGARAN", $"{rk}!F{totRingkas}", Biru, FmtKartu);
        Kartu(ws, 6, 7, 8, "TOTAL SETELAH PERUBAHAN", $"{rk}!G{totRingkas}", BiruMuda, FmtKartu);
        Kartu(ws, 6, 9, 10, "TOTAL SELISIH (+/-)", $"{rk}!H{totRingkas}", Oranye, FmtKartu);
        Kartu(ws, 6, 11, 12, "REALISASI KUMULATIF", $"{tr}!J{totTracking}", Hijau, FmtKartu);
        Kartu(ws, 6, 13, 14, "SISA ANGGARAN KAS DESA", $"{tr}!K{totTracking}", Ungu, FmtKartu);
        Kartu(ws, 10, 11, 12, "% PENYERAPAN TOTAL DESA", $"{tr}!L{totTracking}", Merah, "0.0%");
        Kartu(ws, 10, 13, 14, "JUMLAH KEGIATAN", keg.Count == 0 ? "0" : $"COUNTA({rk}!B10:B{totRingkas - 1})", Teal, "0");
        Kartu(ws, 10, 5, 6, "TOTAL PENDAPATAN", $"{Kutip(LembarPendapatan)}!K{barisPendapatan}", Hijau, FmtKartu);
        Kartu(ws, 10, 7, 8, "TOTAL BELANJA", $"{rk}!G{totRingkas}", BiruMuda, FmtKartu);
        Kartu(ws, 10, 9, 10, "SURPLUS / (DEFISIT)", $"E11-G11", Oranye, FmtKartu);

        // Daftar kegiatan teratas (pengganti grafik batang): perubahan terbesar atau anggaran terbesar.
        int a = 14;
        ws.Cell(a, 5).Value = ubah ? "📈 15 KEGIATAN DENGAN PERUBAHAN TERBESAR" : "📈 15 KEGIATAN DENGAN ANGGARAN TERBESAR";
        ws.Range(a, 5, a, 14).Merge().Style.Font.Bold = true;
        ws.Cell(a, 5).Style.Font.FontColor = Biru; ws.Cell(a, 5).Style.Font.FontSize = 11;
        ws.Row(a).Height = 19.5;
        var kolomNilai = ubah ? "H" : "G";
        var urut = keg.Select((k, i) => (k, i))
            .OrderByDescending(x => ubah ? Math.Abs((x.k.Menjadi?.Total ?? 0) - (x.k.Semula?.Total ?? 0)) : x.k.Menjadi?.Total ?? 0)
            .Take(15).ToList();
        KepalaKecil(ws.Range(a + 1, 5, a + 1, 10), "KEGIATAN", Biru);
        KepalaKecil(ws.Range(a + 1, 11, a + 1, 12), ubah ? "BERTAMBAH / (BERKURANG)" : "ANGGARAN (Rp)", Biru);
        KepalaKecil(ws.Range(a + 1, 13, a + 1, 14), "PROPORSI", Biru);
        int b = a + 2;
        foreach (var (k, i) in urut)
        {
            int baris = 10 + i;
            ws.Range(b, 5, b, 10).Merge();
            var namaKeg = k.Info.Nama.Length > 60 ? k.Info.Nama[..60].TrimEnd() + "…" : k.Info.Nama;
            ws.Cell(b, 5).Value = $"{k.Kode}. {namaKeg}";
            ws.Cell(b, 5).SetHyperlink(new XLHyperlink($"{Kutip(k.Lembar)}!A1"));
            ws.Range(b, 11, b, 12).Merge();
            ws.Cell(b, 11).FormulaA1 = $"{rk}!{kolomNilai}{baris}";
            ws.Cell(b, 11).Style.NumberFormat.Format = FmtRp;
            ws.Range(b, 13, b, 14).Merge();
            ws.Cell(b, 13).FormulaA1 = ubah ? $"IF({rk}!F{baris}=0,0,{rk}!H{baris}/{rk}!F{baris})" : $"IF({rk}!G{totRingkas}=0,0,{rk}!G{baris}/{rk}!G{totRingkas})";
            ws.Cell(b, 13).Style.NumberFormat.Format = "0.0%";
            ws.Range(b, 5, b, 14).Style.Fill.BackgroundColor = XLColor.White;
            ws.Range(b, 5, b, 14).Style.Border.BottomBorder = XLBorderStyleValues.Hair;
            ws.Range(b, 5, b, 14).Style.Border.BottomBorderColor = XLColor.FromHtml("#C8D2DC");
            b++;
        }
        if (urut.Count > 0)
            ws.Range(a + 2, 11, b - 1, 11).AddConditionalFormat().DataBar(BiruMuda).LowestValue().HighestValue();

        // Realisasi per triwulan.
        int tw = Math.Max(b + 2, 33);
        ws.Cell(tw, 5).Value = "📊 Realisasi Kumulatif per Triwulan (TW I - TW IV)";
        ws.Range(tw, 5, tw, 14).Merge().Style.Font.Bold = true;
        ws.Cell(tw, 5).Style.Font.FontColor = Biru; ws.Cell(tw, 5).Style.Font.FontSize = 11;
        string[] label = { "TW I (Jan-Mar)", "TW II (Apr-Jun)", "TW III (Jul-Sep)", "TW IV (Okt-Des)" };
        string[] kol = { "F", "G", "H", "I" };
        for (int i = 0; i < 4; i++)
        {
            int c = 5 + i * 2;
            KepalaKecil(ws.Range(tw + 1, c, tw + 1, c + 1), label[i], Hijau);
            var v = ws.Range(tw + 2, c, tw + 2, c + 1).Merge();
            ws.Cell(tw + 2, c).FormulaA1 = totTracking > 10 ? $"SUM({tr}!{kol[i]}10:{kol[i]}{totTracking - 1})" : "0";
            v.Style.Fill.BackgroundColor = Hijau; v.Style.Font.FontColor = XLColor.White; v.Style.Font.Bold = true; v.Style.Font.FontSize = 12;
            v.Style.NumberFormat.Format = FmtKartu; v.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
        ws.Row(tw + 2).Height = 24;
        KepalaKecil(ws.Range(tw + 1, 13, tw + 1, 14), "TOTAL", HijauTua);
        var tv = ws.Range(tw + 2, 13, tw + 2, 14).Merge();
        ws.Cell(tw + 2, 13).FormulaA1 = $"SUM(E{tw + 2}:L{tw + 2})";
        tv.Style.Fill.BackgroundColor = HijauTua; tv.Style.Font.FontColor = XLColor.White; tv.Style.Font.Bold = true; tv.Style.Font.FontSize = 12;
        tv.Style.NumberFormat.Format = FmtKartu; tv.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        ws.Cell(tw + 4, 5).Value = "Dibuat dengan Siskeudes Manager Merden. Angka pada lembar ini memakai rumus yang merujuk ke lembar Ringkasan, Tracking, dan RAB.";
        ws.Range(tw + 4, 5, tw + 4, 14).Merge().Style.Font.Italic = true;
        ws.Cell(tw + 4, 5).Style.Font.FontColor = XLColor.FromHtml("#5A6470");

        ws.Column(1).Width = 2; ws.Column(2).Width = 3; ws.Column(3).Width = 36; ws.Column(4).Width = 2;
        for (int c = 5; c <= 14; c++) ws.Column(c).Width = c % 2 == 1 ? 16 : 11;
        ws.SheetView.FreezeRows(3);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
    }

    static void Navigasi(IXLWorksheet ws, int r, string teks, string lembar, XLColor latar, bool tebal)
    {
        var g = ws.Range(r, 2, r, 3).Merge();
        ws.Cell(r, 2).Value = teks;
        ws.Cell(r, 2).SetHyperlink(new XLHyperlink($"{Kutip(lembar)}!A1"));
        g.Style.Fill.BackgroundColor = latar;
        g.Style.Font.FontColor = tebal ? Biru : XLColor.FromHtml("#333333");
        g.Style.Font.Bold = tebal; g.Style.Font.Underline = XLFontUnderlineValues.None;
        g.Style.Font.FontSize = tebal ? 10 : 9;
        g.Style.Border.BottomBorder = XLBorderStyleValues.Hair; g.Style.Border.BottomBorderColor = XLColor.FromHtml("#D5DCE4");
        ws.Row(r).Height = 16.5;
    }

    static void Pita(IXLRange r, string teks)
    {
        r.Merge();
        r.FirstCell().Value = teks;
        r.Style.Fill.BackgroundColor = LatarPita; r.Style.Font.Bold = true; r.Style.Font.FontColor = Biru;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    static void KepalaKecil(IXLRange r, string teks, XLColor warna)
    {
        r.Merge();
        r.FirstCell().Value = teks;
        r.Style.Fill.BackgroundColor = warna; r.Style.Font.FontColor = XLColor.White; r.Style.Font.Bold = true; r.Style.Font.FontSize = 9;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center; r.Style.Alignment.WrapText = true;
    }

    /// <summary>Kartu angka: label (baris r) di atas nilai rumus (baris r+1), menempati kolom c1..c2.</summary>
    static void Kartu(IXLWorksheet ws, int r, int c1, int c2, string label, string rumus, XLColor warna, string format)
    {
        KepalaKecil(ws.Range(r, c1, r, c2), label, warna);
        var v = ws.Range(r + 1, c1, r + 1, c2).Merge();
        ws.Cell(r + 1, c1).FormulaA1 = rumus;
        v.Style.Fill.BackgroundColor = warna; v.Style.Font.FontColor = XLColor.White; v.Style.Font.Bold = true; v.Style.Font.FontSize = 14;
        v.Style.NumberFormat.Format = format; v.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        v.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(r).Height = Math.Max(ws.Row(r).Height, 24);
        ws.Row(r + 1).Height = Math.Max(ws.Row(r + 1).Height, 24);
    }

    // ------------------------------------------------------------------ Pendapatan & Pembiayaan

    static int LembarPendapatanPembiayaan(IXLWorksheet ws, DataSkenario a, DataSkenario m, int tahun, string kop, string awalan, DataDesa desa, string tgl, int totRingkas)
    {
        ws.TabColor = Hijau;
        Judul(ws, 1, KSelisih, kop, 14, Biru);
        Judul(ws, 2, KSelisih, $"{awalan}RENCANA ANGGARAN PENDAPATAN DAN PEMBIAYAAN TAHUN ANGGARAN {tahun}", 11, XLColor.FromHtml("#333333"));
        Tautan(ws.Range(3, 1, 3, 2), "📊 Ringkasan", LembarRingkasan, BiruMuda);
        Tautan(ws.Range(3, 4, 3, 6), "🏠 Beranda", LembarBeranda, Biru);
        string[] kepala =
        {
            "KODE REKENING", "URAIAN", "SUMBER DANA",
            "VOLUME SEMULA", "SATUAN SEMULA", "HARGA SATUAN SEMULA (Rp)", "JUMLAH SEMULA (Rp)",
            "VOLUME MENJADI", "SATUAN MENJADI", "HARGA SATUAN MENJADI (Rp)", "JUMLAH MENJADI (Rp)", "BERTAMBAH / (BERKURANG) (Rp)"
        };
        KepalaTabel(ws, 5, kepala, 99);
        ws.Row(5).Height = 42;
        int b = 6;
        var bagianBaris = new Dictionary<string, int>(); // "4" / "6.1" / "6.2" → baris judul bagian
        var induk = new List<(int Baris, string Kode)>();
        var rinci = new List<(int Baris, string Kode)>();
        var bagian = new (string Kode, string Uraian, IEnumerable<RincianAnggaran> A, IEnumerable<RincianAnggaran> M)[]
        {
            ("4", "PENDAPATAN", a.Pendapatan, m.Pendapatan),
            ("6.1", "PENERIMAAN PEMBIAYAAN", a.PenerimaanPembiayaan, m.PenerimaanPembiayaan),
            ("6.2", "PENGELUARAN PEMBIAYAAN", a.PengeluaranPembiayaan, m.PengeluaranPembiayaan),
        };
        foreach (var (awal, uraian, sa, sm) in bagian)
        {
            var la = sa.ToList(); var lm = sm.ToList();
            bagianBaris[awal] = b;
            induk.Add((b, awal));
            ws.Cell(b, 1).Value = awal + "."; ws.Cell(b, 2).Value = uraian;
            var h = ws.Range(b, 1, b, KSelisih);
            h.Style.Font.Bold = true; h.Style.Fill.BackgroundColor = BarisBelanja; h.Style.Font.FontColor = XLColor.FromHtml("#002060");
            b++;
            int tk = awal.Split('.').Length;
            var tingkat = la.Concat(lm).Select(x => x.KodeRekening).Distinct()
                .SelectMany(k => { var s = k.Split('.'); return Enumerable.Range(tk + 1, Math.Max(0, s.Length - tk)).Select(n => string.Join('.', s.Take(n))); })
                .Distinct().OrderBy(k => k, KodeComparer.Instance);
            foreach (var k in tingkat)
            {
                ws.Cell(b, 1).Value = k + "."; ws.Cell(b, 2).Value = Lookup.NamaRekening(k);
                ws.Range(b, 1, b, KSelisih).Style.Font.Bold = true; ws.Range(b, 1, b, KSelisih).Style.Fill.BackgroundColor = BarisInduk;
                induk.Add((b, k));
                b++;
                if (k.Split('.').Length != 4) continue;
                int n = 1;
                foreach (var (x, y) in EksporSiskeudes.Pasangkan(la.Where(r => r.KodeRekening == k).ToList(), lm.Where(r => r.KodeRekening == k).ToList()))
                {
                    var z = (y ?? x)!;
                    ws.Cell(b, 2).Value = $"{n++:00}. {z.Uraian}";
                    ws.Cell(b, 3).Value = z.SumberDana;
                    Rinci(ws, b, KVolS, x, z.Satuan);
                    Rinci(ws, b, KVolM, y, z.Satuan);
                    rinci.Add((b, k));
                    b++;
                }
            }
        }
        // Baris induk = SUM rincian yang kodenya berawalan kode induk.
        foreach (var (baris, kode) in induk)
        {
            var anak = rinci.Where(x => Batas.Cocok(x.Kode, kode)).Select(x => x.Baris).ToList();
            ws.Cell(baris, KJmlS).FormulaA1 = Jumlahkan(anak, HJmlS);
            ws.Cell(baris, KJmlM).FormulaA1 = Jumlahkan(anak, HJmlM);
        }

        // Rekapitulasi APBDes (semua rumus).
        var rk = Kutip(LembarRingkasan);
        int p4 = bagianBaris["4"], p61 = bagianBaris["6.1"], p62 = bagianBaris["6.2"];
        int awalRekap = b;
        void Rekap(string teks, string rumusSemula, string rumusMenjadi)
        {
            ws.Cell(b, 1).Value = teks; ws.Range(b, 1, b, KHargaS).Merge();
            ws.Cell(b, KJmlS).FormulaA1 = rumusSemula; ws.Cell(b, KJmlM).FormulaA1 = rumusMenjadi;
            var t = ws.Range(b, 1, b, KSelisih);
            t.Style.Font.Bold = true; t.Style.Fill.BackgroundColor = BarisTotal;
            b++;
        }
        int rP = b; Rekap("JUMLAH PENDAPATAN", $"G{p4}", $"K{p4}");
        int rB = b; Rekap("JUMLAH BELANJA", $"{rk}!F{totRingkas}", $"{rk}!G{totRingkas}");
        int rS = b; Rekap("SURPLUS / (DEFISIT)", $"G{rP}-G{rB}", $"K{rP}-K{rB}");
        int rN = b; Rekap("PEMBIAYAAN NETTO", $"G{p61}-G{p62}", $"K{p61}-K{p62}");
        Rekap("SISA LEBIH PEMBIAYAAN ANGGARAN TAHUN BERJALAN", $"G{rS}+G{rN}", $"K{rS}+K{rN}");
        ws.Range(awalRekap, 1, awalRekap, KSelisih).Style.Border.TopBorder = XLBorderStyleValues.Double;

        for (int r = 6; r < b; r++) ws.Cell(r, KSelisih).FormulaA1 = $"K{r}-G{r}";
        var isi = ws.Range(6, 1, b - 1, KSelisih);
        isi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; isi.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        isi.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        ws.Range(6, 1, b - 1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range(6, 3, b - 1, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        foreach (var c in new[] { KHargaS, KJmlS, KHargaM, KJmlM, KSelisih }) ws.Range(6, c, b - 1, c).Style.NumberFormat.Format = FmtRp;
        foreach (var c in new[] { KVolS, KHargaS, KJmlS, KVolM, KHargaM, KJmlM, KSelisih }) ws.Range(6, c, b - 1, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Column(2).Style.Alignment.WrapText = true;
        Lebar(ws, 14, 44, 11, 10, 10, 15, 17, 10, 10, 15, 17, 19);
        TinggiOtomatis(ws, 6, b - 1, (2, 44));
        TandaTangan(ws, b + 2, new[] { 2, 6, 10 }, desa, tgl, ("Kaur Keuangan,", string.IsNullOrWhiteSpace(desa.KaurKeuangan) ? "(............................)" : desa.KaurKeuangan.ToUpperInvariant()));
        ws.SheetView.FreezeRows(5);
        AturCetak(ws, 5, KSelisih);
        return p4;
    }

    // ------------------------------------------------------------------ tautan mudah diklik

    /// <summary>
    /// Excel hanya mengikuti hyperlink bila TULISANNYA yang diklik, bukan ruang kosong di sel. Agar seluruh "tombol"
    /// bisa diklik: tulisan diperlebar dengan spasi sampai hampir memenuhi lebar sel (termasuk sel gabungan), huruf
    /// minimal 11 pt tebal, baris minimal 22 pt, rata tengah vertikal, dan diberi keterangan (ScreenTip).
    /// </summary>
    static void RapikanTautan(XLWorkbook wb)
    {
        foreach (var ws in wb.Worksheets)
        {
            foreach (var h in ws.Hyperlinks.ToList())
            {
                var c = h.Cell;
                if (c == null) continue;
                var area = c.IsMerged() ? c.MergedRange() : c.AsRange();
                double lebarPt = 0;
                for (int k = area.FirstColumn().ColumnNumber(); k <= area.LastColumn().ColumnNumber(); k++)
                    lebarPt += LebarKolomPt(ws.Column(k).Width);
                var gaya = area.Style;
                var navigasi = gaya.Alignment.Horizontal == XLAlignmentHorizontalValues.Left || gaya.Alignment.Horizontal == XLAlignmentHorizontalValues.General;
                double huruf = Math.Max(c.Style.Font.FontSize, navigasi ? 10 : 11);
                area.Style.Font.FontSize = huruf;
                if (!navigasi) area.Style.Font.Bold = true;
                area.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                area.Style.Alignment.WrapText = false;
                var baris = ws.Row(c.Address.RowNumber);
                var tinggiMin = navigasi ? 20 : 24;
                if (baris.Height < tinggiMin) baris.Height = tinggiMin;

                var tujuan = h.InternalAddress?.Split('!')[0].Trim('\'').Replace("''", "'") ?? "";
                h.Tooltip = tujuan == "" ? "Klik untuk membuka" : $"Klik untuk membuka lembar {tujuan}";

                if (c.HasFormula) continue;
                var asli = c.GetString();
                var teks = navigasi ? asli.TrimEnd() : asli.Trim();
                if (teks == "") continue;
                // Perkiraan lebar (Calibri): huruf ≈ 0,52 × ukuran (tebal 0,56), emoji ≈ 1,1 × ukuran, spasi ≈ 0,23 × ukuran.
                double perHuruf = huruf * (area.Style.Font.Bold ? 0.56 : 0.52);
                double lebarTeks = teks.EnumerateRunes().Sum(r => r.Value > 0x2000 ? huruf * 1.1 : perHuruf);
                double spasi = huruf * 0.23;
                int tambah = (int)Math.Floor((lebarPt * 0.94 - 6 - lebarTeks) / spasi);
                if (tambah < 2) continue;
                c.Value = gaya.Alignment.Horizontal == XLAlignmentHorizontalValues.Center
                    ? new string(' ', tambah / 2) + teks + new string(' ', tambah - tambah / 2)
                    : teks + new string(' ', tambah);
                if (navigasi) area.Style.Alignment.Indent = 0;
            }
        }
    }

    /// <summary>Lebar kolom Excel (satuan karakter) ke titik (pt), untuk huruf standar Calibri 11.</summary>
    static double LebarKolomPt(double lebar) => Math.Max(0, (lebar * 7 + 5) * 0.75);

    // ------------------------------------------------------------------ bantu

    static string Kutip(string lembar) => "'" + lembar.Replace("'", "''") + "'";

    static void Judul(IXLWorksheet ws, int r, int kolom, string teks, double ukuran, XLColor warna)
    {
        var g = ws.Range(r, 1, r, kolom).Merge();
        ws.Cell(r, 1).Value = teks;
        g.Style.Font.Bold = true; g.Style.Font.FontSize = ukuran; g.Style.Font.FontColor = warna;
        g.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Row(r).Height = ukuran >= 14 ? 18.75 : 15.75;
    }

    static void Tautan(IXLRange r, string teks, string lembar, XLColor warna)
    {
        if (r.ColumnCount() > 1) r.Merge();
        var c = r.FirstCell();
        c.Value = teks;
        c.SetHyperlink(new XLHyperlink($"{Kutip(lembar)}!A1"));
        r.Style.Fill.BackgroundColor = warna; r.Style.Font.FontColor = XLColor.White; r.Style.Font.Bold = true; r.Style.Font.FontSize = 9;
        r.Style.Font.Underline = XLFontUnderlineValues.None;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r.Worksheet.Row(r.FirstRow().RowNumber()).Height = 18;
    }

    /// <summary>Kepala tabel biru tua; kolom mulai <paramref name="kolomHijau"/> berwarna hijau tua (bagian realisasi).</summary>
    static void KepalaTabel(IXLWorksheet ws, int r, string[] judul, int kolomHijau)
    {
        for (int i = 0; i < judul.Length; i++) ws.Cell(r, i + 1).Value = judul[i];
        var g = ws.Range(r, 1, r, judul.Length);
        g.Style.Font.Bold = true; g.Style.Font.FontColor = XLColor.White; g.Style.Fill.BackgroundColor = Biru;
        g.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center; g.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        g.Style.Alignment.WrapText = true;
        g.Style.Border.OutsideBorder = XLBorderStyleValues.Medium; g.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        if (kolomHijau <= judul.Length) ws.Range(r, kolomHijau, r, judul.Length).Style.Fill.BackgroundColor = HijauTua;
        ws.Row(r).Height = 30;
    }

    /// <summary>
    /// Excel tidak selalu menyesuaikan tinggi baris berisi teks terbungkus, sehingga teks bawah terpotong.
    /// Perkirakan jumlah baris teks dari panjang isi dan lebar kolom, lalu atur tinggi baris.
    /// </summary>
    static void TinggiOtomatis(IXLWorksheet ws, int dari, int sampai, params (int Kolom, double Lebar)[] kolom)
    {
        for (int r = dari; r <= sampai; r++)
        {
            int baris = 1;
            foreach (var (k, lebar) in kolom)
            {
                var teks = ws.Cell(r, k).GetString();
                if (teks.Length == 0) continue;
                var muat = Math.Max(1, (int)(lebar * (ws.Cell(r, k).Style.Font.Bold ? 1.0 : 1.12)));
                baris = Math.Max(baris, (int)Math.Ceiling(teks.Length / (double)muat));
            }
            if (baris > 1) ws.Row(r).Height = 13.5 * baris + 1.5;
        }
    }

    static void Lebar(IXLWorksheet ws, params double[] lebar)
    {
        for (int i = 0; i < lebar.Length; i++) ws.Column(i + 1).Width = lebar[i];
    }

    static void AturCetak(IXLWorksheet ws, int barisJudul, int kolom)
    {
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.FolioPaper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(barisJudul, barisJudul);
        ws.PageSetup.Margins.Left = 0.4; ws.PageSetup.Margins.Right = 0.4;
        ws.PageSetup.CenterHorizontally = true;
    }

    /// <summary>Blok tanda tangan tiga kolom: Kepala Desa, Sekretaris Desa, dan pihak ketiga (PKA/penyusun).</summary>
    static void TandaTangan(IXLWorksheet ws, int r, int[] kolom, DataDesa desa, string tgl, (string Jabatan, string Nama) ketiga)
    {
        var namaDesa = (desa.NamaDesa ?? "").Trim();
        var tempat = string.IsNullOrWhiteSpace(desa.TempatTtd) ? namaDesa : desa.TempatTtd.Trim();
        ws.Cell(r, kolom[0]).Value = "Mengesahkan,";
        ws.Cell(r + 1, kolom[0]).Value = $"KEPALA DESA {namaDesa.ToUpperInvariant()}".Trim();
        ws.Cell(r + 5, kolom[0]).Value = string.IsNullOrWhiteSpace(desa.KepalaDesa) ? "(............................)" : desa.KepalaDesa.ToUpperInvariant();
        ws.Cell(r, kolom[1]).Value = "Telah Diverifikasi,";
        ws.Cell(r + 1, kolom[1]).Value = "SEKRETARIS DESA";
        ws.Cell(r + 5, kolom[1]).Value = string.IsNullOrWhiteSpace(desa.Sekdes) ? "(............................)" : desa.Sekdes.ToUpperInvariant();
        ws.Cell(r, kolom[2]).Value = (tempat == "" ? "" : tempat + ", ") + tgl;
        ws.Cell(r + 1, kolom[2]).Value = ketiga.Jabatan;
        ws.Cell(r + 5, kolom[2]).Value = ketiga.Nama;
        foreach (var c in kolom)
        {
            ws.Cell(r + 1, c).Style.Font.Bold = true;
            ws.Cell(r + 5, c).Style.Font.Bold = true;
            ws.Cell(r + 5, c).Style.Font.Underline = XLFontUnderlineValues.Single;
        }
    }

    static string NamaLembar(string teks, HashSet<string> dipakai)
    {
        foreach (var c in new[] { ':', '\\', '/', '?', '*', '[', ']', '\'' }) teks = teks.Replace(c, ' ');
        teks = System.Text.RegularExpressions.Regex.Replace(teks, @"\s+", " ").Trim();
        if (teks.Length > 31) teks = teks[..31].Trim();
        var dasar = teks;
        int i = 2;
        while (!dipakai.Add(teks)) { var akhiran = $" ({i++})"; teks = (dasar.Length + akhiran.Length > 31 ? dasar[..(31 - akhiran.Length)] : dasar) + akhiran; }
        return teks;
    }
}
