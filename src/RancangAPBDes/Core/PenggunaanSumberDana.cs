namespace RancangAPBDes.Core;

/// <summary>Satu baris asal dana atau penggunaan dana untuk satu sumber dana.</summary>
public class BarisPenggunaanSd
{
    /// <summary>"Pendapatan", "Penerimaan Pembiayaan", "Belanja", atau "Pengeluaran Pembiayaan".</summary>
    public string Kelompok { get; init; } = "";
    public string KodeKegiatan { get; init; } = "";
    public string NamaKegiatan { get; init; } = "";
    public string Paket { get; init; } = "";
    public string KodeRekening { get; init; } = "";
    public string NamaRekening { get; init; } = "";
    public string Uraian { get; init; } = "";
    public decimal Volume { get; init; }
    public string Satuan { get; init; } = "";
    public decimal HargaSatuan { get; init; }
    public decimal Jumlah { get; init; }
    public string SumberDana { get; init; } = "";
    public string VolumeSatuan => $"{Volume.ToString("#,##0.##", Budaya.Id)} {Satuan}".Trim();
    public string Tempat => KodeKegiatan != "" ? $"{KodeKegiatan} {NamaKegiatan}" : Kelompok;
}

/// <summary>Ringkasan per kegiatan untuk satu sumber dana.</summary>
public class BarisKegiatanSd
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public decimal Jumlah { get; init; }
    public decimal PaguKegiatan { get; init; }
    public decimal PersenDariKegiatan => PaguKegiatan == 0 ? 0 : Math.Round(Jumlah / PaguKegiatan * 100, 1);
    public decimal PersenDariSd { get; init; }
}

public class HasilPenggunaanSd
{
    public string Kode { get; init; } = "";
    public string Nama { get; init; } = "";
    public List<BarisPenggunaanSd> Asal { get; init; } = new();
    public List<BarisPenggunaanSd> Penggunaan { get; init; } = new();
    public List<BarisKegiatanSd> PerKegiatan { get; init; } = new();
    public decimal Pagu => Asal.Sum(x => x.Jumlah);
    public decimal Dipakai => Penggunaan.Sum(x => x.Jumlah);
    public decimal Sisa => Pagu - Dipakai;
}

/// <summary>Dari mana sebuah sumber dana berasal (pendapatan/penerimaan pembiayaan) dan dipakai untuk apa saja.</summary>
public static class PenggunaanSumberDana
{
    static bool Sama(string a, string b) => string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    public static HasilPenggunaanSd Hitung(DataSkenario d, string kodeSd)
    {
        var asal = new List<BarisPenggunaanSd>();
        void Rek(string kelompok, IEnumerable<RincianAnggaran> daftar, List<BarisPenggunaanSd> ke)
        {
            foreach (var r in daftar.Where(r => Sama(r.SumberDana, kodeSd) && r.Jumlah != 0).OrderBy(r => r.KodeRekening, KodeComparer.Instance))
                ke.Add(Baris(kelompok, null, null, r));
        }
        Rek("Pendapatan", d.Pendapatan, asal);
        Rek("Penerimaan Pembiayaan", d.PenerimaanPembiayaan, asal);

        var pakai = new List<BarisPenggunaanSd>();
        foreach (var (k, p, r, sd) in Kalkulasi.RincianBelanja(d)
                     .Where(x => Sama(x.Sd, kodeSd) && x.R.Jumlah != 0)
                     .OrderBy(x => x.K.Kode, KodeComparer.Instance).ThenBy(x => x.R.KodeRekening, KodeComparer.Instance))
            pakai.Add(Baris("Belanja", k, p, r));
        Rek("Pengeluaran Pembiayaan", d.PengeluaranPembiayaan, pakai);

        var total = pakai.Sum(x => x.Jumlah);
        var perKeg = pakai.Where(x => x.KodeKegiatan != "").GroupBy(x => x.KodeKegiatan)
            .Select(g => new BarisKegiatanSd
            {
                Kode = g.Key, Nama = g.First().NamaKegiatan, Jumlah = g.Sum(x => x.Jumlah),
                PaguKegiatan = d.Kegiatan.FirstOrDefault(k => k.Kode == g.Key)?.Total ?? 0,
                PersenDariSd = total == 0 ? 0 : Math.Round(g.Sum(x => x.Jumlah) / total * 100, 1)
            })
            .OrderBy(x => x.Kode, KodeComparer.Instance).ToList();
        var pk = pakai.Where(x => x.Kelompok == "Pengeluaran Pembiayaan").Sum(x => x.Jumlah);
        if (pk != 0) perKeg.Add(new BarisKegiatanSd { Kode = "6.2", Nama = "Pengeluaran Pembiayaan", Jumlah = pk, PaguKegiatan = pk, PersenDariSd = total == 0 ? 0 : Math.Round(pk / total * 100, 1) });

        return new HasilPenggunaanSd
        {
            Kode = kodeSd, Nama = string.IsNullOrWhiteSpace(kodeSd) ? "Sumber dana belum dipilih" : Lookup.NamaSumberDana(kodeSd),
            Asal = asal, Penggunaan = pakai, PerKegiatan = perKeg
        };
    }

    static BarisPenggunaanSd Baris(string kelompok, Kegiatan? k, Paket? p, RincianAnggaran r) => new()
    {
        Kelompok = kelompok,
        KodeKegiatan = k?.Kode ?? "", NamaKegiatan = k?.Nama ?? "", Paket = p?.Nama ?? "",
        KodeRekening = r.KodeRekening, NamaRekening = Lookup.NamaRekening(r.KodeRekening),
        Uraian = r.Uraian, Volume = r.Volume, Satuan = r.Satuan, HargaSatuan = r.HargaSatuan, Jumlah = r.Jumlah,
        SumberDana = !string.IsNullOrWhiteSpace(r.SumberDana) ? r.SumberDana : p?.SumberDana ?? ""
    };

    /// <summary>
    /// Pemakaian sebuah kode rekening (beserta turunannya, mis. 5.2.1 mencakup 5.2.1.01, 5.2.1.06, …) di skenario:
    /// rincian belanja per kegiatan/paket, serta rincian pendapatan dan pembiayaan.
    /// </summary>
    public static List<BarisPenggunaanSd> PemakaianRekening(DataSkenario d, string kode)
    {
        kode = Batas.Kode(kode);
        var hasil = new List<BarisPenggunaanSd>();
        foreach (var r in d.Pendapatan.Where(r => Batas.Cocok(r.KodeRekening, kode))) hasil.Add(Baris("Pendapatan", null, null, r));
        foreach (var (k, p, r, _) in Kalkulasi.RincianBelanja(d).Where(x => Batas.Cocok(x.R.KodeRekening, kode))
                     .OrderBy(x => x.K.Kode, KodeComparer.Instance).ThenBy(x => x.R.KodeRekening, KodeComparer.Instance))
            hasil.Add(Baris("Belanja", k, p, r));
        foreach (var r in d.PenerimaanPembiayaan.Where(r => Batas.Cocok(r.KodeRekening, kode))) hasil.Add(Baris("Penerimaan Pembiayaan", null, null, r));
        foreach (var r in d.PengeluaranPembiayaan.Where(r => Batas.Cocok(r.KodeRekening, kode))) hasil.Add(Baris("Pengeluaran Pembiayaan", null, null, r));
        return hasil;
    }

    /// <summary>Semua kode sumber dana yang dipakai di skenario (urut seperti referensi).</summary>
    public static List<string> DaftarKode(DataSkenario d, Referensi refr)
    {
        var dipakai = d.Pendapatan.Concat(d.PenerimaanPembiayaan).Concat(d.PengeluaranPembiayaan).Select(r => r.SumberDana)
            .Concat(Kalkulasi.RincianBelanja(d).Select(x => x.Sd))
            .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();
        var urut = refr.SumberDana.Select(s => s.Kode.ToUpperInvariant()).ToList();
        return dipakai.OrderBy(k => urut.IndexOf(k) is var i && i >= 0 ? i : 999).ThenBy(k => k).ToList();
    }
}
