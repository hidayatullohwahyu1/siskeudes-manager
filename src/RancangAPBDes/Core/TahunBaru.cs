namespace RancangAPBDes.Core;

/// <summary>
/// Menyusun APBDes tahun baru dari skenario yang sudah ada: hanya kode rekening yang dipilih (pendapatan, belanja per
/// kegiatan, pembiayaan) yang dibawa. Anggaran Kas, nomor Perdes, dan catatan tidak dibawa karena berlaku per tahun.
/// </summary>
public static class TahunBaru
{
    public sealed class Pilihan
    {
        /// <summary>Kode rekening pendapatan / penerimaan / pengeluaran pembiayaan yang dibawa.</summary>
        public HashSet<string> Pendapatan { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> PenerimaanPembiayaan { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> PengeluaranPembiayaan { get; } = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Kode kegiatan → kode rekening belanja yang dibawa dari kegiatan itu.</summary>
        public Dictionary<string, HashSet<string>> Belanja { get; } = new();
        /// <summary>true: volume & harga ikut dibawa. false: hanya kode & uraian; volume diisi 0, harga satuan tetap sebagai acuan.</summary>
        public bool BawaNilai { get; set; } = true;

        public void PilihBelanja(string kodeKegiatan, string rekening)
        {
            if (!Belanja.TryGetValue(kodeKegiatan, out var s)) Belanja[kodeKegiatan] = s = new(StringComparer.OrdinalIgnoreCase);
            s.Add(rekening);
        }

        /// <summary>Pilih semua yang ada di skenario sumber.</summary>
        public static Pilihan Semua(DataSkenario d)
        {
            var p = new Pilihan();
            foreach (var r in d.Pendapatan) p.Pendapatan.Add(r.KodeRekening);
            foreach (var r in d.PenerimaanPembiayaan) p.PenerimaanPembiayaan.Add(r.KodeRekening);
            foreach (var r in d.PengeluaranPembiayaan) p.PengeluaranPembiayaan.Add(r.KodeRekening);
            foreach (var k in d.Kegiatan)
            {
                if (!p.Belanja.ContainsKey(k.Kode)) p.Belanja[k.Kode] = new(StringComparer.OrdinalIgnoreCase);
                foreach (var r in k.Paket.SelectMany(x => x.Rincian)) p.PilihBelanja(k.Kode, r.KodeRekening);
            }
            return p;
        }
    }

    public static DataSkenario Buat(DataSkenario sumber, Pilihan p)
    {
        using var _ = ChangeTracker.Suspend();
        var hasil = new DataSkenario();
        RincianAnggaran Salin(RincianAnggaran r)
        {
            var b = r.Salin();
            if (!p.BawaNilai) b.Volume = 0;
            return b;
        }
        foreach (var r in sumber.Pendapatan.Where(r => p.Pendapatan.Contains(r.KodeRekening))) hasil.Pendapatan.Add(Salin(r));
        foreach (var r in sumber.PenerimaanPembiayaan.Where(r => p.PenerimaanPembiayaan.Contains(r.KodeRekening))) hasil.PenerimaanPembiayaan.Add(Salin(r));
        foreach (var r in sumber.PengeluaranPembiayaan.Where(r => p.PengeluaranPembiayaan.Contains(r.KodeRekening))) hasil.PengeluaranPembiayaan.Add(Salin(r));

        foreach (var k in sumber.Kegiatan)
        {
            if (!p.Belanja.TryGetValue(k.Kode, out var rek)) continue;
            var baru = k.Salin();
            baru.Paket.Clear();
            foreach (var pk in k.Paket)
            {
                var pb = pk.Salin();
                pb.Rincian.Clear();
                foreach (var r in pk.Rincian.Where(r => rek.Contains(r.KodeRekening))) pb.Rincian.Add(Salin(r));
                // Paket tanpa rincian terpilih tidak dibawa, kecuali memang paket kosong.
                if (pb.Rincian.Count > 0 || pk.Rincian.Count == 0) baru.Paket.Add(pb);
            }
            hasil.Kegiatan.Add(baru);
        }
        foreach (var b in sumber.BidangDipakai) hasil.BidangDipakai.Add(b);
        foreach (var s in sumber.SubBidangDipakai) hasil.SubBidangDipakai.Add(s);
        return hasil;
    }
}
