namespace RancangAPBDes.Core;

public class BarisSumberDana
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public decimal Pagu { get; init; }
    public decimal Dipakai { get; init; }
    public decimal Sisa => Pagu - Dipakai;
    public bool Kurang => Sisa < 0;
    public decimal Persen => Pagu == 0 ? (Dipakai > 0 ? 100 : 0) : Math.Round(Dipakai / Pagu * 100, 1);
    /// <summary>Sisa dalam bentuk ringkas untuk bilah status, mis. "6,3 jt" atau "−1,5 jt".</summary>
    public string SisaRingkas => Kalkulasi.Ringkas(Sisa);
    public string Keterangan => $"{Nama}: pagu {Kalkulasi.Rp(Pagu)}, dipakai {Kalkulasi.Rp(Dipakai)}, " + (Sisa < 0 ? $"KURANG {Kalkulasi.Rp(-Sisa)}" : $"sisa {Kalkulasi.Rp(Sisa)}");
}

public class BarisBidang
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public decimal Jumlah { get; init; }
    public decimal Persen { get; init; }
    public int JumlahKegiatan { get; init; }
}

public class HasilAturan
{
    public string Nama { get; init; } = "";
    public string Batas { get; init; } = "";
    public decimal Nilai { get; init; }
    public decimal Dasar { get; init; }
    public string NamaDasar { get; init; } = "";
    public decimal Persen { get; init; }
    public bool Terpenuhi { get; init; }
    public string Status => Terpenuhi ? "Sesuai" : "TIDAK SESUAI";
}

public class Peringatan
{
    public string Level { get; init; } = "Info";   // Kesalahan / Perhatian / Info
    public string Teks { get; init; } = "";
    /// <summary>Cara memperbaiki (ditampilkan di bawah teks peringatan).</summary>
    public string Solusi { get; init; } = "";
    /// <summary>Perintah navigasi ke tempat perbaikan, mis. "pendapatan", "pembiayaan", "aturan", "cari:DDS".</summary>
    public string Tujuan { get; init; } = "";
    public string LabelTujuan => Tujuan switch
    {
        "" => "",
        "pendapatan" => "Buka Pendapatan ›",
        "pembiayaan" => "Buka Pembiayaan ›",
        "aturan" => "Buka Aturan ›",
        "kegiatan" => "Buka Kegiatan ›",
        _ => "Lihat Kegiatan ›"
    };
    public bool AdaSolusi => Solusi != "";
    /// <summary>Keterangan peraturan (tanggal ditetapkan, pokok) saat kursor diarahkan; null bila bukan catatan regulasi.</summary>
    public string? KeteranganDasar => DasarHukum.Dari(Teks)?.Keterangan;
    public bool AdaTujuan => Tujuan != "";
    public int Urutan => Level switch { "Kesalahan" => 0, "Perhatian" => 1, _ => 2 };
    public string Ikon => Level switch { "Kesalahan" => "✖", "Perhatian" => "⚠", _ => "ℹ" };
}

public class HasilHitung
{
    public decimal TotalPendapatan { get; init; }
    public decimal TotalBelanja { get; init; }
    public decimal Surplus => TotalPendapatan - TotalBelanja;
    public decimal PenerimaanPembiayaan { get; init; }
    public decimal PengeluaranPembiayaan { get; init; }
    public decimal PembiayaanNetto => PenerimaanPembiayaan - PengeluaranPembiayaan;
    /// <summary>Sisa lebih/kurang perhitungan anggaran tahun berjalan (idealnya 0).</summary>
    public decimal SisaAnggaran => Surplus + PembiayaanNetto;
    public int JumlahKegiatan { get; init; }
    public List<BarisSumberDana> PerSumberDana { get; init; } = new();
    public List<BarisBidang> PerBidang { get; init; } = new();
    public List<HasilAturan> Aturan { get; init; } = new();
    public List<Peringatan> Peringatan { get; init; } = new();
    public int JumlahKesalahan => Peringatan.Count(p => p.Level == "Kesalahan");
}

public static class Kalkulasi
{
    public static string Rp(decimal v) => "Rp " + v.ToString("#,##0", Budaya.Id);

    /// <summary>Angka ringkas: 1,23 M · 15,2 jt · 750 rb · 0 (tanda minus "−").</summary>
    public static string Ringkas(decimal v)
    {
        var a = Math.Abs(v);
        var s = a >= 1_000_000_000m ? (a / 1_000_000_000m).ToString("#,##0.##", Budaya.Id) + " M"
              : a >= 1_000_000m ? (a / 1_000_000m).ToString("#,##0.#", Budaya.Id) + " jt"
              : a >= 1_000m ? (a / 1_000m).ToString("#,##0", Budaya.Id) + " rb"
              : a.ToString("#,##0", Budaya.Id);
        return (v < 0 ? "−" : "") + s;
    }

    static string SdRincian(RincianAnggaran r, Paket? p) =>
        !string.IsNullOrWhiteSpace(r.SumberDana) ? r.SumberDana : (p?.SumberDana ?? "");

    public static IEnumerable<(Kegiatan K, Paket P, RincianAnggaran R, string Sd)> RincianBelanja(DataSkenario d)
    {
        foreach (var k in d.Kegiatan)
            foreach (var p in k.Paket)
                foreach (var r in p.Rincian)
                    yield return (k, p, r, SdRincian(r, p));
    }

    public static HasilHitung Hitung(DataSkenario d, Referensi refr)
    {
        var peringatan = new List<Peringatan>();
        void Tambah(string level, string teks) => peringatan.Add(new Peringatan { Level = level, Teks = teks });
        void Salah(string teks, string solusi, string tujuan) => peringatan.Add(new Peringatan { Level = "Kesalahan", Teks = teks, Solusi = solusi, Tujuan = tujuan });

        decimal pend = d.Pendapatan.Sum(r => r.Jumlah);
        decimal terima = d.PenerimaanPembiayaan.Sum(r => r.Jumlah);
        decimal keluar = d.PengeluaranPembiayaan.Sum(r => r.Jumlah);
        var belanjaRows = RincianBelanja(d).ToList();
        decimal belanja = belanjaRows.Sum(x => x.R.Jumlah);

        // ---- per sumber dana ----
        var pagu = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var pakai = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        void Add(Dictionary<string, decimal> dict, string k, decimal v)
        {
            k = string.IsNullOrWhiteSpace(k) ? "" : k.Trim().ToUpperInvariant();
            dict[k] = dict.TryGetValue(k, out var x) ? x + v : v;
        }
        foreach (var r in d.Pendapatan) Add(pagu, r.SumberDana, r.Jumlah);
        foreach (var r in d.PenerimaanPembiayaan) Add(pagu, r.SumberDana, r.Jumlah);
        foreach (var r in d.PengeluaranPembiayaan) Add(pakai, r.SumberDana, r.Jumlah);
        foreach (var x in belanjaRows) Add(pakai, x.Sd, x.R.Jumlah);

        var kodeSd = pagu.Keys.Union(pakai.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var urutRef = refr.SumberDana.Select((s, i) => (s.Kode, i)).ToDictionary(x => x.Kode, x => x.i, StringComparer.OrdinalIgnoreCase);
        var perSd = kodeSd
            .Select(k => new BarisSumberDana
            {
                Kode = k == "" ? "(kosong)" : k,
                Nama = k == "" ? "Sumber dana belum dipilih" : Lookup.NamaSumberDana(k),
                Pagu = pagu.GetValueOrDefault(k),
                Dipakai = pakai.GetValueOrDefault(k)
            })
            .Where(b => b.Pagu != 0 || b.Dipakai != 0)
            .OrderBy(b => urutRef.TryGetValue(b.Kode, out var i) ? i : 999).ThenBy(b => b.Kode)
            .ToList();

        var sisaLain = perSd.Where(x => x.Kode != "(kosong)" && x.Sisa > 0).OrderByDescending(x => x.Sisa).ToList();
        foreach (var b in perSd)
        {
            if (b.Kode == "(kosong)")
            {
                var tanpaSd = belanjaRows.Where(x => string.IsNullOrWhiteSpace(x.Sd)).Select(x => x.K.Kode).Distinct().OrderBy(x => x, KodeComparer.Instance).ToList();
                Salah($"Ada rincian senilai {Rp(b.Dipakai + b.Pagu)} yang belum dipilih sumber dananya.",
                    (tanpaSd.Count > 0 ? $"Ada di kegiatan {string.Join(", ", tanpaSd.Take(8))}. " : "") +
                    "Buka paket/RAB Rinci kegiatan itu, tekan Ubah, lalu pilih Sumber Dana (atau isi Sumber Dana di data Paket).",
                    tanpaSd.Count > 0 ? "cari:" + tanpaSd[0] : "belanja");
            }
            else if (b.Kurang)
            {
                var kurang = -b.Sisa;
                var keg = belanjaRows.Where(x => string.Equals(x.Sd, b.Kode, StringComparison.OrdinalIgnoreCase))
                    .GroupBy(x => x.K.Kode).Select(g => (Kode: g.Key, Nilai: g.Sum(x => x.R.Jumlah))).OrderByDescending(x => x.Nilai).Take(3).ToList();
                var saran = new List<string> { $"kurangi belanja yang memakai {b.Kode} sebesar {Rp(kurang)}" + (keg.Count > 0 ? $" (terbesar: {string.Join(", ", keg.Select(x => $"{x.Kode} {Rp(x.Nilai)}"))})" : "") };
                var cukup = sisaLain.Where(x => x.Sisa >= kurang).ToList();
                if (cukup.Count > 0) saran.Add($"pindahkan sebagian rincian ke sumber dana yang masih tersisa: {string.Join(", ", cukup.Take(3).Select(x => $"{x.Kode} sisa {Rp(x.Sisa)}"))}");
                else if (sisaLain.Count > 0) saran.Add($"pindahkan sebagian ke sumber dana lain yang tersisa ({string.Join(", ", sisaLain.Take(3).Select(x => $"{x.Kode} {Rp(x.Sisa)}"))})");
                saran.Add($"atau tambah pendapatan/penerimaan pembiayaan bersumber {b.Kode}");
                Salah($"Belanja dari {b.Kode} ({b.Nama}) melebihi pagu sebesar {Rp(kurang)}.",
                    $"Pagu {b.Kode} {Rp(b.Pagu)}, dipakai {Rp(b.Dipakai)}. Pilih salah satu: " + string.Join("; ", saran) + ".",
                    "cari:" + b.Kode);
            }
            else if (b.Sisa > 0)
                Tambah("Info", $"Dana {b.Kode} ({b.Nama}) masih tersisa {Rp(b.Sisa)} yang belum dialokasikan.");
        }

        // ---- keseimbangan APBDes ----
        var sisaAnggaran = pend - belanja + terima - keluar;
        if (sisaAnggaran < 0)
            Salah($"Anggaran defisit dan tidak tertutup pembiayaan: kurang {Rp(-sisaAnggaran)}.",
                $"Pendapatan {Rp(pend)} + pembiayaan netto {Rp(terima - keluar)} < belanja {Rp(belanja)}. Tambah pendapatan atau Penerimaan Pembiayaan (mis. SiLPA 6.1.1.01) minimal {Rp(-sisaAnggaran)}, atau kurangi belanja sebesar itu.",
                "pembiayaan");
        else if (sisaAnggaran > 0)
            Tambah("Info", $"Masih ada {Rp(sisaAnggaran)} yang belum dialokasikan (SiLPA tahun berjalan).");

        // ---- per bidang ----
        var perBidang = refr.Bidang
            .Select(b =>
            {
                var keg = d.Kegiatan.Where(k => k.KodeSubBidang.Split('.')[0] == b.Kode).ToList();
                var jml = keg.Sum(k => k.Total);
                return new BarisBidang
                {
                    Kode = b.Kode, Nama = b.Nama, Jumlah = jml, JumlahKegiatan = keg.Count,
                    Persen = belanja == 0 ? 0 : Math.Round(jml / belanja * 100, 1)
                };
            })
            .ToList();
        var bidangTakDikenal = d.Kegiatan.Where(k => !refr.Bidang.Any(b => b.Kode == k.KodeSubBidang.Split('.')[0])).ToList();
        if (bidangTakDikenal.Count > 0)
        {
            var jml = bidangTakDikenal.Sum(k => k.Total);
            perBidang.Add(new BarisBidang
            {
                Kode = "?", Nama = "Bidang tidak ada di referensi", Jumlah = jml, JumlahKegiatan = bidangTakDikenal.Count,
                Persen = belanja == 0 ? 0 : Math.Round(jml / belanja * 100, 1)
            });
        }

        // ---- pemeriksaan isian ----
        foreach (var g in d.Kegiatan.GroupBy(k => k.Kode).Where(g => g.Count() > 1))
            Salah($"Kode kegiatan {g.Key} dipakai {g.Count()} kali.", $"Buka Kegiatan, pilih salah satu kegiatan {g.Key}, tekan Ubah, lalu ganti Kd Kegiatan dengan nomor yang belum dipakai.", "cari:" + g.Key);

        foreach (var k in d.Kegiatan)
        {
            var nama = string.IsNullOrWhiteSpace(k.Nama) ? "(tanpa nama)" : k.Nama;
            if (string.IsNullOrWhiteSpace(k.Nama))
                Tambah("Perhatian", $"Kegiatan {k.Kode} belum diberi nama.");
            if (!refr.SubBidang.Any(s => s.Kode == k.KodeSubBidang))
                Tambah("Perhatian", $"Kegiatan {k.Kode} {nama}: sub bidang {k.KodeSubBidang} tidak ada di referensi.");
            if (k.Paket.Count == 0)
                Tambah("Perhatian", $"Kegiatan {k.Kode} {nama} belum memiliki paket/rincian.");
            foreach (var p in k.Paket)
            {
                var np = string.IsNullOrWhiteSpace(p.Nama) ? "(paket tanpa nama)" : p.Nama;
                if (p.Rincian.Count == 0)
                    Tambah("Perhatian", $"{k.Kode} {nama} › {np}: belum ada rincian RAB.");
                foreach (var r in p.Rincian)
                {
                    var tempat = $"{k.Kode} {nama} › {np}";
                    CekRincian(r, tempat, "5", Tambah);
                    if (!string.IsNullOrWhiteSpace(p.SumberDana) && !string.IsNullOrWhiteSpace(r.SumberDana) &&
                        !string.Equals(p.SumberDana, r.SumberDana, StringComparison.OrdinalIgnoreCase))
                        Tambah("Info", $"{tempat}: rincian \"{r.Uraian}\" memakai {r.SumberDana}, berbeda dengan sumber dana paket ({p.SumberDana}).");
                }
            }
        }
        foreach (var r in d.Pendapatan) CekRincian(r, "Pendapatan", "4", Tambah);
        foreach (var r in d.PenerimaanPembiayaan) CekRincian(r, "Penerimaan pembiayaan", "6.1", Tambah);
        foreach (var r in d.PengeluaranPembiayaan) CekRincian(r, "Pengeluaran pembiayaan", "6.2", Tambah);

        // ---- aturan batas ----
        var hasilAturan = new List<HasilAturan>();
        foreach (var a in refr.Aturan.Where(a => a.Aktif))
        {
            decimal nilai = belanjaRows
                .Where(x => Batas.Cocok(x.K.KodeSubBidang, a.AwalanSubBidang))
                .Where(x => Batas.Cocok(x.R.KodeRekening, a.AwalanRekening))
                .Where(x => a.SumberDana == "" || string.Equals(x.Sd, a.SumberDana, StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.R.Jumlah);
            bool pakaiPagu = a.Dasar == "Pagu Sumber Dana" && a.SumberDana != "";
            decimal dasar = pakaiPagu ? pagu.GetValueOrDefault(a.SumberDana) : belanja;
            string namaDasar = pakaiPagu ? $"Pagu {a.SumberDana}" : "Total belanja";
            decimal persen = dasar == 0 ? 0 : Math.Round(nilai / dasar * 100, 2);
            bool ok = dasar == 0 || (a.Jenis == "Minimal" ? persen >= a.Persen : persen <= a.Persen);
            var batasTeks = $"{(a.Jenis == "Minimal" ? "min." : "maks.")} {a.Persen.ToString("0.##", Budaya.Id)}%";
            hasilAturan.Add(new HasilAturan
            {
                Nama = a.Nama, Batas = batasTeks, Nilai = nilai, Dasar = dasar, NamaDasar = namaDasar,
                Persen = persen, Terpenuhi = ok
            });
            if (!ok)
            {
                // Besar penyesuaian agar batas terpenuhi. Bila dasarnya total belanja, mengubah nilai ikut mengubah dasar.
                var p = a.Persen / 100m;
                decimal ubah = a.Jenis == "Minimal"
                    ? (pakaiPagu ? dasar * p - nilai : (p >= 1 ? 0 : (p * belanja - nilai) / (1 - p)))
                    : (pakaiPagu ? nilai - dasar * p : (p >= 1 ? 0 : (nilai - p * belanja) / (1 - p)));
                ubah = Math.Ceiling(Math.Max(0, ubah) / 1000) * 1000;
                var lingkup = string.Join(", ", new[]
                {
                    a.AwalanSubBidang != "" ? $"sub bidang {a.AwalanSubBidang}" : "",
                    a.AwalanRekening != "" ? $"rekening {a.AwalanRekening}" : "",
                    a.SumberDana != "" ? $"sumber dana {a.SumberDana}" : ""
                }.Where(x => x != ""));
                var arah = a.Jenis == "Minimal" ? "Tambah" : "Kurangi";
                Salah($"Aturan \"{a.Nama}\": {persen.ToString("0.##", Budaya.Id)}% dari {namaDasar.ToLowerInvariant()} ({batasTeks}).",
                    $"Nilai saat ini {Rp(nilai)} dari {namaDasar.ToLowerInvariant()} {Rp(dasar)}. {arah} belanja {(lingkup == "" ? "yang termasuk aturan ini" : lingkup)} kira-kira {Rp(ubah)} agar {batasTeks}. " +
                    "Jika aturan ini tidak berlaku tahun ini atau persennya berbeda, ubah/nonaktifkan di Parameter › Aturan Batas Belanja.",
                    a.AwalanSubBidang != "" ? "cari:" + a.AwalanSubBidang + "." : "aturan");
            }
        }

        // ---- regulasi (Permendes PDT 11/2026, PMK 82/2026) ----
        try { peringatan.AddRange(CekRegulasi.Periksa(d)); }
        catch (Exception ex) { Log.Error(ex, "Cek regulasi"); }

        return new HasilHitung
        {
            TotalPendapatan = pend,
            TotalBelanja = belanja,
            PenerimaanPembiayaan = terima,
            PengeluaranPembiayaan = keluar,
            JumlahKegiatan = d.Kegiatan.Count,
            PerSumberDana = perSd,
            PerBidang = perBidang,
            Aturan = hasilAturan,
            Peringatan = peringatan.OrderBy(p => p.Urutan).ToList()
        };
    }

    static void CekRincian(RincianAnggaran r, string tempat, string awalanRek, Action<string, string> tambah)
    {
        var u = string.IsNullOrWhiteSpace(r.Uraian) ? "(tanpa uraian)" : r.Uraian;
        if (string.IsNullOrWhiteSpace(r.KodeRekening))
            tambah("Perhatian", $"{tempat}: \"{u}\" belum dipilih kode rekeningnya.");
        else if (!Lookup.AdaRekening(r.KodeRekening))
            tambah("Perhatian", $"{tempat}: kode rekening {r.KodeRekening} untuk \"{u}\" tidak ada di referensi.");
        else if (r.KodeRekening.Split('.').Length != 4)
            tambah("Perhatian", $"{tempat}: kode {r.KodeRekening} bukan rekening rincian (harus 4 tingkat, mis. 5.2.1.01).");
        else if (!Batas.Cocok(r.KodeRekening, awalanRek))
            tambah("Perhatian", $"{tempat}: kode rekening {r.KodeRekening} untuk \"{u}\" bukan kelompok {awalanRek}.");
        if (r.Jumlah == 0)
            tambah("Perhatian", $"{tempat}: \"{u}\" bernilai Rp 0.");
        if (r.Uraian.Length > 50)
            tambah("Perhatian", $"{tempat}: uraian \"{u}\" lebih dari 50 karakter (batas isian Siskeudes).");
        if (!string.IsNullOrWhiteSpace(r.SumberDana) && !Lookup.AdaSumberDana(r.SumberDana))
            tambah("Perhatian", $"{tempat}: sumber dana {r.SumberDana} tidak ada di referensi.");
    }
}

public static class Budaya
{
    public static readonly System.Globalization.CultureInfo Id = System.Globalization.CultureInfo.GetCultureInfo("id-ID");
}
