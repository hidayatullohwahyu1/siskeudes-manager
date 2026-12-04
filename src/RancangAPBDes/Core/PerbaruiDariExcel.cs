namespace RancangAPBDes.Core;

/// <summary>
/// Memperbarui skenario aktif dari Excel hasil ekspor (APP APBDes / format Siskeudes) yang sudah diedit.
/// Yang diambil dari Excel: kegiatan (nama, waktu, keluaran, pelaksana), paket (nama), seluruh rincian RAB
/// (kode rekening, uraian, volume, satuan, harga, sumber dana), serta pendapatan & pembiayaan bila ada di file.
/// Yang dipertahankan dari aplikasi: lokasi, pola/sifat/PKTD/target paket, catatan, Anggaran Kas, Perdes, tautan Semula.
/// </summary>
public static class PerbaruiDariExcel
{
    public sealed class Hasil
    {
        public DataSkenario Data { get; init; } = new();
        public string Versi { get; init; } = "";
        public bool PendapatanDiperbarui { get; init; }
        public List<string> KegiatanDihapus { get; init; } = new();
        public List<string> KegiatanBaru { get; init; } = new();
    }

    /// <summary>Versi kolom yang dipakai: MENJADI bila ada (APP APBDes / format perubahan), selain itu Anggaran.</summary>
    /// <summary>
    /// Versi kolom yang dipakai: MENJADI bila ada. Pengecualian: bila kolom MENJADI sama persis dengan data aplikasi
    /// tetapi kolom SEMULA berbeda (pengguna mengedit kolom SEMULA pada ekspor APBDes murni), pakai SEMULA.
    /// </summary>
    public static string PilihVersi(ImporSiskeudes.Hasil h, DataSkenario? lama = null)
    {
        if (h.Versi.ContainsKey("Menjadi"))
        {
            if (lama != null && h.Versi.TryGetValue("Semula", out var s)
                && Sidik(h.Versi["Menjadi"]) == Sidik(lama) && Sidik(s) != Sidik(lama)) return "Semula";
            return "Menjadi";
        }
        return h.Versi.ContainsKey("Anggaran") ? "Anggaran" : h.Versi.Keys.FirstOrDefault() ?? "";
    }

    /// <summary>Sidik isi anggaran (rincian belanja, pendapatan, pembiayaan) untuk membandingkan dua data.</summary>
    static string Sidik(DataSkenario d) => string.Join("|",
        d.Kegiatan.OrderBy(k => k.Kode, KodeComparer.Instance).SelectMany(k => k.Paket.SelectMany(p => p.Rincian)
            .Select(r => $"{k.Kode}:{r.KodeRekening}:{r.Uraian.Trim()}:{r.Volume:0.####}:{r.HargaSatuan:0.##}"))
        .Concat(d.Pendapatan.Concat(d.PenerimaanPembiayaan).Concat(d.PengeluaranPembiayaan)
            .Select(r => $"{r.KodeRekening}:{r.Uraian.Trim()}:{r.Volume:0.####}:{r.HargaSatuan:0.##}")));

    public static Hasil Gabung(DataSkenario lama, ImporSiskeudes.Hasil impor, string lokasiBawaan)
    {
        var versi = PilihVersi(impor, lama);
        if (versi == "" || !impor.Versi.TryGetValue(versi, out var x)) throw new InvalidOperationException("Tidak ada data anggaran yang dikenali di file Excel.");
        var baru = AppState.SalinDalam(lama);
        var dihapus = new List<string>();
        var ditambah = new List<string>();

        using (ChangeTracker.Suspend())
        {
            // ---- kegiatan ----
            var kodeImpor = x.Kegiatan.Select(k => k.Kode).ToHashSet();
            foreach (var k in baru.Kegiatan.Where(k => !kodeImpor.Contains(k.Kode)).ToList())
            {
                dihapus.Add($"{k.Kode} {k.Nama}");
                baru.Kegiatan.Remove(k);
            }
            foreach (var ki in x.Kegiatan)
            {
                var k = baru.Kegiatan.FirstOrDefault(e => e.Kode == ki.Kode);
                if (k == null)
                {
                    if (string.IsNullOrWhiteSpace(ki.Lokasi)) ki.Lokasi = lokasiBawaan;
                    foreach (var p in ki.Paket) if (string.IsNullOrWhiteSpace(p.Lokasi)) p.Lokasi = ki.Lokasi;
                    baru.Kegiatan.Add(ki);
                    ditambah.Add($"{ki.Kode} {ki.Nama}");
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(ki.Nama)) k.Nama = ki.Nama;
                if (!string.IsNullOrWhiteSpace(ki.Waktu)) k.Waktu = ki.Waktu;
                if (!string.IsNullOrWhiteSpace(ki.Keluaran)) k.Keluaran = ki.Keluaran;
                if (!string.IsNullOrWhiteSpace(ki.Pelaksana)) k.Pelaksana = ki.Pelaksana;
                // Paket dipasangkan menurut urutan (No.ID 01, 02, …): identitas paket di aplikasi tetap.
                for (int i = 0; i < ki.Paket.Count; i++)
                {
                    var pi = ki.Paket[i];
                    if (i < k.Paket.Count)
                    {
                        var p = k.Paket[i];
                        if (!string.IsNullOrWhiteSpace(pi.Nama)) p.Nama = pi.Nama;
                        p.Rincian.Clear();
                        foreach (var r in pi.Rincian) p.Rincian.Add(r);
                    }
                    else
                    {
                        if (string.IsNullOrWhiteSpace(pi.Lokasi)) pi.Lokasi = k.Lokasi;
                        k.Paket.Add(pi);
                    }
                }
                while (k.Paket.Count > Math.Max(1, ki.Paket.Count)) k.Paket.RemoveAt(k.Paket.Count - 1);
                if (ki.Paket.Count == 0) foreach (var p in k.Paket) p.Rincian.Clear();
            }
            var urut = baru.Kegiatan.OrderBy(k => k.Kode, KodeComparer.Instance).ToList();
            baru.Kegiatan.Clear();
            foreach (var k in urut) baru.Kegiatan.Add(k);

            // ---- pendapatan & pembiayaan: diganti bila lembarnya ada di file ----
            var adaPdpt = x.Pendapatan.Count + x.PenerimaanPembiayaan.Count + x.PengeluaranPembiayaan.Count > 0;
            if (adaPdpt)
            {
                void Ganti(TrackedCollection<RincianAnggaran> tujuan, IEnumerable<RincianAnggaran> sumber)
                {
                    tujuan.Clear();
                    foreach (var r in sumber) tujuan.Add(r);
                }
                Ganti(baru.Pendapatan, x.Pendapatan);
                Ganti(baru.PenerimaanPembiayaan, x.PenerimaanPembiayaan);
                Ganti(baru.PengeluaranPembiayaan, x.PengeluaranPembiayaan);
            }
            return new Hasil { Data = baru, Versi = versi, PendapatanDiperbarui = adaPdpt, KegiatanDihapus = dihapus, KegiatanBaru = ditambah };
        }
    }

    /// <summary>Teks ringkasan untuk konfirmasi sebelum diterapkan.</summary>
    public static string Ringkasan(DataSkenario lama, Hasil h, ImporSiskeudes.Hasil impor, Referensi refr)
    {
        var a = Kalkulasi.Hitung(lama, refr);
        var b = Kalkulasi.Hitung(h.Data, refr);
        var hp = PerubahanApbdes.Hitung(lama, h.Data, refr);
        var sb = new System.Text.StringBuilder();
        string Baris(string label, decimal x, decimal y) => $"{label}: {Kalkulasi.Rp(x)} → {Kalkulasi.Rp(y)}" + (x == y ? " (tetap)" : $" ({(y > x ? "+" : "−")}{Kalkulasi.Rp(Math.Abs(y - x))[3..]})");
        sb.AppendLine($"Kolom yang dipakai: {h.Versi.ToUpperInvariant()}");
        sb.AppendLine(Baris("Pendapatan", a.TotalPendapatan, b.TotalPendapatan) + (h.PendapatanDiperbarui ? "" : " — lembar pendapatan tidak ada, tidak diubah"));
        sb.AppendLine(Baris("Belanja", a.TotalBelanja, b.TotalBelanja));
        sb.AppendLine(Baris("Pembiayaan netto", a.PembiayaanNetto, b.PembiayaanNetto));
        sb.AppendLine();
        var berubah = hp.Kegiatan.Where(k => k.Status is "Bertambah" or "Berkurang" or "Bergeser").ToList();
        sb.AppendLine($"Kegiatan berubah: {berubah.Count} · baru: {h.KegiatanBaru.Count} · dihapus: {h.KegiatanDihapus.Count}");
        foreach (var k in berubah.Take(8))
            sb.AppendLine($"  • {k.Kode} {Potong(k.Nama)}: {k.Status.ToLowerInvariant()}" + (k.Selisih != 0 ? $" {(k.Selisih > 0 ? "+" : "−")}{Kalkulasi.Rp(Math.Abs(k.Selisih))[3..]}" : ""));
        if (berubah.Count > 8) sb.AppendLine($"  • … dan {berubah.Count - 8} lainnya");
        foreach (var k in h.KegiatanBaru.Take(5)) sb.AppendLine($"  + baru: {Potong(k)}");
        foreach (var k in h.KegiatanDihapus.Take(5)) sb.AppendLine($"  − dihapus (lembarnya tidak ada di Excel): {Potong(k)}");
        if (impor.Selisih.Count > 0)
            sb.AppendLine($"\nPerhatian: {impor.Selisih.Count} baris di Excel jumlahnya tidak sama dengan Volume × Harga. Aplikasi memakai Volume × Harga.");
        return sb.ToString();
    }

    static string Potong(string s) => s.Length > 60 ? s[..60] + "…" : s;
}
