namespace RancangAPBDes.Core;

/// <summary>Satu keadaan skenario dalam riwayat (seperti panel History Photoshop).</summary>
public sealed class Langkah
{
    public string Json { get; init; } = "";
    public string Keterangan { get; init; } = "";
    public DateTime Waktu { get; init; } = DateTime.Now;
    public string Ringkas { get; init; } = "";
}

/// <summary>Baris tampilan panel Sejarah.</summary>
public sealed class BarisRiwayat
{
    /// <summary>Posisi relatif terhadap keadaan sekarang: negatif = mundur (Batalkan), positif = maju (Ulangi), 0 = sekarang.</summary>
    public int Posisi { get; init; }
    public string Keterangan { get; init; } = "";
    public string Jam { get; init; } = "";
    public string Ringkas { get; init; } = "";
    public bool Sekarang => Posisi == 0;
    public bool DiBatalkan => Posisi > 0;
    public string Penanda => Posisi == 0 ? "▶" : Posisi > 0 ? "↷" : "";
}

/// <summary>Membuat keterangan singkat "apa yang berubah" antara dua keadaan skenario.</summary>
public static class Riwayat
{
    public const int Tampil = 10;

    static string P(string s, int n = 45) { s = (s ?? "").Trim(); return s.Length > n ? s[..n] + "…" : s; }
    static string N(decimal v) => v.ToString("#,##0.##", Budaya.Id);

    public static string Ringkasan(DataSkenario d) =>
        $"Pendapatan {Kalkulasi.Ringkas(d.Pendapatan.Sum(r => r.Jumlah))} · Belanja {Kalkulasi.Ringkas(d.Kegiatan.Sum(k => k.Total))}";

    public static string Ringkasan(string json)
    {
        try { return AppState.Deserialize<DataSkenario>(json) is { } d ? Ringkasan(d) : ""; }
        catch { return ""; }
    }

    public static string Bandingkan(string lamaJson, string baruJson)
    {
        DataSkenario? a, b;
        try { a = AppState.Deserialize<DataSkenario>(lamaJson); b = AppState.Deserialize<DataSkenario>(baruJson); }
        catch { return "Perubahan data"; }
        if (a == null || b == null) return "Perubahan data";
        var daftar = new List<string>();

        // Kegiatan
        var ka = a.Kegiatan.ToDictionary(k => k.Id);
        var kb = b.Kegiatan.ToDictionary(k => k.Id);
        foreach (var k in b.Kegiatan.Where(k => !ka.ContainsKey(k.Id))) daftar.Add($"Tambah kegiatan {k.Kode} {P(k.Nama, 35)}");
        var hapus = a.Kegiatan.Where(k => !kb.ContainsKey(k.Id)).ToList();
        if (hapus.Count == 1) daftar.Add($"Hapus kegiatan {hapus[0].Kode} {P(hapus[0].Nama, 35)}");
        else if (hapus.Count > 1) daftar.Add($"Hapus {hapus.Count} kegiatan ({string.Join(", ", hapus.Take(4).Select(k => k.Kode))}{(hapus.Count > 4 ? ", …" : "")})");
        foreach (var k in b.Kegiatan.Where(k => ka.ContainsKey(k.Id)))
        {
            var o = ka[k.Id];
            if (o.Kode != k.Kode) daftar.Add($"Ubah kode kegiatan {o.Kode} → {k.Kode}");
            else if (o.Nama != k.Nama || o.Pelaksana != k.Pelaksana || o.Waktu != k.Waktu || o.Lokasi != k.Lokasi || o.Keluaran != k.Keluaran
                     || o.VolumeKeluaran != k.VolumeKeluaran || o.SatuanKeluaran != k.SatuanKeluaran || o.Catatan != k.Catatan)
                daftar.Add($"Ubah data kegiatan {k.Kode}");
            var pa = o.Paket.ToDictionary(p => p.Id);
            var pb = k.Paket.ToDictionary(p => p.Id);
            foreach (var p in k.Paket.Where(p => !pa.ContainsKey(p.Id))) daftar.Add($"Tambah paket \"{P(p.Nama, 30)}\" di {k.Kode}");
            foreach (var p in o.Paket.Where(p => !pb.ContainsKey(p.Id))) daftar.Add($"Hapus paket \"{P(p.Nama, 30)}\" di {k.Kode}");
            foreach (var p in k.Paket.Where(p => pa.ContainsKey(p.Id)))
            {
                var q = pa[p.Id];
                if (q.Nama != p.Nama || q.SumberDana != p.SumberDana || q.Pola != p.Pola || q.Sifat != p.Sifat || q.Pktd != p.Pktd
                    || q.TargetOutput != p.TargetOutput || q.Satuan != p.Satuan || q.Lokasi != p.Lokasi || q.UraianOutput != p.UraianOutput)
                    daftar.Add($"Ubah paket \"{P(p.Nama, 30)}\" di {k.Kode}");
                Rinci(q.Rincian, p.Rincian, $"di {k.Kode}", daftar);
            }
        }
        if (a.Kegiatan.Count == b.Kegiatan.Count && !daftar.Any() && !a.Kegiatan.Select(k => k.Id).SequenceEqual(b.Kegiatan.Select(k => k.Id)))
            daftar.Add("Ubah urutan kegiatan");

        Rinci(a.Pendapatan, b.Pendapatan, "pendapatan", daftar);
        Rinci(a.PenerimaanPembiayaan, b.PenerimaanPembiayaan, "penerimaan pembiayaan", daftar);
        Rinci(a.PengeluaranPembiayaan, b.PengeluaranPembiayaan, "pengeluaran pembiayaan", daftar);

        if (AppState.Serialize(a.AnggaranKas) != AppState.Serialize(b.AnggaranKas) && !daftar.Any(x => x.StartsWith("Hapus kegiatan") || x.StartsWith("Hapus ")))
            daftar.Add("Ubah Anggaran Kas Desa");
        if (a.NomorPerdes != b.NomorPerdes || a.TanggalPerdes != b.TanggalPerdes || a.NomorPerkades != b.NomorPerkades || a.TanggalPerkades != b.TanggalPerkades)
            daftar.Add("Ubah Peraturan APBDes");
        if (a.Catatan != b.Catatan) daftar.Add("Ubah catatan musyawarah");
        if (a.SemulaId != b.SemulaId) daftar.Add(b.SemulaId == "" ? "Hapus tautan APBDes Semula" : "Tautkan ke APBDes Semula");
        if (!a.BidangDipakai.SequenceEqual(b.BidangDipakai)) daftar.Add("Ubah daftar bidang");
        if (!a.SubBidangDipakai.SequenceEqual(b.SubBidangDipakai)) daftar.Add("Ubah daftar sub bidang");

        if (daftar.Count == 0) return "Perubahan data";
        return daftar.Count == 1 ? daftar[0] : $"{daftar[0]} (+{daftar.Count - 1} perubahan lain)";
    }

    static void Rinci(IEnumerable<RincianAnggaran> lama, IEnumerable<RincianAnggaran> baru, string tempat, List<string> daftar)
    {
        var a = lama.ToDictionary(r => r.Id);
        var b = baru.ToDictionary(r => r.Id);
        var tambah = baru.Where(r => !a.ContainsKey(r.Id)).ToList();
        var hapus = lama.Where(r => !b.ContainsKey(r.Id)).ToList();
        if (tambah.Count == 1) daftar.Add($"Tambah rincian \"{P(tambah[0].Uraian, 30)}\" {Kalkulasi.Rp(tambah[0].Jumlah)} {tempat}");
        else if (tambah.Count > 1) daftar.Add($"Tambah {tambah.Count} rincian {tempat}");
        if (hapus.Count == 1) daftar.Add($"Hapus rincian \"{P(hapus[0].Uraian, 30)}\" {tempat}");
        else if (hapus.Count > 1) daftar.Add($"Hapus {hapus.Count} rincian {tempat}");
        foreach (var r in baru.Where(r => a.ContainsKey(r.Id)))
        {
            var o = a[r.Id];
            var ubah = new List<string>();
            if (o.KodeRekening != r.KodeRekening) ubah.Add($"rekening {o.KodeRekening} → {r.KodeRekening}");
            if (o.Volume != r.Volume) ubah.Add($"volume {N(o.Volume)} → {N(r.Volume)}");
            if (o.HargaSatuan != r.HargaSatuan) ubah.Add($"harga {N(o.HargaSatuan)} → {N(r.HargaSatuan)}");
            if (o.SumberDana != r.SumberDana) ubah.Add($"sumber dana {(o.SumberDana == "" ? "-" : o.SumberDana)} → {(r.SumberDana == "" ? "-" : r.SumberDana)}");
            if (o.Satuan != r.Satuan) ubah.Add($"satuan {o.Satuan} → {r.Satuan}");
            if (o.Uraian != r.Uraian) ubah.Add("uraian");
            if (o.Keterangan != r.Keterangan) ubah.Add("keterangan");
            if (ubah.Count > 0) daftar.Add($"Ubah rincian \"{P(r.Uraian, 30)}\" {tempat}: {string.Join(", ", ubah)}");
        }
    }
}
