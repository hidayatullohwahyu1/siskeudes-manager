namespace RancangAPBDes.Core;

/// <summary>Kegiatan yang dipegang seorang Pelaksana Kegiatan Anggaran (PKA).</summary>
public static class KegiatanPelaksana
{
    public const string BelumDiisi = "(belum diisi)";

    static string Norm(string? s) => (s ?? "").Trim();

    public static bool Cocok(Kegiatan k, string pelaksana) =>
        pelaksana == BelumDiisi ? Norm(k.Pelaksana) == "" : string.Equals(Norm(k.Pelaksana), Norm(pelaksana), StringComparison.OrdinalIgnoreCase);

    public static List<Kegiatan> Daftar(DataSkenario d, string pelaksana) =>
        d.Kegiatan.Where(k => Cocok(k, pelaksana)).OrderBy(k => k.Kode, KodeComparer.Instance).ToList();

    /// <summary>Nama pelaksana: daftar Pelaksana Kegiatan, lalu nama lain yang dipakai di kegiatan, lalu "(belum diisi)" bila ada.</summary>
    public static List<string> SemuaNama(DataSkenario d, DataDesa desa)
    {
        var nama = desa.Perangkat.Select(p => Norm(p.Nama)).Where(x => x != "").ToList();
        foreach (var x in d.Kegiatan.Select(k => Norm(k.Pelaksana)).Where(x => x != "").OrderBy(x => x))
            if (!nama.Contains(x, StringComparer.OrdinalIgnoreCase)) nama.Add(x);
        if (d.Kegiatan.Any(k => Norm(k.Pelaksana) == "")) nama.Add(BelumDiisi);
        return nama;
    }

    /// <summary>Isi kolom ringkasan (jumlah kegiatan & pagu) pada daftar Pelaksana Kegiatan.</summary>
    public static void IsiRingkasan(DataDesa desa, DataSkenario? d)
    {
        foreach (var p in desa.Perangkat)
        {
            var list = d == null ? new List<Kegiatan>() : Daftar(d, p.Nama);
            p.JumlahKegiatan = list.Count;
            p.Pagu = list.Sum(k => k.Total);
        }
    }
}
