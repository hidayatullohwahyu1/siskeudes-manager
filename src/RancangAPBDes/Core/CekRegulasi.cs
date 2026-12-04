namespace RancangAPBDes.Core;

/// <summary>
/// Pemeriksaan otomatis terhadap regulasi:
/// - Permendes PDT Nomor 11 Tahun 2026 tentang Rincian Prioritas Penggunaan Dana Desa (berlaku mulai TA 2027):
///   larangan penggunaan Dana Desa, rehabilitasi ringan kantor maks. Rp25 juta (material, tanpa upah),
///   dan upah Padat Karya Tunai Desa 30%–50% dari biaya kegiatan.
/// - PMK Nomor 82 Tahun 2026: ADD hasil pemotongan DAU diprioritaskan untuk Penghasilan Tetap.
/// Kode sumber dana Dana Desa = DDS, Alokasi Dana Desa = ADD (seperti Siskeudes).
/// </summary>
public static class CekRegulasi
{
    public const string Permendes = "Permendes PDT 11/2026";
    public const string Pmk = "PMK 82/2026";
    const string Dd = "DDS", Add = "ADD";
    public const decimal MaksRehabKantor = 25_000_000m;

    static bool Sd(string a, string b) => string.Equals((a ?? "").Trim(), b, StringComparison.OrdinalIgnoreCase);
    static bool Ada(string teks, params string[] kata) => kata.Any(k => teks.Contains(k, StringComparison.OrdinalIgnoreCase));
    static string Rp(decimal v) => Kalkulasi.Rp(v);
    static bool Upah(string rek) => Lookup.NamaRekening(rek).Contains("Upah", StringComparison.OrdinalIgnoreCase);

    public static List<Peringatan> Periksa(DataSkenario d)
    {
        var hasil = new List<Peringatan>();
        void Salah(string teks, string solusi, string tujuan) => hasil.Add(new Peringatan { Level = "Kesalahan", Teks = teks, Solusi = solusi, Tujuan = tujuan });
        void Awas(string teks, string solusi, string tujuan) => hasil.Add(new Peringatan { Level = "Perhatian", Teks = teks, Solusi = solusi, Tujuan = tujuan });

        var rows = Kalkulasi.RincianBelanja(d).Where(x => x.R.Jumlah != 0).ToList();
        var dd = rows.Where(x => Sd(x.Sd, Dd)).ToList();

        // ---- Larangan penggunaan Dana Desa (Lampiran huruf D) ----
        // 2 & 4: honorarium / penghasilan / jaminan sosial kepala desa, perangkat, BPD (Belanja Pegawai 5.1, honor PKPKD/PPKD 5.2.2.06).
        foreach (var g in dd.Where(x => x.R.KodeRekening.StartsWith("5.1.") || x.R.KodeRekening == "5.2.2.06").GroupBy(x => x.K.Kode))
        {
            var rek = string.Join(", ", g.Select(x => x.R.KodeRekening).Distinct().OrderBy(x => x, KodeComparer.Instance));
            Salah($"[{Permendes}] Dana Desa dipakai untuk honorarium/penghasilan/jaminan sosial Kepala Desa, perangkat, atau BPD: kegiatan {g.Key} rekening {rek} ({Rp(g.Sum(x => x.R.Jumlah))}).",
                "Dana Desa dilarang untuk honorarium, penghasilan, dan iuran jaminan sosial Kepala Desa/perangkat/BPD (Lampiran huruf D angka 2 dan 4). Ganti sumber dananya, mis. ADD atau PAD.",
                "cari:" + g.Key);
        }
        // 3: perjalanan dinas ke luar kabupaten/kota.
        foreach (var g in dd.Where(x => x.R.KodeRekening == "5.2.3.02").GroupBy(x => x.K.Kode))
            Salah($"[{Permendes}] Dana Desa dipakai untuk perjalanan dinas luar kabupaten/kota (5.2.3.02) di kegiatan {g.Key}: {Rp(g.Sum(x => x.R.Jumlah))}.",
                "Dilarang (Lampiran huruf D angka 3). Ganti sumber dana selain Dana Desa, atau ubah menjadi perjalanan dalam kabupaten bila memang demikian.",
                "cari:" + g.Key);
        // 1: pembangunan tempat ibadah.
        foreach (var g in dd.Where(x => Ada(x.K.Nama + " " + x.P.Nama + " " + x.R.Uraian, "tempat ibadah", "masjid", "musholla", "mushola", "musala", "gereja", "pura", "vihara", "klenteng")).GroupBy(x => x.K.Kode))
            Salah($"[{Permendes}] Dana Desa terindikasi dipakai untuk tempat ibadah di kegiatan {g.Key}: {Rp(g.Sum(x => x.R.Jumlah))}.",
                "Pembangunan tempat ibadah dilarang dibiayai Dana Desa (Lampiran huruf D angka 1). Gunakan sumber dana lain (PAD, bantuan keuangan, swadaya).",
                "cari:" + g.Key);
        // 5 & 6: bimbingan teknis aparatur / studi banding luar kabupaten.
        foreach (var g in dd.Where(x => Ada(x.K.Nama + " " + x.P.Nama + " " + x.R.Uraian, "bimtek", "bimbingan teknis", "studi banding")
                                        && (x.K.KodeSubBidang == "4.3" || Ada(x.K.Nama + " " + x.P.Nama + " " + x.R.Uraian, "aparatur", "perangkat desa", "kepala desa", "BPD", "studi banding"))).GroupBy(x => x.K.Kode))
            Awas($"[{Permendes}] Dana Desa terindikasi untuk bimtek/studi banding aparatur di kegiatan {g.Key}: {Rp(g.Sum(x => x.R.Jumlah))}.",
                "Dilarang: bimtek bagi Kepala Desa/perangkat/BPD dan bimtek/studi banding ke luar kabupaten (Lampiran huruf D angka 5–6). Pengembangan kapasitas warga boleh, swakelola dan bertempat di Desa.",
                "cari:" + g.Key);

        // ---- Kantor kepala Desa / balai Desa (Lampiran huruf C & D angka 1) ----
        var kantor = dd.Where(x => x.K.KodeSubBidang == "1.2" || Ada(x.K.Nama + " " + x.P.Nama, "kantor desa", "kantor kepala desa", "balai desa")).ToList();
        foreach (var g in kantor.GroupBy(x => x.K.Kode))
        {
            var total = g.Sum(x => x.R.Jumlah);
            var upah = g.Where(x => Upah(x.R.KodeRekening) || Ada(x.R.Uraian, "upah", "tukang", "HOK", "pekerja")).Sum(x => x.R.Jumlah);
            var modal = g.Where(x => x.R.KodeRekening.StartsWith("5.3.")).Sum(x => x.R.Jumlah);
            if (total > MaksRehabKantor)
                Salah($"[{Permendes}] Dana Desa untuk kantor/balai Desa di kegiatan {g.Key} sebesar {Rp(total)} melebihi batas rehabilitasi ringan {Rp(MaksRehabKantor)}.",
                    $"Pembangunan kantor/balai Desa dilarang dari Dana Desa; yang dibolehkan hanya rehabilitasi/perbaikan ringan maks. {Rp(MaksRehabKantor)}. Kurangi porsi Dana Desa {Rp(total - MaksRehabKantor)} atau pindahkan ke sumber dana lain.",
                    "cari:" + g.Key);
            if (upah > 0)
                Salah($"[{Permendes}] Dana Desa untuk kantor/balai Desa di kegiatan {g.Key} memuat upah tenaga kerja {Rp(upah)}.",
                    "Rehabilitasi ringan kantor dari Dana Desa hanya untuk bahan/material dari desa setempat dan dikerjakan gotong royong — bukan untuk upah. Pindahkan upah ke sumber dana lain.",
                    "cari:" + g.Key);
            else if (total <= MaksRehabKantor)
                Awas($"[{Permendes}] Dana Desa {Rp(total)} untuk kantor/balai Desa di kegiatan {g.Key}.",
                    "Boleh hanya sebagai rehabilitasi/perbaikan ringan (maks. Rp25 juta, material dari desa setempat, gotong royong), diputuskan Musyawarah Desa dengan berita acara, dan wajib rekomendasi APIP kabupaten.",
                    "cari:" + g.Key);
        }

        // ---- Padat Karya Tunai Desa: upah 30%–50% dari biaya kegiatan (Pasal 11 ayat 3) ----
        foreach (var k in d.Kegiatan)
        {
            var pktd = k.Paket.Where(p => string.Equals(p.Pktd, "PKTD", StringComparison.OrdinalIgnoreCase)).ToList();
            var biaya = pktd.Sum(p => p.Total);
            if (biaya <= 0) continue;
            var upah = pktd.SelectMany(p => p.Rincian).Where(r => Upah(r.KodeRekening)).Sum(r => r.Jumlah);
            var persen = Math.Round(upah / biaya * 100, 1);
            if (persen < 30 || persen > 50)
            {
                var batas = persen < 30 ? 0.30m : 0.50m;
                var geser = Math.Ceiling(Math.Abs(biaya * batas - upah) / 1000) * 1000;
                Awas($"[{Permendes}] Upah Padat Karya Tunai kegiatan {k.Kode} {k.Nama}: {persen.ToString("0.#", Budaya.Id)}% ({Rp(upah)} dari {Rp(biaya)}); seharusnya 30%–50%.",
                    persen < 30
                        ? $"Tambah porsi upah (rekening Upah Tenaga Kerja, mis. 5.3.5.02) kira-kira {Rp(geser)}, atau kurangi bahan/material. Bila kegiatan ini bukan PKTD, ubah PKTD/Non PKTD di data Paket."
                        : $"Kurangi upah kira-kira {Rp(geser)} atau tambah bahan/material agar upah maks. 50%.",
                    "cari:" + k.Kode);
            }
        }

        // ---- PMK 82/2026: ADD diprioritaskan untuk Penghasilan Tetap ----
        var siltap = rows.Where(x => x.R.KodeRekening is "5.1.1.01" or "5.1.2.01").ToList();
        var siltapTotal = siltap.Sum(x => x.R.Jumlah);
        var siltapBukanAdd = siltap.Where(x => !Sd(x.Sd, Add)).Sum(x => x.R.Jumlah);
        var paguAdd = d.Pendapatan.Concat(d.PenerimaanPembiayaan).Where(r => Sd(r.SumberDana, Add)).Sum(r => r.Jumlah);
        var addLain = rows.Where(x => Sd(x.Sd, Add) && x.R.KodeRekening is not ("5.1.1.01" or "5.1.2.01")).Sum(x => x.R.Jumlah);
        if (siltapBukanAdd > 0 && addLain > 0)
        {
            var bisaPindah = Math.Min(siltapBukanAdd, addLain);
            Awas($"[{Pmk}] Penghasilan Tetap {Rp(siltapBukanAdd)} dibiayai selain ADD, padahal ADD {Rp(addLain)} dipakai untuk belanja lain.",
                $"ADD (hasil pemotongan DAU) diprioritaskan untuk pembayaran Penghasilan Tetap (Pasal 6 ayat 2). Pertimbangkan memindahkan Siltap sekitar {Rp(bisaPindah)} ke ADD dan menggeser belanja lain ke sumber dana tersebut.",
                "cari:1.1.0");
        }
        else if (siltapTotal > 0 && paguAdd > 0 && paguAdd < siltapTotal)
            Awas($"[{Pmk}] Pagu ADD {Rp(paguAdd)} lebih kecil dari kebutuhan Penghasilan Tetap {Rp(siltapTotal)}.",
                "Kekurangan Siltap dibiayai sumber lain (mis. PAD). Pastikan pagu ADD sesuai Perbup/pemberitahuan pagu terbaru — sebagian ADD kini disalurkan langsung dari RKUN ke RKD setiap bulan.",
                "pendapatan");

        return hasil;
    }

    /// <summary>Ringkasan Dana Desa untuk publikasi (Permendes Pasal 15: nama kegiatan, lokasi, anggaran, sumber dana).</summary>
    public static List<(Kegiatan K, decimal Dd, decimal Total)> KegiatanDanaDesa(DataSkenario d) =>
        Kalkulasi.RincianBelanja(d).Where(x => Sd(x.Sd, Dd) && x.R.Jumlah != 0).GroupBy(x => x.K)
            .Select(g => (g.Key, g.Sum(x => x.R.Jumlah), g.Key.Total))
            .OrderBy(x => x.Key.Kode, KodeComparer.Instance).ToList();
}
