namespace RancangAPBDes.Core;

/// <summary>Satu baris Semula – Menjadi – Bertambah/(Berkurang).</summary>
public class BarisSemulaMenjadi
{
    public string Uraian { get; init; } = "";
    public decimal Semula { get; init; }
    public decimal Menjadi { get; init; }
    public decimal Selisih => Menjadi - Semula;
    public bool Tebal { get; init; }
}

public class BarisSdPerubahan
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public decimal PaguSemula { get; init; }
    public decimal PaguMenjadi { get; init; }
    public decimal TambahPagu => PaguMenjadi - PaguSemula;
    public decimal BelanjaSemula { get; init; }
    public decimal BelanjaMenjadi { get; init; }
    public decimal TambahBelanja => BelanjaMenjadi - BelanjaSemula;
    public decimal SisaMenjadi => PaguMenjadi - BelanjaMenjadi;
    public bool Kurang => SisaMenjadi < 0;
}

public class KegiatanBerubah
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    /// <summary>Baru, Dihapus, Bertambah, Berkurang, atau Bergeser (nilai sama, rincian berubah).</summary>
    public string Status { get; init; } = "";
    public decimal Semula { get; init; }
    public decimal Menjadi { get; init; }
    public decimal Selisih => Menjadi - Semula;
    /// <summary>Kode rekening belanja yang baru muncul di kegiatan ini.</summary>
    public string RekeningBaru { get; init; } = "";
}

public class HasilPerubahan
{
    public List<BarisSemulaMenjadi> Ringkas { get; init; } = new();
    public List<BarisSdPerubahan> SumberDana { get; init; } = new();
    public List<KegiatanBerubah> Kegiatan { get; init; } = new();
    public decimal BelanjaBertambah { get; init; }
    public decimal BelanjaBerkurang { get; init; }
    public decimal SelisihPendapatan { get; init; }
    public decimal SelisihPembiayaan { get; init; }
    public decimal SisaMenjadi { get; init; }

    /// <summary>Penjelasan singkat dari mana tambahan belanja dibiayai.</summary>
    public string Penjelasan
    {
        get
        {
            if (Kegiatan.Count == 0 && SelisihPendapatan == 0 && SelisihPembiayaan == 0) return "Belum ada perubahan dibanding APBDes Semula.";
            var bagian = new List<string>();
            if (BelanjaBertambah > 0) bagian.Add($"Belanja bertambah {Kalkulasi.Rp(BelanjaBertambah)}");
            if (BelanjaBerkurang > 0) bagian.Add($"belanja berkurang {Kalkulasi.Rp(BelanjaBerkurang)}");
            if (SelisihPendapatan != 0) bagian.Add($"pendapatan {(SelisihPendapatan > 0 ? "bertambah" : "berkurang")} {Kalkulasi.Rp(Math.Abs(SelisihPendapatan))}");
            if (SelisihPembiayaan != 0) bagian.Add($"pembiayaan netto {(SelisihPembiayaan > 0 ? "bertambah" : "berkurang")} {Kalkulasi.Rp(Math.Abs(SelisihPembiayaan))}");
            var kalimat = string.Join(", ", bagian) + ".";
            kalimat = char.ToUpper(kalimat[0]) + kalimat[1..];
            kalimat += SisaMenjadi < 0
                ? $" HASIL: KEKURANGAN DANA {Kalkulasi.Rp(-SisaMenjadi)} — kurangi belanja lain atau tambah pendapatan/pembiayaan."
                : SisaMenjadi == 0 ? " Hasil: APBDes Perubahan seimbang." : $" Hasil: masih ada dana belum dialokasikan {Kalkulasi.Rp(SisaMenjadi)}.";
            return kalimat;
        }
    }
}

/// <summary>Perhitungan Perubahan APBDes (Semula – Menjadi) di tengah tahun anggaran.</summary>
public static class PerubahanApbdes
{
    public static HasilPerubahan Hitung(DataSkenario semula, DataSkenario menjadi, Referensi refr)
    {
        var a = Kalkulasi.Hitung(semula, refr);
        var b = Kalkulasi.Hitung(menjadi, refr);

        var ringkas = new List<BarisSemulaMenjadi>
        {
            new() { Uraian = "Pendapatan", Semula = a.TotalPendapatan, Menjadi = b.TotalPendapatan },
            new() { Uraian = "Belanja", Semula = a.TotalBelanja, Menjadi = b.TotalBelanja },
            new() { Uraian = "Surplus / (Defisit)", Semula = a.Surplus, Menjadi = b.Surplus, Tebal = true },
            new() { Uraian = "Penerimaan Pembiayaan", Semula = a.PenerimaanPembiayaan, Menjadi = b.PenerimaanPembiayaan },
            new() { Uraian = "Pengeluaran Pembiayaan", Semula = a.PengeluaranPembiayaan, Menjadi = b.PengeluaranPembiayaan },
            new() { Uraian = "Pembiayaan Netto", Semula = a.PembiayaanNetto, Menjadi = b.PembiayaanNetto, Tebal = true },
            new() { Uraian = "Sisa Lebih / (Kurang) Tahun Berjalan", Semula = a.SisaAnggaran, Menjadi = b.SisaAnggaran, Tebal = true },
        };

        var sd = a.PerSumberDana.Select(x => x.Kode).Union(b.PerSumberDana.Select(x => x.Kode)).Distinct().OrderBy(k => k).Select(k =>
        {
            var xa = a.PerSumberDana.FirstOrDefault(x => x.Kode == k);
            var xb = b.PerSumberDana.FirstOrDefault(x => x.Kode == k);
            return new BarisSdPerubahan
            {
                Kode = k, Nama = (xb ?? xa)!.Nama,
                PaguSemula = xa?.Pagu ?? 0, PaguMenjadi = xb?.Pagu ?? 0,
                BelanjaSemula = xa?.Dipakai ?? 0, BelanjaMenjadi = xb?.Dipakai ?? 0,
            };
        }).Where(x => x.PaguSemula != 0 || x.PaguMenjadi != 0 || x.BelanjaSemula != 0 || x.BelanjaMenjadi != 0).ToList();

        static string Sidik(Kegiatan k) => string.Join("|", k.Paket.SelectMany(p => p.Rincian)
            .Select(r => $"{r.KodeRekening}:{r.Uraian}:{r.Volume}:{r.HargaSatuan}:{r.SumberDana}").OrderBy(s => s, StringComparer.Ordinal));

        var keg = new List<KegiatanBerubah>();
        foreach (var kode in semula.Kegiatan.Select(k => k.Kode).Union(menjadi.Kegiatan.Select(k => k.Kode)).Distinct().OrderBy(k => k, KodeComparer.Instance))
        {
            var ka = semula.Kegiatan.FirstOrDefault(k => k.Kode == kode);
            var kb = menjadi.Kegiatan.FirstOrDefault(k => k.Kode == kode);
            var va = ka?.Total ?? 0; var vb = kb?.Total ?? 0;
            string status = ka == null ? "Baru" : kb == null ? "Dihapus" : vb > va ? "Bertambah" : vb < va ? "Berkurang" : Sidik(ka) != Sidik(kb) ? "Bergeser" : "";
            if (status == "") continue;
            var rekA = ka?.Paket.SelectMany(p => p.Rincian).Select(r => r.KodeRekening).ToHashSet() ?? new();
            var rekBaru = kb?.Paket.SelectMany(p => p.Rincian).Select(r => r.KodeRekening).Where(r => !rekA.Contains(r)).Distinct()
                .OrderBy(r => r, KodeComparer.Instance).ToList() ?? new();
            keg.Add(new KegiatanBerubah
            {
                Kode = kode, Nama = (kb ?? ka)!.Nama, Status = status, Semula = va, Menjadi = vb,
                RekeningBaru = status == "Baru" ? "" : string.Join(", ", rekBaru),
            });
        }

        return new HasilPerubahan
        {
            Ringkas = ringkas,
            SumberDana = sd,
            Kegiatan = keg,
            BelanjaBertambah = keg.Where(k => k.Selisih > 0).Sum(k => k.Selisih),
            BelanjaBerkurang = -keg.Where(k => k.Selisih < 0).Sum(k => k.Selisih),
            SelisihPendapatan = b.TotalPendapatan - a.TotalPendapatan,
            SelisihPembiayaan = b.PembiayaanNetto - a.PembiayaanNetto,
            SisaMenjadi = b.SisaAnggaran,
        };
    }

    /// <summary>Data awal Perubahan APBDes: salinan lengkap Semula, ditautkan ke Semula; nomor Perdes dikosongkan.</summary>
    public static DataSkenario BuatDari(DataSkenario semula, string semulaId)
    {
        var d = AppState.SalinDalam(semula);
        using (ChangeTracker.Suspend())
        {
            d.SemulaId = semulaId;
            d.NomorPerdes = d.TanggalPerdes = d.NomorPerkades = d.TanggalPerkades = "";
        }
        return d;
    }
}
