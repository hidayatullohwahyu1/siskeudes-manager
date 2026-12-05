using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RancangAPBDes.Core;
using RancangAPBDes.Views;

namespace RancangAPBDes;

/// <summary>Uji mandiri: jalankan "SiskeudesManagerMerden.exe --uji &lt;folder&gt;". Tidak menyentuh data pengguna.</summary>
public static class UjiOtomatis
{
    static readonly StringBuilder Hasil = new();
    static int _gagal;

    static void Cek(bool ok, string pesan)
    {
        Hasil.AppendLine((ok ? "OK    " : "GAGAL ") + pesan);
        if (!ok) _gagal++;
    }

    static void Tunggu()
    {
        for (int i = 0; i < 3; i++)
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    }

    public static int Jalankan(string folder)
    {
        Directory.CreateDirectory(folder);
        var S = AppState.Instance;
        AppState.ModeUji = true;
        var file = Path.Combine(folder, "uji.apbdes");
        if (File.Exists(file)) File.Delete(file);

        try
        {
            Cek(S.BukaFile(file), "Buka file baru");
            IsiContoh(S);
            Cek(S.SimpanSegera(), "Simpan otomatis");
            S.Hitung();
            var h = S.Hasil!;
            Cek(h.TotalPendapatan == 2_412_000_000m, $"Total pendapatan = {h.TotalPendapatan:N0}");
            Cek(h.TotalBelanja > 0, $"Total belanja = {h.TotalBelanja:N0}");
            Cek(h.PerSumberDana.Any(b => b.Kode == "DDS"), "Ada baris sumber dana DDS");

            // Batalkan / ulangi
            var r = S.Data!.Kegiatan[0].Paket[0].Rincian[0];
            var lama = r.HargaSatuan;
            r.HargaSatuan = 123;
            S.SimpanSegera();
            S.Batalkan();
            var r2 = S.Data!.Kegiatan[0].Paket[0].Rincian[0];
            Cek(r2.HargaSatuan == lama, "Batalkan mengembalikan harga satuan");
            S.Ulangi();
            Cek(S.Data!.Kegiatan[0].Paket[0].Rincian[0].HargaSatuan == 123, "Ulangi menerapkan lagi");
            S.Batalkan();

            // Skenario salinan + final
            var asli = S.SkenarioAktif!;
            S.BuatSkenario("Alternatif DD turun", asli.Tahun, true);
            Cek(S.SkenarioAktif != asli && S.Data!.Kegiatan.Count == 4, "Salin skenario");
            S.Data!.Pendapatan.First(x => x.SumberDana == "DDS").HargaSatuan = 900_000_000m;
            S.SimpanSegera();
            S.SetFinal(S.SkenarioAktif!, true);
            Cek(!S.BisaUbah, "Skenario final terkunci");

            // Buka ulang file: data harus tetap
            var path = S.FilePath!;
            S.TutupFile();
            Cek(S.BukaFile(path), "Buka ulang file");
            Cek(S.SemuaSkenario.Count == 2, $"Jumlah skenario setelah dibuka ulang = {S.SemuaSkenario.Count}");
            S.SkenarioAktif = S.SkenarioTahunIni.First(s => s.Nama == "Hasil Musdes");
            Cek(S.Data!.Kegiatan.Count == 4, "Data kegiatan tersimpan");

            // Ekspor & laporan
            var xlsx = Path.Combine(folder, "uji.xlsx");
            EksporExcel.Simpan(xlsx, S.Desa, S.SkenarioAktif!, S.Data!, S.Hasil!);
            Cek(File.Exists(xlsx) && new FileInfo(xlsx).Length > 5000, "Ekspor Excel");
            foreach (var j in Laporan.Jenis)
            {
                var doc = Laporan.Buat(j, S.Desa, S.SkenarioAktif!, S.Data!, S.Hasil!);
                Cek(doc.Blocks.Count > 2, "Laporan: " + j);
            }

            UjiImpor(folder, S);
            UjiPerencanaanDanKas(S);
            UjiEksporBolakBalik(folder, S);
            UjiTahunBaru(S);
            UjiPerubahan(S);
            UjiSejarah(S);
            UjiKomposisiSumberDana();
            UjiRegulasi();

            // File rusak / bukan data
            var palsu = Path.Combine(folder, "palsu.apbdes");
            File.WriteAllText(palsu, "ini bukan database");
            try { Database.Open(palsu).Dispose(); Cek(false, "File palsu harus ditolak"); }
            catch { Cek(true, "File palsu ditolak dengan aman"); }

            // Tampilan
            AmbilGambar(folder, S);
        }
        catch (Exception ex)
        {
            Cek(false, "Pengecualian: " + ex);
        }
        finally
        {
            try { S.TutupFile(); } catch { /* abaikan */ }
            Hasil.AppendLine(AuditTampilan.Ringkasan());
            var ukuranLain = AuditTampilan.Ukuran.Keys.Where(u => u is not (12 or 13 or 15 or 18)).ToList();
            Cek(ukuranLain.Count == 0, "Ukuran font hanya 12/13/15/18" + (ukuranLain.Count > 0 ? " — ditemukan: " + string.Join(", ", ukuranLain) : ""));
            Cek(AuditTampilan.Jenis.Count == 1, "Satu jenis font");
            Cek(AuditTampilan.KontrasRendah.Count == 0, "Kontras warna memenuhi WCAG");
            Cek(AuditTampilan.Terpotong.Count == 0, "Tidak ada teks terpotong");
            Cek(AuditTampilan.Bertumpuk.Count == 0, "Tidak ada teks bertumpuk");
            Cek(AuditTampilan.TanpaAksi.Count == 0, "Semua tombol & menu punya aksi");
            Cek(AuditTampilan.GalatKlik.Count == 0, "Klik semua tombol tanpa galat");
            Hasil.AppendLine(_gagal == 0 ? "SEMUA UJI LULUS" : $"{_gagal} UJI GAGAL");
            File.WriteAllText(Path.Combine(folder, "hasil.txt"), Hasil.ToString());
        }
        return _gagal;
    }

    /// <summary>Foto & audit semua halaman memakai SALINAN file data nyata: --foto "data.apbdes" "folder".</summary>
    public static int Foto(string fileData, string folder)
    {
        Directory.CreateDirectory(folder);
        var jejak = Path.Combine(folder, "jejak.txt");
        AuditTampilan.Jejak = s => File.AppendAllText(jejak, $"{DateTime.Now:HH:mm:ss.fff} {s}{Environment.NewLine}");
        var salinan = Path.Combine(folder, "salinan.apbdes");
        File.Copy(fileData, salinan, overwrite: true);
        AppState.ModeUji = true;
        var S = AppState.Instance;
        try
        {
            Cek(S.BukaFile(salinan), "Buka salinan data nyata");
            // Pilih draft dengan kesalahan terbanyak agar tampilan peringatan & solusi ikut diaudit.
            SkenarioInfo? draft = null; int maks = -1;
            foreach (var s in S.SemuaSkenario.Where(s => !s.IsFinal).ToList())
            {
                S.PilihTahunDanSkenario(s.Tahun, s.Id); S.Hitung();
                if (S.Hasil!.JumlahKesalahan > maks) { maks = S.Hasil.JumlahKesalahan; draft = s; }
            }
            if (draft != null) S.PilihTahunDanSkenario(draft.Tahun, draft.Id);
            S.Hitung();
            UjiEksporBolakBalik(folder, S);
            AmbilGambar(folder, S);
        }
        catch (Exception ex) { Cek(false, "Pengecualian: " + ex); }
        finally
        {
            try { S.TutupFile(); } catch { /* abaikan */ }
            Hasil.AppendLine(AuditTampilan.Ringkasan());
            Cek(AuditTampilan.KontrasRendah.Count == 0 && AuditTampilan.Terpotong.Count == 0 && AuditTampilan.Bertumpuk.Count == 0 && AuditTampilan.TanpaAksi.Count == 0 && AuditTampilan.GalatKlik.Count == 0, "Audit tampilan dengan data nyata");
            Hasil.AppendLine(_gagal == 0 ? "SEMUA UJI LULUS" : $"{_gagal} UJI GAGAL");
            File.WriteAllText(Path.Combine(folder, "hasil.txt"), Hasil.ToString());
        }
        return _gagal;
    }

    /// <summary>Ekspor APP APBDes → diedit di Excel (volume, baris baru, pendapatan, hapus lembar) → Perbarui skenario aktif.</summary>
    static void UjiPerbaruiDariExcel(string fileEkspor, string folder, DataSkenario d, AppState S)
    {
        var f = Path.Combine(folder, "app_apbdes_diedit.xlsx");
        File.Copy(fileEkspor, f, overwrite: true);
        decimal tambahBelanja, tambahPdpt;
        string kegHapus, kegUbah;
        using (var wb = new ClosedXML.Excel.XLWorkbook(f))
        {
            // 1) Ubah volume MENJADI satu baris rincian di lembar RAB pertama, dan tambah satu baris rincian baru di bawahnya.
            var ws = wb.Worksheet(4);
            kegUbah = ws.Name.Split(' ')[0];
            var r = ws.RowsUsed().First(x => x.RowNumber() > 10 && x.Cell(1).IsEmpty() && !x.Cell(8).IsEmpty() && x.Cell(8).DataType == ClosedXML.Excel.XLDataType.Number);
            var vol = (decimal)r.Cell(8).GetDouble();
            var harga = (decimal)r.Cell(10).GetDouble();
            r.Cell(8).Value = (double)(vol + 2);
            var baru = r.InsertRowsBelow(1).First();
            baru.Cell(2).Value = "99. Rincian baru dari Excel";
            baru.Cell(3).Value = r.Cell(3).GetString();
            baru.Cell(8).Value = 3; baru.Cell(9).Value = "unit"; baru.Cell(10).Value = 250_000;
            tambahBelanja = 2 * harga + 750_000;
            // 2) Hapus lembar RAB kegiatan terakhir (kegiatan dihapus).
            var terakhir = wb.Worksheets.Where(w => char.IsDigit(w.Name[0])).Last();
            kegHapus = terakhir.Name.Split(' ')[0];
            tambahBelanja -= d.Kegiatan.First(k => k.Kode == kegHapus).Total;
            terakhir.Delete();
            // 3) Naikkan harga satuan MENJADI satu rincian pendapatan sebesar 10 juta.
            var wp = wb.Worksheet("Pendapatan & Pembiayaan");
            var rp = wp.RowsUsed().First(x => x.RowNumber() > 5 && x.Cell(1).IsEmpty() && x.Cell(10).DataType == ClosedXML.Excel.XLDataType.Number);
            var vp = (decimal)rp.Cell(8).GetDouble();
            rp.Cell(10).Value = rp.Cell(10).GetDouble() + 10_000_000;
            tambahPdpt = vp * 10_000_000;
            wb.Save();
        }
        // Tandai isian yang tidak ada di Excel agar terbukti dipertahankan.
        var dUji = AppState.SalinDalam(d);
        var kU = dUji.Kegiatan.First(k => k.Kode == kegUbah);
        kU.Lokasi = "Lokasi uji"; kU.Paket[0].Pktd = "PKTD"; kU.Catatan = "catatan uji";
        var h = ImporSiskeudes.Baca(new[] { f });
        var hasil = PerbaruiDariExcel.Gabung(dUji, h, "Desa");
        var b = hasil.Data;
        decimal Bel(DataSkenario x) => x.Kegiatan.Sum(k => k.Total);
        decimal Pdpt(DataSkenario x) => x.Pendapatan.Sum(r => r.Jumlah);
        Cek(Bel(b) == Bel(dUji) + tambahBelanja, $"Perbarui dari Excel: belanja berubah sesuai edit ({Bel(dUji):#,0} → {Bel(b):#,0})");
        Cek(Pdpt(b) == Pdpt(dUji) + tambahPdpt && hasil.PendapatanDiperbarui, $"Perbarui dari Excel: pendapatan bertambah {tambahPdpt:#,0}");
        Cek(b.Kegiatan.All(k => k.Kode != kegHapus) && hasil.KegiatanDihapus.Count == 1, $"Perbarui dari Excel: kegiatan {kegHapus} yang lembarnya dihapus ikut dihapus");
        var kb = b.Kegiatan.First(k => k.Kode == kegUbah);
        Cek(kb.Lokasi == "Lokasi uji" && kb.Paket[0].Pktd == "PKTD" && kb.Catatan == "catatan uji" && kb.Id == kU.Id,
            "Perbarui dari Excel: lokasi, PKTD, catatan, dan identitas kegiatan dipertahankan");
        Cek(kb.Paket.SelectMany(p => p.Rincian).Any(r => r.Uraian == "Rincian baru dari Excel" && r.Satuan == "unit" && r.Jumlah == 750_000),
            "Perbarui dari Excel: baris rincian baru terbaca (3 unit × 250.000)");
        Cek(PerbaruiDariExcel.Ringkasan(dUji, hasil, h, S.Referensi).Contains("dihapus"), "Perbarui dari Excel: ringkasan perubahan tersedia");
        // Tanpa edit: data tidak berubah.
        var tetap = PerbaruiDariExcel.Gabung(d, ImporSiskeudes.Baca(new[] { fileEkspor }), "Desa").Data;
        Cek(Bel(tetap) == Bel(d) && Pdpt(tetap) == Pdpt(d) && tetap.Kegiatan.Count == d.Kegiatan.Count, "Perbarui dari Excel tanpa edit: data tetap sama");
    }

    /// <summary>Ekspor format Siskeudes lalu impor kembali: angka harus sama persis.</summary>
    static void UjiEksporBolakBalik(string folder, AppState S)
    {
        var aktif = S.SkenarioAktif!;
        var d = S.Data!;
        var lain = S.SemuaSkenario.First(s => !ReferenceEquals(s, aktif));
        var dLain = S.MuatDataSkenarioLain(lain)!;
        (decimal, decimal, decimal, decimal) Total(DataSkenario x) { var h = Kalkulasi.Hitung(x, S.Referensi); return (h.TotalPendapatan, h.TotalBelanja, h.PenerimaanPembiayaan, h.PengeluaranPembiayaan); }

        var f1 = Path.Combine(folder, "ekspor_rab.xlsx");
        EksporSiskeudes.Simpan(f1, S.Desa, aktif, d);
        var h1 = ImporSiskeudes.Baca(new[] { f1 });
        Cek(h1.Versi.ContainsKey("Anggaran") && Total(h1.Versi["Anggaran"]) == Total(d), $"Ekspor→impor format Siskeudes: total sama {Total(d)}");
        Cek(h1.Versi["Anggaran"].Kegiatan.Count == d.Kegiatan.Count, "Ekspor→impor: jumlah kegiatan sama");
        Cek(h1.Selisih.Count == 0, "Ekspor→impor: tidak ada selisih volume × harga" + (h1.Selisih.Count > 0 ? " — " + h1.Selisih[0] : ""));

        var f2 = Path.Combine(folder, "ekspor_perubahan.xlsx");
        EksporSiskeudes.Simpan(f2, S.Desa, aktif, d, lain, dLain);
        var h2 = ImporSiskeudes.Baca(new[] { f2 });
        Cek(h2.Versi.ContainsKey("Semula") && h2.Versi.ContainsKey("Menjadi"), "Ekspor perubahan: kolom Semula & Menjadi");
        Cek(Total(h2.Versi["Semula"]) == Total(dLain) && Total(h2.Versi["Menjadi"]) == Total(d), $"Ekspor perubahan→impor: total Semula {Total(dLain)} & Menjadi {Total(d)} sama");
        Cek(h2.Selisih.Count == 0, "Ekspor perubahan→impor: tidak ada selisih" + (h2.Selisih.Count > 0 ? " — " + h2.Selisih[0] : ""));

        // Buku kerja APP APBDes: rumus rekap harus menghasilkan angka yang sama dengan aplikasi.
        foreach (var (nama, sem, dSem) in new (string, SkenarioInfo?, DataSkenario?)[] { ("murni", null, null), ("perubahan", lain, dLain) })
        {
            var f3 = Path.Combine(folder, $"app_apbdes_{nama}.xlsx");
            EksporAppApbdes.Simpan(f3, S.Desa, aktif, d, sem, dSem);
            using var wb = new ClosedXML.Excel.XLWorkbook(f3);
            var lembar = wb.Worksheets.Select(w => w.Name).ToList();
            Cek(lembar.Take(3).SequenceEqual(new[] { "BERANDA", "Ringkasan APBDes", "Tracking Triwulan" }) && lembar.Count == d.Kegiatan.Select(k => k.Kode).Union(dSem?.Kegiatan.Select(k => k.Kode) ?? Enumerable.Empty<string>()).Distinct().Count() + 4,
                $"APP APBDes ({nama}): urutan & jumlah lembar ({lembar.Count})");
            var rk = wb.Worksheet("Ringkasan APBDes");
            var totRow = rk.Column(1).CellsUsed().First(c => c.GetString() == "TOTAL ANGGARAN APBDES").Address.RowNumber;
            decimal Angka(ClosedXML.Excel.IXLCell c) => (decimal)c.Value.GetNumber();
            var belanjaM = d.Kegiatan.Sum(k => k.Total);
            var belanjaA = (dSem ?? d).Kegiatan.Sum(k => k.Total);
            Cek(Angka(rk.Cell(totRow, 7)) == belanjaM && Angka(rk.Cell(totRow, 6)) == belanjaA,
                $"APP APBDes ({nama}): total Ringkasan (rumus) = belanja {belanjaA:#,0} → {belanjaM:#,0}");
            var tr = wb.Worksheet("Tracking Triwulan");
            var totTr = tr.Column(1).CellsUsed().First(c => c.GetString() == "TOTAL REALISASI APBDES").Address.RowNumber;
            Cek(Angka(tr.Cell(totTr, 5)) == belanjaM && Angka(tr.Cell(totTr, 11)) == belanjaM, $"APP APBDes ({nama}): Tracking pagu & sisa = belanja");
            Cek(Angka(wb.Worksheet("BERANDA").Cell(7, 7)) == belanjaM, $"APP APBDes ({nama}): kartu Beranda terhubung ke Ringkasan");
            Cek(Angka(wb.Worksheet("BERANDA").Cell(11, 5)) == d.Pendapatan.Sum(x => x.Jumlah), $"APP APBDes ({nama}): kartu Total Pendapatan");
            var tautanRusak = wb.Worksheets.SelectMany(w => w.Hyperlinks).Where(h => h.IsExternal == false)
                .Select(h => h.InternalAddress.Split('!')[0].Trim('\'').Replace("''", "'")).Where(n => !lembar.Contains(n)).ToList();
            Cek(tautanRusak.Count == 0, $"APP APBDes ({nama}): semua tautan navigasi menuju lembar yang ada" + (tautanRusak.Count > 0 ? " — " + tautanRusak[0] : ""));
            // Tautan mudah diklik: bukan rumus, dan tulisannya dilebarkan dengan spasi sampai memenuhi kotak.
            var tautanSempit = wb.Worksheets.SelectMany(w => w.Hyperlinks).Select(h => h.Cell!)
                .Where(c => c.HasFormula || c.GetString().Trim().Length == c.GetString().Length).Select(c => $"{c.Worksheet.Name}!{c.Address}").ToList();
            Cek(tautanSempit.Count == 0, $"APP APBDes ({nama}): semua {wb.Worksheets.Sum(w => w.Hyperlinks.Count())} tautan berupa teks yang memenuhi kotaknya" + (tautanSempit.Count > 0 ? " — " + string.Join(", ", tautanSempit.Take(3)) : ""));
            // Tautan "kegiatan terbesar" di BERANDA menuju lembar RAB kegiatan yang tertulis.
            var tautanSalah = wb.Worksheet("BERANDA").Hyperlinks.Where(h => h.Cell!.Address.ColumnNumber == 5)
                .Where(h => !h.InternalAddress.Contains(h.Cell!.GetString().Trim().Split(' ')[0].TrimEnd('.'))).Select(h => h.Cell!.GetString().Trim()).ToList();
            Cek(tautanSalah.Count == 0, $"APP APBDes ({nama}): tautan kegiatan terbesar di BERANDA menuju RAB kegiatan yang sama" + (tautanSalah.Count > 0 ? " — " + tautanSalah[0] : ""));
            Cek(wb.Worksheet("BERANDA").Cell(4, 2).GetString().Contains(aktif.Nama) && wb.Properties.Title.Contains(aktif.Nama),
                $"APP APBDes ({nama}): nama skenario tercantum di BERANDA dan properti file");

            // Lembar RAB: volume & satuan di kolom terpisah, JUMLAH = rumus volume × harga, baris induk = SUM.
            var wsRab = wb.Worksheet(4);
            var rinciRab = wsRab.RowsUsed().FirstOrDefault(r => r.RowNumber() > 10 && r.Cell(1).IsEmpty() && !r.Cell(4).IsEmpty() && !r.Cell(5).IsEmpty());
            Cek(rinciRab != null && rinciRab.Cell(11).FormulaA1.Replace("$", "") == $"H{rinciRab.RowNumber()}*J{rinciRab.RowNumber()}"
                && rinciRab.Cell(7).FormulaA1.Replace("$", "") == $"D{rinciRab.RowNumber()}*F{rinciRab.RowNumber()}"
                && rinciRab.Cell(4).DataType == ClosedXML.Excel.XLDataType.Number && rinciRab.Cell(5).GetString() != "",
                $"APP APBDes ({nama}): RAB rinci — volume angka, satuan terpisah, jumlah = rumus volume × harga");
            Cek(wsRab.Cell(11, 11).FormulaA1.StartsWith("SUM("), $"APP APBDes ({nama}): baris BELANJA = rumus SUM ({wsRab.Cell(11, 11).FormulaA1})");

            // Bolak-balik: buku kerja APP APBDes bisa diimpor kembali tanpa selisih.
            var h3 = ImporSiskeudes.Baca(new[] { f3 });
            Cek(h3.Versi.ContainsKey("Semula") && h3.Versi.ContainsKey("Menjadi") && Total(h3.Versi["Menjadi"]) == Total(d) && Total(h3.Versi["Semula"]) == Total(dSem ?? d),
                $"APP APBDes ({nama}) → impor: total Semula & Menjadi sama (pendapatan, belanja, pembiayaan)");
            Cek(h3.Selisih.Count == 0, $"APP APBDes ({nama}) → impor: tidak ada selisih" + (h3.Selisih.Count > 0 ? " — " + h3.Selisih[0] : ""));
            if (nama == "murni") UjiPerbaruiDariExcel(f3, folder, d, S);
            var satAsli = d.Kegiatan.SelectMany(k => k.Paket).SelectMany(p => p.Rincian).Select(r => r.Satuan).Where(s => s != "").ToHashSet();
            var satImpor = h3.Versi["Menjadi"].Kegiatan.SelectMany(k => k.Paket).SelectMany(p => p.Rincian).Select(r => r.Satuan).Where(s => s != "").ToHashSet();
            Cek(satAsli.SetEquals(satImpor), $"APP APBDes ({nama}) → impor: satuan dari kolom terpisah terbaca ({satImpor.Count} jenis)");
            Cek(d.Kegiatan.All(k => h3.Versi["Menjadi"].Kegiatan.Any(x => x.Kode == k.Kode && x.Total == k.Total)) &&h3.Pelaksana.Count > 0, $"APP APBDes ({nama}) → impor: kegiatan & pelaksana terbaca");
        }
        // Skenario kosong (belum ada kegiatan) tetap bisa diekspor.
        try
        {
            EksporAppApbdes.Simpan(Path.Combine(folder, "app_apbdes_kosong.xlsx"), S.Desa, aktif, new DataSkenario());
            Cek(File.Exists(Path.Combine(folder, "app_apbdes_kosong.xlsx")), "APP APBDes: skenario kosong bisa diekspor");
        }
        catch (Exception ex) { Cek(false, "APP APBDes: skenario kosong bisa diekspor — " + ex.Message); }
        Cek(MainWindow.CocokNamaSkenario("APP APBDES Merden 2027 - Simulasi  pilkades 2027", "Simulasi pilkades 2027")
            && !MainWindow.CocokNamaSkenario("APP APBDES Merden 2027 - Rancangan APBDes 2027", "Rancangan APBDes 2027 (salinan)"),
            "Ekspor: nama file dicek terhadap nama skenario aktif");
        Cek(S.Referensi.Kegiatan.Count >= 297 && Lookup.AdaKegiatan("2.1.01") && Lookup.AdaKegiatan("4.7.97") && Lookup.AdaKegiatan("5.3.00"),
            $"Referensi kegiatan resmi lengkap ({S.Referensi.Kegiatan.Count} kegiatan)");

        // Penggunaan per sumber dana: pagu & dipakai sama dengan Beranda, dan jumlah per kegiatan = total dipakai.
        var hsd = Kalkulasi.Hitung(d, S.Referensi);
        foreach (var bsd in hsd.PerSumberDana.Where(x => x.Kode != "(kosong)"))
        {
            var pg = PenggunaanSumberDana.Hitung(d, bsd.Kode);
            Cek(pg.Pagu == bsd.Pagu && pg.Dipakai == bsd.Dipakai && pg.PerKegiatan.Sum(x => x.Jumlah) == pg.Dipakai,
                $"Penggunaan {bsd.Kode}: pagu {pg.Pagu:#,0}, dipakai {pg.Dipakai:#,0} di {pg.PerKegiatan.Count} kegiatan/pos = Beranda");
        }
        Cek(Laporan.Buat(Laporan.PerSumberDana, S.Desa, aktif, d, S.Hasil!).Blocks.Count >= 4, "Laporan: " + Laporan.PerSumberDana);
        // Pemakaian kode rekening: 4 tingkat tepat, induk mencakup turunannya.
        var rekUji = d.Kegiatan.SelectMany(k => k.Paket).SelectMany(p => p.Rincian).First().KodeRekening;
        var pakaiRek = PenggunaanSumberDana.PemakaianRekening(d, rekUji);
        var harapRek = Kalkulasi.RincianBelanja(d).Where(x => x.R.KodeRekening == rekUji).ToList();
        Cek(pakaiRek.Count == harapRek.Count && pakaiRek.Sum(x => x.Jumlah) == harapRek.Sum(x => x.R.Jumlah) && pakaiRek.All(x => x.KodeKegiatan != ""),
            $"Rekening {rekUji} dipakai di {pakaiRek.Select(x => x.KodeKegiatan).Distinct().Count()} kegiatan, {pakaiRek.Count} rincian");
        var induk5 = PenggunaanSumberDana.PemakaianRekening(d, "5");
        Cek(induk5.Sum(x => x.Jumlah) == d.Kegiatan.Sum(k => k.Total), "Rekening induk 5 mencakup seluruh belanja");
        Cek(PenggunaanSumberDana.PemakaianRekening(d, "4").Sum(x => x.Jumlah) == d.Pendapatan.Sum(r => r.Jumlah), "Rekening induk 4 mencakup seluruh pendapatan");

        // Hapus kegiatan: konfirmasi menyebut isi yang ikut terhapus dan sumber dana yang kembali beserta sisa barunya.
        var kh = d.Kegiatan.Where(k => k.Total > 0).OrderByDescending(k => k.Total).First();
        var sdh = kh.PerSumberDana().First();
        var sisaAwal = hsd.PerSumberDana.First(x => x.Kode == sdh.Kode).Sisa;
        var ph = Views.IsianAnggaranView.PesanHapusKegiatan(d, S.Referensi, new[] { kh });
        Cek(ph.Contains(kh.Kode) && ph.Contains("rincian RAB") && ph.Contains($"+{Kalkulasi.Rp(sdh.Nilai)}") && ph.Contains($"menjadi {Kalkulasi.Rp(sisaAwal + sdh.Nilai)}"),
            $"Hapus kegiatan {kh.Kode}: konfirmasi menyebut {sdh.Kode} kembali {Kalkulasi.Rp(sdh.Nilai)}");
        var dh = AppState.SalinDalam(d);
        dh.Kegiatan.Remove(dh.Kegiatan.First(k => k.Kode == kh.Kode));
        var hh = Kalkulasi.Hitung(dh, S.Referensi).PerSumberDana.First(x => x.Kode == sdh.Kode).Sisa;
        Cek(hh == sisaAwal + sdh.Nilai, $"Hapus kegiatan: sisa {sdh.Kode} bertambah sesuai konfirmasi ({Kalkulasi.Rp(sisaAwal)} → {Kalkulasi.Rp(hh)})");
        // Kegiatan per pelaksana: setiap kegiatan tepat masuk satu pelaksana (atau "belum diisi").
        var namaPka = KegiatanPelaksana.SemuaNama(d, S.Desa);
        var jmlPka = namaPka.Sum(n => KegiatanPelaksana.Daftar(d, n).Count);
        Cek(jmlPka == d.Kegiatan.Count && namaPka.Sum(n => KegiatanPelaksana.Daftar(d, n).Sum(k => k.Total)) == d.Kegiatan.Sum(k => k.Total),
            $"Kegiatan per pelaksana: {namaPka.Count} pelaksana, {jmlPka} kegiatan = semua kegiatan");
        Cek(Laporan.Buat(Laporan.PerPelaksana, S.Desa, aktif, d, S.Hasil!).Blocks.Count >= 4, "Laporan: " + Laporan.PerPelaksana);
        Cek(Laporan.Buat(Laporan.PublikasiDd, S.Desa, aktif, d, S.Hasil!).Blocks.Count >= 3, "Laporan: " + Laporan.PublikasiDd);

        // Daftar kode referensi: ekspor Excel bisa diimpor kembali, dan bisa dicetak.
        var fRef = Path.Combine(folder, "daftar_kode.xlsx");
        EksporReferensi.Simpan(fRef, S.Referensi, S.Desa);
        var kodeBaca = ImporExcel.BacaKodeNama(fRef).Select(x => x.Kode).ToHashSet();
        // Kode satu tingkat (4, 5, 6) sengaja tidak dibaca impor agar nomor urut tidak dikira kode.
        Cek(S.Referensi.Rekening.Where(x => x.Kode.Contains('.')).All(x => kodeBaca.Contains(x.Kode)) && S.Referensi.Kegiatan.All(x => kodeBaca.Contains(x.Kode)),
            $"Daftar kode Excel: {S.Referensi.Rekening.Count} rekening & {S.Referensi.Kegiatan.Count} kegiatan terbaca kembali" + string.Concat(S.Referensi.Rekening.Select(x => x.Kode).Concat(S.Referensi.Kegiatan.Select(x => x.Kode)).Where(k => k.Contains('.') && !kodeBaca.Contains(k)).Take(8).Select(k => " [" + k + "]")));
        foreach (var j in new[] { Laporan.DaftarRekening, Laporan.DaftarKegiatan })
            Cek(Laporan.Buat(j, S.Desa, aktif, d, S.Hasil!).Blocks.Count >= 3, "Laporan: " + j);

        foreach (var j in new[] { Laporan.Lampiran1a, Laporan.Lampiran1b, Laporan.Lampiran1c })
            Cek(Laporan.Buat(j, S.Desa, aktif, d, S.Hasil!).Blocks.Count >= 3, "Laporan: " + j);
    }

    /// <summary>Permendes PDT 11/2026 dan PMK 82/2026: setiap pelanggaran terdeteksi, data patuh tidak diberi peringatan.</summary>
    static void UjiRegulasi()
    {
        RincianAnggaran R(string rek, string uraian, decimal vol, decimal harga, string sd = "") =>
            new() { KodeRekening = rek, Uraian = uraian, Volume = vol, HargaSatuan = harga, SumberDana = sd };
        Kegiatan K(string sub, int no, string nama, string sd, string pktd, params RincianAnggaran[] rinci)
        {
            var k = new Kegiatan { KodeSubBidang = sub, NoUrut = no, Nama = nama };
            var p = new Paket { Nama = nama, SumberDana = sd, Pktd = pktd };
            foreach (var r in rinci) p.Rincian.Add(r);
            k.Paket.Add(p);
            return k;
        }
        var d = new DataSkenario();
        d.Pendapatan.Add(R("4.2.1.01", "Dana Desa", 1, 1_000_000_000, "DDS"));
        d.Pendapatan.Add(R("4.2.3.01", "ADD", 1, 500_000_000, "ADD"));
        d.Kegiatan.Add(K("1.1", 2, "Siltap Perangkat", "DDS", "Non PKTD", R("5.1.2.01", "Siltap Sekdes", 12, 3_000_000)));
        d.Kegiatan.Add(K("1.4", 1, "Musdes", "DDS", "Non PKTD", R("5.2.3.02", "Perjalanan dinas ke provinsi", 2, 1_500_000)));
        d.Kegiatan.Add(K("1.2", 3, "Rehab Gedung Kantor Desa", "DDS", "Non PKTD", R("5.3.4.03", "Semen dan pasir", 1, 30_000_000), R("5.3.4.02", "Upah tukang", 10, 150_000)));
        d.Kegiatan.Add(K("2.3", 10, "Jalan Desa", "DDS", "PKTD", R("5.3.5.03", "Material jalan", 1, 90_000_000), R("5.3.5.02", "Upah pekerja", 100, 100_000)));
        d.Kegiatan.Add(K("3.2", 1, "Rehab Masjid Dusun", "DDS", "Non PKTD", R("5.2.7.99", "Bantuan material masjid", 1, 5_000_000)));
        d.Kegiatan.Add(K("1.1", 4, "Operasional", "ADD", "Non PKTD", R("5.2.1.01", "ATK", 1, 50_000_000)));
        var p = CekRegulasi.Periksa(d);
        bool Ada(string kata) => p.Any(x => x.Teks.Contains(kata) && x.Solusi != "" && x.Tujuan != "");
        Cek(Ada("honorarium/penghasilan"), "Regulasi: Dana Desa untuk Siltap/honor perangkat terdeteksi");
        Cek(Ada("perjalanan dinas luar kabupaten"), "Regulasi: perjalanan dinas luar kabupaten dari Dana Desa terdeteksi");
        Cek(Ada("melebihi batas rehabilitasi ringan") && Ada("memuat upah tenaga kerja"), "Regulasi: kantor desa > Rp25 jt & upah dari Dana Desa terdeteksi");
        Cek(Ada("Upah Padat Karya Tunai kegiatan 2.3.10") && p.First(x => x.Teks.Contains("2.3.10")).Solusi.Contains("Tambah porsi upah"), "Regulasi: upah PKTD 10% (< 30%) terdeteksi dengan solusi");
        Cek(Ada("tempat ibadah"), "Regulasi: Dana Desa untuk tempat ibadah terdeteksi");
        Cek(Ada(CekRegulasi.Pmk), "Regulasi: Siltap bukan dari ADD padahal ADD dipakai belanja lain (PMK 82/2026)");
        Cek(p.All(x => x.KeteranganDasar != null) && p.First(x => x.Teks.StartsWith("[" + CekRegulasi.Permendes)).KeteranganDasar!.Contains("13 November 2026")
            && p.First(x => x.Teks.StartsWith("[" + CekRegulasi.Pmk)).KeteranganDasar!.Contains("26 November 2026"),
            "Regulasi: keterangan saat kursor diarahkan menyebut tanggal ditetapkan (13 & 26 November 2026)");
        // Rekening baru langsung dari RAB: validasi kode, induk yang hilang, format 2 digit.
        var rf = AppState.SalinDalam(AppState.Instance.Referensi);
        var tanpa = new Dictionary<string, string>();
        Cek(RekeningBaru.Periksa(rf, "5", "4.1.1.01", "x", tanpa, out _, out _)!.Contains("diawali 5"), "Rekening baru: kode pendapatan ditolak di RAB");
        Cek(RekeningBaru.Periksa(rf, "5", "5.2.1", "x", tanpa, out _, out _)!.Contains("4 tingkat"), "Rekening baru: kode 3 tingkat ditolak");
        Cek(RekeningBaru.Periksa(rf, "5", "5.2.1.01", "x", tanpa, out _, out _)!.Contains("sudah ada"), "Rekening baru: kode yang sudah ada diarahkan untuk dipilih");
        var ok1 = RekeningBaru.Periksa(rf, "5", "5.2.1.7", "Belanja Konsumsi Pilkades", tanpa, out var kd1, out var tb1);
        Cek(ok1 == null && kd1 == "5.2.1.07" && tb1.Count == 1, $"Rekening baru: 5.2.1.7 → {kd1}, satu kode ditambah");
        var induk = RekeningBaru.IndukHilang(rf, "5.2.98.01");
        Cek(induk.SequenceEqual(new[] { "5.2.98" }) && RekeningBaru.Periksa(rf, "5", "5.2.98.01", "Uji", tanpa, out _, out _)!.Contains("Jenis 5.2.98"), "Rekening baru: induk Jenis yang belum ada wajib diberi nama");
        var ok2 = RekeningBaru.Periksa(rf, "5", "5.2.98.01", "Uji objek", new Dictionary<string, string> { ["5.2.98"] = "Jenis uji" }, out _, out var tb2);
        Cek(ok2 == null && tb2.Select(x => x.Kode).SequenceEqual(new[] { "5.2.98", "5.2.98.01" }), "Rekening baru: induk + rincian ditambahkan bersama");
        Cek(TentangWindow.Versi.StartsWith("1.") && TentangWindow.TanggalBuild != null && TentangWindow.Pengembang.StartsWith("Wahyu"), $"Tentang: versi {TentangWindow.Versi}, tanggal build {TentangWindow.TanggalBuild:dd-MM-yyyy}");

        // Data patuh: Siltap dari ADD, PKTD upah 40%, kantor tanpa Dana Desa → tidak ada catatan regulasi.
        var ok = new DataSkenario();
        ok.Pendapatan.Add(R("4.2.1.01", "Dana Desa", 1, 1_000_000_000, "DDS"));
        ok.Pendapatan.Add(R("4.2.3.01", "ADD", 1, 500_000_000, "ADD"));
        ok.Kegiatan.Add(K("1.1", 2, "Siltap Perangkat", "ADD", "Non PKTD", R("5.1.2.01", "Siltap Sekdes", 12, 3_000_000)));
        ok.Kegiatan.Add(K("2.3", 10, "Jalan Desa", "DDS", "PKTD", R("5.3.5.03", "Material jalan", 1, 60_000_000), R("5.3.5.02", "Upah pekerja", 400, 100_000)));
        ok.Kegiatan.Add(K("1.2", 3, "Rehab Gedung Kantor Desa", "PAD", "Non PKTD", R("5.3.4.03", "Semen", 1, 30_000_000)));
        var p2 = CekRegulasi.Periksa(ok);
        Cek(p2.Count == 0, "Regulasi: data patuh tanpa catatan" + (p2.Count > 0 ? " — " + p2[0].Teks : ""));
        Cek(CekRegulasi.KegiatanDanaDesa(ok).Single().Dd == 100_000_000, "Publikasi Dana Desa: kegiatan & nilai DDS");
    }

    /// <summary>Satu kegiatan dibiayai beberapa sumber dana (mis. Pilkades: ADD, PBH, PAD, DLL).</summary>
    static void UjiKomposisiSumberDana()
    {
        var k = new Kegiatan { KodeSubBidang = "1.4", NoUrut = 10, Nama = "Dukungan Pelaksanaan dan Sosialisasi Pilkades" };
        var p1 = new Paket { Nama = "Honor panitia", SumberDana = "ADD" };
        p1.Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.2.05", Uraian = "Honor panitia", Volume = 10, HargaSatuan = 1_000_000 });
        var p2 = new Paket { Nama = "Logistik", SumberDana = "PBH" };
        p2.Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.1.05", Uraian = "Surat suara", Volume = 1, HargaSatuan = 6_000_000 });
        p2.Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.1.06", Uraian = "Konsumsi", Volume = 1, HargaSatuan = 3_000_000, SumberDana = "PAD" });
        var p3 = new Paket { Nama = "Sewa", SumberDana = "DLL" };
        p3.Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.4.02", Uraian = "Sewa tenda", Volume = 1, HargaSatuan = 1_000_000 });
        k.Paket.Add(p1); k.Paket.Add(p2); k.Paket.Add(p3);
        var sd = k.PerSumberDana();
        Cek(sd.Count == 4 && sd[0] == ("ADD", 10_000_000m) && sd.Sum(x => x.Nilai) == k.Total && sd.Any(x => x == ("PAD", 3_000_000m)),
            "Komposisi sumber dana: ADD 10 jt, PBH 6 jt, PAD 3 jt, DLL 1 jt = pagu kegiatan");
        Cek(k.KodeSumberDana == "ADD, PBH, PAD, DLL" && k.KomposisiSumberDana.Contains("(50%)"), "Komposisi sumber dana: teks — " + k.KomposisiSumberDana);

        // Hapus kegiatan multi sumber dana: setiap sumber dana kembali sebesar porsinya masing-masing.
        var d = new DataSkenario();
        foreach (var (kodeSd, v) in new[] { ("ADD", 50_000_000m), ("PBH", 20_000_000m), ("PAD", 10_000_000m), ("DLL", 5_000_000m) })
            d.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.1.4.90", Uraian = "Pendapatan " + kodeSd, Volume = 1, HargaSatuan = v, SumberDana = kodeSd });
        d.Kegiatan.Add(k);
        var refr = AppState.Instance.Referensi;
        var sebelum = Kalkulasi.Hitung(d, refr).PerSumberDana.ToDictionary(x => x.Kode, x => x.Sisa);
        var pesan = Views.IsianAnggaranView.PesanHapusKegiatan(d, refr, new[] { k });
        d.Kegiatan.Remove(k);
        var sesudah = Kalkulasi.Hitung(d, refr).PerSumberDana.ToDictionary(x => x.Kode, x => x.Sisa);
        var harap = new Dictionary<string, decimal> { ["ADD"] = 10_000_000, ["PBH"] = 6_000_000, ["PAD"] = 3_000_000, ["DLL"] = 1_000_000 };
        Cek(harap.All(x => sesudah[x.Key] - sebelum[x.Key] == x.Value && pesan.Contains($"{x.Key} (") && pesan.Contains($"+{Kalkulasi.Rp(x.Value)}")),
            "Hapus kegiatan multi sumber dana: ADD +10 jt, PBH +6 jt, PAD +3 jt, DLL +1 jt kembali ke masing-masing");
    }

    /// <summary>Sejarah (History): keterangan tiap langkah, lompat mundur/maju beberapa langkah sekaligus.</summary>
    static void UjiSejarah(AppState S)
    {
        S.SimpanSegera();
        var d = S.Data!;
        string Isi() => AppState.Serialize(S.Data!);
        var awal = Isi();
        var r = d.Kegiatan.SelectMany(k => k.Paket).SelectMany(p => p.Rincian).First(x => x.Volume > 0);
        r.Volume += 1; S.SimpanSegera();
        var s1 = Isi();
        S.Data!.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.1.4.90", Uraian = "Uji sejarah", Volume = 1, HargaSatuan = 1_000_000, SumberDana = "PAD" }); S.SimpanSegera();
        var s2 = Isi();
        var kh = S.Data!.Kegiatan.Last(); S.Data!.Kegiatan.Remove(kh); S.SimpanSegera();
        var s3 = Isi();
        var rw = S.RiwayatTampil;
        var tiga = rw.Where(x => x.Posisi > -4 && x.Posisi <= 0).OrderBy(x => x.Posisi).Select(x => x.Keterangan).ToList();
        Cek(rw.Last().Sekarang && tiga.Count == 4 && tiga[1].StartsWith("Ubah rincian") && tiga[1].Contains("volume") && tiga[2].Contains("Tambah rincian \"Uji sejarah\"") && tiga[3].StartsWith("Hapus kegiatan " + kh.Kode),
            "Sejarah: keterangan langkah — " + string.Join(" | ", tiga.Skip(1)));
        Cek(rw.Count(x => x.Posisi < 0) <= Riwayat.Tampil, $"Sejarah: paling banyak {Riwayat.Tampil} langkah ke belakang ditampilkan");
        S.LompatKe(-3);
        Cek(Isi() == awal && S.RiwayatTampil.Count(x => x.DiBatalkan) == 3, "Sejarah: lompat 3 langkah ke belakang sekaligus → kembali ke keadaan awal, 3 langkah abu-abu");
        S.LompatKe(2);
        Cek(Isi() == s2 && S.RiwayatTampil.Count(x => x.DiBatalkan) == 1, "Sejarah: maju 2 langkah → keadaan setelah tambah pendapatan");
        S.Batalkan();
        Cek(Isi() == s1, "Sejarah: Batalkan biasa tetap berjalan bersama Sejarah");
        S.Data!.Catatan += " (uji)"; S.SimpanSegera();
        Cek(S.RiwayatTampil.All(x => !x.DiBatalkan) && S.RiwayatTampil.Last().Keterangan == "Ubah catatan musyawarah", "Sejarah: perubahan baru menghapus langkah yang dibatalkan");
        // Kembalikan seperti semula agar uji berikutnya tidak terpengaruh.
        S.GantiIsiSkenario(AppState.Deserialize<DataSkenario>(awal)!, "Pulihkan setelah uji sejarah");
        Cek(Isi() == awal && s3 != awal && S.RiwayatTampil.Last().Keterangan == "Pulihkan setelah uji sejarah", "Sejarah: GantiIsiSkenario tercatat dengan keterangannya");
    }

    /// <summary>Perubahan APBDes di tengah tahun: kegiatan baru karena regulasi, dihitung otomatis terhadap Semula.</summary>
    static void UjiPerubahan(AppState S)
    {
        var semula = S.SkenarioAktif!;
        var dSemula = S.Data!;
        var belanjaAwal = dSemula.Kegiatan.Sum(k => k.Total);
        var pdptAwal = dSemula.Pendapatan.Sum(r => r.Jumlah);
        var info = S.BuatSkenarioDari($"Perubahan APBDes {semula.Tahun}", semula.Tahun, PerubahanApbdes.BuatDari(dSemula, semula.Id), pilih: true);
        Cek(info != null && ReferenceEquals(S.InfoSemula, semula) && S.Data!.SemulaId == semula.Id, "Perubahan APBDes: skenario dibuat dan tertaut ke Semula");
        var d = S.Data!;
        Cek(PerubahanApbdes.Hitung(dSemula, d, S.Referensi).Kegiatan.Count == 0, "Perubahan APBDes: tanpa perubahan, tidak ada kegiatan berubah");

        // Regulasi baru: tambahan Dana Desa 30 juta untuk kegiatan baru 5.3.01 (BLT) dan rekening baru di kegiatan lama.
        d.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.2.1.01", Uraian = "Tambahan Dana Desa (regulasi baru)", Volume = 1, Satuan = "paket", HargaSatuan = 30_000_000, SumberDana = "DDS" });
        var baru = new Kegiatan { KodeSubBidang = "5.3", NoUrut = 1, Nama = "Penanganan Keadaan Mendesak", Waktu = "3 Bulan" };
        var pk = new Paket { Nama = "BLT Dana Desa tambahan", SumberDana = "DDS" };
        pk.Rincian.Add(new RincianAnggaran { KodeRekening = "5.4.1.01", Uraian = "BLT tambahan", Volume = 25, Satuan = "KK", HargaSatuan = 900_000, SumberDana = "DDS" });
        baru.Paket.Add(pk);
        d.Kegiatan.Add(baru);
        var lama = d.Kegiatan.First(k => k.Kode != baru.Kode && k.Paket.Count > 0);
        lama.Paket[0].Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.1.99", Uraian = "Perlengkapan sesuai kebijakan baru", Volume = 5, Satuan = "unit", HargaSatuan = 1_000_000, SumberDana = "DDS" });
        S.Hitung();

        var hp = PerubahanApbdes.Hitung(dSemula, d, S.Referensi);
        var kb = hp.Kegiatan.FirstOrDefault(k => k.Kode == "5.3.01");
        var kl = hp.Kegiatan.FirstOrDefault(k => k.Kode == lama.Kode);
        Cek(kb != null && kb.Status == "Baru" && kb.Menjadi == 22_500_000, "Perubahan APBDes: kegiatan baru 5.3.01 terdeteksi Rp 22.500.000");
        Cek(kl != null && kl.Status == "Bertambah" && kl.Selisih == 5_000_000 && kl.RekeningBaru.Contains("5.2.1.99"), $"Perubahan APBDes: {lama.Kode} bertambah 5.000.000 dengan rekening baru 5.2.1.99");
        Cek(hp.BelanjaBertambah == 27_500_000 && hp.SelisihPendapatan == 30_000_000
            && hp.Ringkas.First(r => r.Uraian == "Belanja").Selisih == 27_500_000 && d.Kegiatan.Sum(k => k.Total) == belanjaAwal + 27_500_000,
            "Perubahan APBDes: belanja +27,5 jt, pendapatan +30 jt dihitung otomatis");
        var dds = hp.SumberDana.First(x => x.Kode == "DDS");
        Cek(dds.TambahPagu == 30_000_000 && dds.TambahBelanja == 27_500_000, "Perubahan APBDes: kecukupan Dana Desa per sumber dana");
        Cek(hp.Penjelasan.Contains("Belanja bertambah"), "Perubahan APBDes: penjelasan otomatis — " + hp.Penjelasan);
        Cek(S.MuatDataSkenarioLain(semula)!.Pendapatan.Sum(r => r.Jumlah) == pdptAwal, "Perubahan APBDes: APBDes Semula tidak ikut berubah");

        // Kesalahan selalu disertai solusi dan tombol tujuan; sumber dana kurang → solusi menyebut angka & kegiatan terbesar.
        var dUji = AppState.SalinDalam(d);
        var kegDds = dUji.Kegiatan.First(k => k.Paket.SelectMany(p => p.Rincian).Any());
        kegDds.Paket[0].Rincian.Add(new RincianAnggaran { KodeRekening = "5.2.1.99", Uraian = "Uji melebihi pagu", Volume = 1, HargaSatuan = 9_000_000_000, SumberDana = "PAD" });
        var hu = Kalkulasi.Hitung(dUji, S.Referensi);
        var salah = hu.Peringatan.Where(p => p.Level == "Kesalahan").ToList();
        Cek(salah.Count > 0 && salah.All(p => p.Solusi != "" && p.Tujuan != ""), $"Kesalahan disertai solusi & tombol ({salah.Count} kesalahan)");
        var pad = salah.FirstOrDefault(p => p.Teks.StartsWith("Belanja dari PAD"));
        Cek(pad != null && pad.Tujuan == "cari:PAD" && pad.Solusi.Contains(kegDds.Kode), "Solusi PAD melebihi pagu menyebut kegiatan terbesar: " + pad?.Solusi);
        var def = salah.FirstOrDefault(p => p.Teks.StartsWith("Anggaran defisit"));
        Cek(def != null && def.Tujuan == "pembiayaan", "Solusi defisit mengarah ke Pembiayaan");
    }

    /// <summary>Buat APBDes tahun baru dengan hanya kode rekening terpilih.</summary>
    static void UjiTahunBaru(AppState S)
    {
        var aktif = S.SkenarioAktif!;
        var d = S.Data!;
        var sebelum = AppState.Serialize(d);
        var p = TahunBaru.Pilihan.Semua(d);
        var semua = TahunBaru.Buat(d, p);
        Cek(semua.Kegiatan.Count == d.Kegiatan.Count && semua.Kegiatan.Sum(k => k.Total) == d.Kegiatan.Sum(k => k.Total)
            && semua.Pendapatan.Sum(r => r.Jumlah) == d.Pendapatan.Sum(r => r.Jumlah) && semua.AnggaranKas.Count == 0,
            "Tahun baru: semua dipilih = semua kode & nilai terbawa, anggaran kas tidak dibawa");

        // Buang satu rekening belanja dari satu kegiatan dan satu rekening pendapatan.
        var keg = d.Kegiatan.First(k => k.Paket.SelectMany(x => x.Rincian).Any());
        var rekBuang = keg.Paket.SelectMany(x => x.Rincian).First().KodeRekening;
        var nilaiBuang = keg.Paket.SelectMany(x => x.Rincian).Where(r => r.KodeRekening == rekBuang).Sum(r => r.Jumlah);
        p.Belanja[keg.Kode].Remove(rekBuang);
        var pdptBuang = d.Pendapatan.First().KodeRekening;
        p.Pendapatan.Remove(pdptBuang);
        var sebagian = TahunBaru.Buat(d, p);
        var kb = sebagian.Kegiatan.FirstOrDefault(k => k.Kode == keg.Kode);
        Cek(kb != null && kb.Paket.SelectMany(x => x.Rincian).All(r => r.KodeRekening != rekBuang)
            && sebagian.Kegiatan.Sum(k => k.Total) == d.Kegiatan.Sum(k => k.Total) - nilaiBuang
            && sebagian.Pendapatan.All(r => r.KodeRekening != pdptBuang),
            $"Tahun baru: rekening {rekBuang} di {keg.Kode} dan pendapatan {pdptBuang} tidak dibawa");
        p.Belanja.Remove(keg.Kode);
        Cek(TahunBaru.Buat(d, p).Kegiatan.All(k => k.Kode != keg.Kode), "Tahun baru: kegiatan tanpa rekening terpilih tidak dibawa");

        p.BawaNilai = false;
        var struktur = TahunBaru.Buat(d, p);
        Cek(struktur.SemuaRincian().All(r => r.Volume == 0) && struktur.SemuaRincian().Any(r => r.HargaSatuan > 0) && struktur.Kegiatan.Sum(k => k.Total) == 0,
            "Tahun baru: mode struktur saja — volume 0, harga satuan tetap");
        Cek(AppState.Serialize(d) == sebelum, "Tahun baru: skenario sumber tidak berubah");

        // Dialog: pilihan awal = semua; hapus centang satu rekening pendapatan.
        var dlg = new DialogTahunBaru(aktif, d);
        var awal = dlg.PilihanSaatIni;
        Cek(awal.Pendapatan.SetEquals(TahunBaru.Pilihan.Semua(d).Pendapatan) && awal.Belanja.Count == d.Kegiatan.Count, "Dialog tahun baru: awalnya semua tercentang");
        dlg.HapusCentang(pdptBuang);
        Cek(!dlg.PilihanSaatIni.Pendapatan.Contains(pdptBuang), "Dialog tahun baru: hapus centang rekening berlaku");
        dlg.Close();

        var info = S.BuatSkenarioDari($"Rancangan APBDes {aktif.Tahun + 1}", aktif.Tahun + 1, sebagian, pilih: false);
        Cek(info != null && S.MuatDataSkenarioLain(info)!.Kegiatan.Count == sebagian.Kegiatan.Count, "Tahun baru: skenario tersimpan di tahun berikutnya");
    }

    static void UjiPerencanaanDanKas(AppState S)
    {
        var tahun = S.SkenarioAktif!.Tahun;
        var r = S.Perencanaan;
        r.TahunAwal = tahun - 1; r.TahunAkhir = tahun + 4;
        r.Visi = "Terwujudnya desa yang maju, mandiri, dan sejahtera melalui tata kelola pemerintahan yang baik";
        r.Misi.Add(new Misi { No = 1, Uraian = "Meningkatkan kualitas pelayanan publik" });
        r.Misi.Add(new Misi { No = 2, Uraian = "Membangun sarana dan prasarana desa yang merata" });
        r.KegiatanRpjm.Add(new KegiatanRpjm { KodeSubBidang = "2.3", NoUrut = 11, Nama = "Pembangunan Jalan Lingkungan Permukiman Dusun Dua", Lokasi = "Dusun Dua", Volume = 300, Satuan = "m", SasaranManfaat = "120 KK", TahunPelaksanaan = $"{tahun}, {tahun + 2}", PerkiraanBiaya = 150_000_000, SumberDana = "DDS" });
        r.KegiatanRpjm.Add(new KegiatanRpjm { KodeSubBidang = "2.2", NoUrut = 2, Nama = "Penyelenggaraan Posyandu", Lokasi = "Semua dusun", Volume = 12, Satuan = "bulan", TahunPelaksanaan = $"{tahun + 1}", PerkiraanBiaya = 40_000_000, SumberDana = "DDS" });
        r.Pagu.Add(new PaguIndikatif { Tahun = tahun, SumberDana = "DDS", Nilai = 1_200_000_000 });

        var pv = new PerencanaanView();
        Cek(pv.AmbilDariRpjm() == 1, "Perencanaan: ambil dari RPJMDes hanya kegiatan tahun ini");
        var jumlahKeg = S.Data!.Kegiatan.Count;
        Cek(pv.KirimKeApbdes(false) == 1 && S.Data.Kegiatan.Count == jumlahKeg + 1, "Perencanaan: RKPDes dikirim ke Isian Data Anggaran");
        var kBaru = S.Data.Kegiatan.First(k => k.Kode == "2.3.11");
        Cek(kBaru.Paket.Count == 1 && kBaru.Paket[0].SumberDana == "DDS" && kBaru.Catatan.Contains("150.000.000"), "Perencanaan: paket & catatan pagu indikatif terbentuk");
        Cek(pv.KirimKeApbdes(false) == 0, "Perencanaan: kirim ulang tidak menggandakan kegiatan");

        var keg = S.Data.Kegiatan.First(k => k.Total > 0);
        var kas = S.Data.Kas("K:" + keg.Id);
        AnggaranKasView.IsiRata(kas, keg.Total);
        Cek(kas.Bulan.Sum() == keg.Total && kas.Bulan.Count == 12, "Anggaran kas: bagi rata 12 bulan tepat sama dengan pagu");
        foreach (var j in new[] { Laporan.Rpjm, Laporan.Rkp, Laporan.Rak })
            Cek(Laporan.Buat(j, S.Desa, S.SkenarioAktif!, S.Data, S.Hasil!).Blocks.Count > 2, "Laporan: " + j);
        S.SimpanSegera();
    }

    /// <summary>Impor dari Excel tiruan berformat Siskeudes (RAB, pendapatan, pembiayaan, rekap PKA).</summary>
    static void UjiImpor(string folder, AppState S)
    {
        var path = Path.Combine(folder, "tiruan_siskeudes.xlsx");
        using (var wb = new ClosedXML.Excel.XLWorkbook())
        {
            var rk = wb.AddWorksheet("Ringkasan");
            rk.Cell(1, 1).Value = "REKAPITULASI";
            object[] judulRk = { "NO", "KODE", "BIDANG / SUB BIDANG / NAMA KEGIATAN", "WAKTU", "PKA", "ANGGARAN SEMULA (Rp)", "ANGGARAN MENJADI (Rp)" };
            for (int i = 0; i < judulRk.Length; i++) rk.Cell(3, i + 1).Value = judulRk[i].ToString();
            rk.Cell(4, 1).Value = 1; rk.Cell(4, 2).Value = "2.3.10."; rk.Cell(4, 3).Value = "Jalan Desa"; rk.Cell(4, 5).Value = "Pelaksana Uji";

            var rab = wb.AddWorksheet("2.3.10 Jalan");
            rab.Cell(3, 1).Value = "Kegiatan"; rab.Cell(3, 2).Value = ":"; rab.Cell(3, 3).Value = "2.3.10. Pembangunan Jalan Desa **)";
            rab.Cell(4, 1).Value = "Waktu Pelaksanaan"; rab.Cell(4, 2).Value = ":"; rab.Cell(4, 3).Value = "6 Bulan";
            string[] j = { "KODE REKENING", "URAIAN KEGIATAN / AKUN / RINCIAN", "SUMBER DANA", "VOLUME SEMULA", "HARGA SATUAN SEMULA (Rp)", "JUMLAH SEMULA (Rp)", "VOLUME MENJADI", "HARGA SATUAN MENJADI (Rp)", "JUMLAH MENJADI (Rp)", "BERTAMBAH / (BERKURANG) (Rp)" };
            for (int i = 0; i < j.Length; i++) rab.Cell(6, i + 1).Value = j[i];
            void Baris(int r, string a, string b, string c, string d, double e, double f, string g, double h, double i)
            {
                rab.Cell(r, 1).Value = a; rab.Cell(r, 2).Value = b; rab.Cell(r, 3).Value = c;
                if (d != "") rab.Cell(r, 4).Value = d;
                if (e != 0) rab.Cell(r, 5).Value = e;
                rab.Cell(r, 6).Value = f;
                if (g != "") rab.Cell(r, 7).Value = g;
                if (h != 0) rab.Cell(r, 8).Value = h;
                rab.Cell(r, 9).Value = i;
            }
            Baris(7, "5.", "BELANJA", "", "", 0, 982_500, "", 0, 1_332_500);
            Baris(8, "", "01. Rabat Beton RT 01", "", "", 0, 982_500, "", 0, 1_332_500);
            Baris(9, "5.3.5.", "Belanja Modal Jalan/Prasarana Jalan", "", "", 0, 982_500, "", 0, 1_332_500);
            Baris(10, "5.3.5.03.", "Belanja Modal Jalan Bahan Baku/Material", "", "", 0, 982_500, "", 0, 1_332_500);
            Baris(11, "", "01. Semen 50 kg", "DDS", "10 sak", 80_000, 800_000, "12 sak", 80_000, 960_000);
            Baris(12, "", "02. Air", "DDS", "3.050 liter", 50, 152_500, "3.050 liter", 50, 152_500);
            Baris(13, "", "03. Paku", "DDS", "0.5 kg", 20_000, 10_000, "1 kg", 20_000, 20_000);
            Baris(14, "", "04. Plastik (salah ketik)", "DDS", "4 rol", 50_000, 20_000, "4 rol", 50_000, 200_000);
            rab.Cell(15, 1).Value = "JUMLAH TOTAL (Rp)";

            var pd = wb.AddWorksheet("Pendapatan");
            pd.Cell(4, 1).Value = "KODE"; pd.Cell(4, 2).Value = "URAIAN"; pd.Cell(4, 3).Value = "SUMBER DANA"; pd.Cell(4, 4).Value = "SEMULA"; pd.Cell(4, 7).Value = "MENJADI"; pd.Cell(4, 10).Value = "BERTAMBAH / (BERKURANG) (Rp)";
            pd.Cell(5, 4).Value = "VOLUME"; pd.Cell(5, 5).Value = "HARGA SATUAN (Rp)"; pd.Cell(5, 6).Value = "JUMLAH (Rp)"; pd.Cell(5, 7).Value = "VOLUME"; pd.Cell(5, 8).Value = "HARGA SATUAN (Rp)"; pd.Cell(5, 9).Value = "JUMLAH (Rp)";
            pd.Cell(6, 1).Value = "4."; pd.Cell(6, 2).Value = "PENDAPATAN"; pd.Cell(6, 6).Value = 1_000_000; pd.Cell(6, 9).Value = 900_000;
            pd.Cell(7, 1).Value = "4.2.1.01."; pd.Cell(7, 2).Value = "Dana Desa";
            pd.Cell(8, 2).Value = "01. Dana Desa"; pd.Cell(8, 3).Value = "DDS"; pd.Cell(8, 4).Value = "1 tahun"; pd.Cell(8, 5).Value = 1_000_000; pd.Cell(8, 6).Value = 1_000_000;
            pd.Cell(8, 7).Value = "1 tahun"; pd.Cell(8, 8).Value = 900_000; pd.Cell(8, 9).Value = 900_000;

            var pb = wb.AddWorksheet("Pembiayaan");
            pb.Cell(4, 1).Value = "KODE"; pb.Cell(4, 2).Value = "URAIAN"; pb.Cell(4, 3).Value = "SUMBER DANA"; pb.Cell(4, 4).Value = "SEMULA"; pb.Cell(4, 8).Value = "MENJADI"; pb.Cell(4, 12).Value = "BERTAMBAH / (BERKURANG) (Rp)";
            string[] sub = { "VOL", "SAT", "HARGA SATUAN (Rp)", "JUMLAH (Rp)" };
            for (int i = 0; i < 4; i++) { pb.Cell(5, 4 + i).Value = sub[i]; pb.Cell(5, 8 + i).Value = sub[i]; }
            for (int i = 1; i <= 12; i++) pb.Cell(6, i).Value = i;
            pb.Cell(7, 1).Value = "6."; pb.Cell(7, 2).Value = "PEMBIAYAAN";
            pb.Cell(8, 1).Value = "6.1."; pb.Cell(8, 2).Value = "Penerimaan Pembiayaan"; pb.Cell(8, 7).Value = 250_000; pb.Cell(8, 11).Value = 250_000;
            pb.Cell(9, 1).Value = "6.1.1.01."; pb.Cell(9, 2).Value = "SILPA Tahun Sebelumnya";
            pb.Cell(10, 1).Value = "01."; pb.Cell(10, 2).Value = "SILPA Dana Desa"; pb.Cell(10, 3).Value = "DDS";
            pb.Cell(10, 4).Value = 1; pb.Cell(10, 5).Value = "Ls"; pb.Cell(10, 6).Value = 250_000; pb.Cell(10, 7).Value = 250_000;
            pb.Cell(10, 8).Value = 1; pb.Cell(10, 9).Value = "Ls"; pb.Cell(10, 10).Value = 250_000; pb.Cell(10, 11).Value = 250_000;
            pb.Cell(11, 2).Value = "PEMBIAYAAN NETTO";
            wb.SaveAs(path);
        }

        var h = ImporSiskeudes.Baca(new[] { path });
        Cek(h.Versi.ContainsKey("Semula") && h.Versi.ContainsKey("Menjadi"), "Impor: versi Semula dan Menjadi dikenali");
        var s = h.Versi["Semula"]; var m = h.Versi["Menjadi"];
        Cek(s.Kegiatan.Count == 1 && s.Kegiatan[0].Kode == "2.3.10" && s.Kegiatan[0].Waktu == "6 Bulan", "Impor: kegiatan, kode & waktu");
        Cek(s.Kegiatan[0].Nama == "Pembangunan Jalan Desa", $"Impor: nama kegiatan tanpa tanda **) ({s.Kegiatan[0].Nama})");
        Cek(s.Kegiatan[0].Pelaksana == "Pelaksana Uji", "Impor: pelaksana dari lembar rekap");
        Cek(s.Kegiatan[0].Paket.Count == 1 && s.Kegiatan[0].Paket[0].Nama == "Rabat Beton RT 01", "Impor: paket kegiatan");
        var rin = s.Kegiatan[0].Paket[0].Rincian;
        Cek(rin.Count == 4 && rin[1].Volume == 3050 && rin[2].Volume == 0.5m && rin[0].Satuan == "sak", "Impor: volume 3.050 / 0.5 / satuan terbaca benar");
        Cek(m.Kegiatan[0].Total == 1_332_500m, $"Impor: total Menjadi {m.Kegiatan[0].Total:N0}");
        Cek(h.Selisih.Any(x => x.Contains("Plastik")), "Impor: salah ketik volume × harga terdeteksi");
        Cek(s.Pendapatan.Sum(r => r.Jumlah) == 1_000_000 && m.Pendapatan.Sum(r => r.Jumlah) == 900_000 && s.Pendapatan[0].SumberDana == "DDS", "Impor: pendapatan semula/menjadi");
        Cek(s.PenerimaanPembiayaan.Sum(r => r.Jumlah) == 250_000 && s.PenerimaanPembiayaan[0].Satuan == "Ls", "Impor: pembiayaan (kolom VOL/SAT terpisah)");

        var tahun = S.SkenarioAktif!.Tahun;
        var a = S.BuatSkenarioDari("Impor Semula", tahun, s, false);
        var b = S.BuatSkenarioDari("Impor Menjadi", tahun, m, false);
        Cek(a != null && b != null && S.MuatDataSkenarioLain(b!)!.Kegiatan.Count == 1, "Impor: skenario tersimpan");
        var doc = Laporan.BuatPerubahan(S.Desa, a!, s, b!, m);
        Cek(doc.Blocks.Count > 5, "Laporan Perubahan (Semula – Menjadi)");
        S.HapusSkenario(a!);
        S.HapusSkenario(b!);
        S.SkenarioAktif = S.SkenarioTahunIni.First(x => x.Nama == "Hasil Musdes");
    }

    static void IsiContoh(AppState S)
    {
        var d = S.Desa;
        d.NamaDesa = "Desa Contoh Makmur";
        d.KodeDesa = "04.2002";
        d.Kecamatan = "Kecamatan Contoh";
        d.Kabupaten = "Kabupaten Contoh";
        d.KepalaDesa = "Kepala Desa Contoh";
        d.KaurKeuangan = "Bendahara Contoh";
        d.Perangkat.Add(new Perangkat { Nama = "Perangkat Satu", Jabatan = "Kaur Perencanaan" });
        d.Perangkat.Add(new Perangkat { Nama = "Perangkat Dua", Jabatan = "Kasi Kesejahteraan" });
        S.PerbaruiDaftarReferensi();

        S.GantiNama(S.SkenarioAktif!, "Hasil Musdes");
        var data = S.Data!;
        data.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.2.1.01", Uraian = "Dana Desa tahap I-III", Volume = 1, Satuan = "Tahun", HargaSatuan = 1_200_000_000, SumberDana = "DDS" });
        data.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.2.3.01", Uraian = "Alokasi Dana Desa", Volume = 1, Satuan = "Tahun", HargaSatuan = 800_000_000, SumberDana = "ADD" });
        data.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.2.2.01", Uraian = "Bagi hasil pajak dan retribusi daerah kabupaten", Volume = 1, Satuan = "Tahun", HargaSatuan = 112_000_000, SumberDana = "PBH" });
        data.Pendapatan.Add(new RincianAnggaran { KodeRekening = "4.1.2.01", Uraian = "Hasil lelang tanah kas desa", Volume = 1, Satuan = "Tahun", HargaSatuan = 300_000_000, SumberDana = "PAD" });
        data.PenerimaanPembiayaan.Add(new RincianAnggaran { KodeRekening = "6.1.1.01", Uraian = "SiLPA Dana Desa tahun lalu", Volume = 1, Satuan = "Paket", HargaSatuan = 25_000_000, SumberDana = "DDS" });

        Kegiatan K(string sub, int no, string nama, string sd, params (string rek, string uraian, decimal vol, string sat, decimal harga)[] rinci)
        {
            var k = new Kegiatan { KodeSubBidang = sub, NoUrut = no, Nama = nama, Lokasi = d.NamaDesa, Pelaksana = "Perangkat Satu", Keluaran = nama, SatuanKeluaran = "Kegiatan" };
            var p = new Paket { Nama = nama, Pola = "Swakelola", Sifat = "Non Fisik", Satuan = "Paket" };
            p.SumberDana = sd;
            foreach (var x in rinci)
                p.Rincian.Add(new RincianAnggaran { KodeRekening = x.rek, Uraian = x.uraian, Volume = x.vol, Satuan = x.sat, HargaSatuan = x.harga, SumberDana = sd });
            k.Paket.Add(p);
            data.Kegiatan.Add(k);
            return k;
        }
        K("01.01", 1, "Penyediaan Penghasilan Tetap dan Tunjangan Kepala Desa", "ADD",
            ("5.1.1.01", "Penghasilan tetap kepala desa", 12, "bulan", 3_714_500),
            ("5.1.1.02", "Tunjangan jabatan kepala desa", 12, "bulan", 1_000_000));
        K("1.1", 4, "Penyediaan Operasional Pemerintah Desa (ATK, Honor PKPKD dan PPKD dll)", "ADD",
            ("5.2.1.01", "Alat tulis kantor untuk pelayanan administrasi pemerintahan desa selama satu tahun penuh", 1, "paket", 15_000_000),
            ("5.2.5.01", "Langganan listrik kantor desa", 12, "bulan", 450_000));
        K("2.3", 10, "Pembangunan/Rehabilitasi/Peningkatan Jalan Desa Dusun Satu sampai Dusun Tiga beserta Drainase dan Talud", "DDS",
            ("5.3.5.03", "Batu pecah 2/3", 112.5m, "m3", 350_000),
            ("5.3.5.03", "Semen 50 kg", 1200, "sak", 80_000),
            ("5.3.5.02", "Upah tukang dan pekerja", 180, "hok", 120_000));
        K("5.3", 0, "Penanganan Keadaan Mendesak", "DDS",
            ("5.4.1.01", "BLT Dana Desa untuk keluarga penerima manfaat", 120, "KK", 3_600_000));
        data.Catatan = "Disepakati prioritas jalan Dusun Satu. Usulan lampu jalan ditunda ke tahun berikutnya.";
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    static extern IntPtr KirimPesan(IntPtr hwnd, int pesan, IntPtr w, IntPtr l);

    static void AmbilGambar(string folder, AppState S)
    {
        var ukuran = new (int w, int h, double zoom, string nama)[]
        {
            (1366, 728, 1.0, "1366x768"),
            (900, 580, 1.0, "minimum"),
            (1920, 1040, 1.3, "fullhd-zoom130"),
        };
        var w = new MainWindow { WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0, ShowActivated = false };
        w.Show();
        // Ikon jendela (dipakai taskbar): besar 32 px & kecil 16 px harus tersedia.
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            var besar = KirimPesan(hwnd, 0x7F, (IntPtr)1, IntPtr.Zero);
            var kecil = KirimPesan(hwnd, 0x7F, (IntPtr)0, IntPtr.Zero);
            if (kecil == IntPtr.Zero) kecil = KirimPesan(hwnd, 0x7F, (IntPtr)2, IntPtr.Zero);
            Cek(besar != IntPtr.Zero && kecil != IntPtr.Zero, "Ikon jendela untuk taskbar tersedia (besar & kecil)");
        }
        foreach (var (lebar, tinggi, zoom, nama) in ukuran)
        {
            w.WindowState = WindowState.Normal;
            w.Width = lebar;
            w.Height = tinggi;
            w.AturZoomUji(zoom);
            foreach (var kunci in MainWindow.DaftarHalaman)
            {
                var h = w.Buka(kunci);
                Tunggu();
                if (h is IsianAnggaranView iv)
                {
                    foreach (var (bagian, tab) in new[] { (0, 0), (0, 1), (0, 2), (0, 3), (1, 0), (1, 1), (2, 0), (2, 1), (2, 2), (2, 3), (2, 4), (3, 0), (3, 1), (4, 0) })
                    {
                        iv.Buka(bagian, tab);
                        Tunggu();
                        Render(w, Path.Combine(folder, $"{nama}_isian_{bagian}{tab}.png"));
                        CekTerpotong(w, $"{nama}/isian {bagian}.{tab}");
                        AuditTampilan.Periksa(w, $"{nama}/isian {bagian}.{tab}");
                        if (nama == "1366x768") AuditTampilan.KlikSemua(w, $"isian {bagian}.{tab}");
                    }
                    // Klik dua kali menelusuri Bidang › Kegiatan › Paket › RAB › RAB Rinci.
                    iv.Buka(2, 0); Tunggu();
                    // Mulai dari bidang yang punya kegiatan berpaket (bidang terpilih sebelumnya bisa saja kosong).
                    var kegAwal = S.Data!.Kegiatan.Where(k => k.Paket.Any(p => p.Rincian.Count > 0)).OrderBy(k => k.Kode, KodeComparer.Instance).FirstOrDefault();
                    if (kegAwal != null) { iv.HalamanAktif!.PilihKunci(kegAwal.KodeSubBidang.Split('.')[0]); Tunggu(); }
                    var jejakKlik = new List<string> { iv.HalamanAktif!.JudulData };
                    for (int langkah = 0; langkah < 4 && iv.HalamanAktif?.AksiKlikGanda != null && iv.HalamanAktif.JumlahTampil > 0; langkah++)
                    {
                        iv.HalamanAktif.AksiKlikGanda(); Tunggu();
                        for (int t = 0; t < 10 && iv.HalamanAktif!.JumlahTampil == 0; t++) Tunggu(); // halaman pertama kali dibuat
                        jejakKlik.Add(iv.HalamanAktif!.JudulData);
                        if (kegAwal == null) continue;
                        if (iv.HalamanAktif.JudulData == "Kegiatan") { iv.HalamanAktif.PilihKunci(kegAwal.Id.ToString()); Tunggu(); }
                        if (iv.HalamanAktif.JudulData == "Paket Kegiatan") { iv.HalamanAktif.PilihKunci(kegAwal.Paket.First(p => p.Rincian.Count > 0).Id.ToString()); Tunggu(); }
                    }
                    var urutanKlik = new[] { "Bidang", "Kegiatan", "Paket Kegiatan", "RAB", "RAB Rinci" };
                    Cek(jejakKlik.Count >= 4 && jejakKlik.SequenceEqual(urutanKlik.Take(jejakKlik.Count)), $"{nama}: klik dua kali menelusuri {string.Join(" › ", jejakKlik)}"
                        + (jejakKlik.Count < 4 ? $" (berhenti: {iv.HalamanAktif?.JumlahTampil} baris, terpilih {iv.HalamanAktif?.Terpilih?.ToString() ?? "-"}, aksi {(iv.HalamanAktif?.AksiKlikGanda != null ? "ada" : "tidak ada")})" : ""));
                    // Kotak Cari di Belanja › Kegiatan: cari dengan kode dan dengan kata dari nama kegiatan.
                    iv.Buka(2, 1); Tunggu();
                    var hb = iv.HalamanAktif!;
                    int semuaKeg = hb.JumlahTampil;
                    var contoh = S.Data!.Kegiatan.OrderBy(k => k.Kode, KodeComparer.Instance).Last();
                    hb.Pencarian = contoh.Kode; Tunggu();
                    Cek(hb.JumlahTampil >= 1 && hb.JumlahTampil < S.Data!.Kegiatan.Count, $"{nama}: Belanja › cari kode {contoh.Kode} di semua bidang ({hb.JumlahTampil} dari {S.Data!.Kegiatan.Count})");
                    var kataNama = contoh.Nama.Split(' ', StringSplitOptions.RemoveEmptyEntries).OrderByDescending(x => x.Length).First();
                    hb.Pencarian = kataNama.ToLowerInvariant(); Tunggu();
                    Cek(hb.JumlahTampil >= 1, $"{nama}: Belanja › cari kata \"{kataNama.ToLowerInvariant()}\" ({hb.JumlahTampil})");
                    if (nama == "1366x768") Render(w, Path.Combine(folder, $"{nama}_belanja_cari.png"));
                    AuditTampilan.Periksa(w, $"{nama}/belanja cari");
                    hb.Pencarian = "zzzzqq"; Tunggu();
                    AuditTampilan.Periksa(w, $"{nama}/belanja cari tanpa hasil");
                    // Langkah Kerja "x kegiatan belum ada RAB" → Lihat: daftar tersaring ke kegiatan berpagu 0.
                    iv.BukaKegiatanTanpaRab(); Tunggu();
                    int tanpaRab = S.Data!.Kegiatan.Count(k => k.Total == 0);
                    Cek(iv.HalamanAktif!.JumlahTampil == tanpaRab, $"{nama}: Belanja › Belum ada RAB menampilkan {iv.HalamanAktif!.JumlahTampil} dari {tanpaRab} kegiatan berpagu 0");
                    if (tanpaRab > 0 && nama == "1366x768") Render(w, Path.Combine(folder, $"{nama}_belanja_belum_rab.png"));
                    AuditTampilan.Periksa(w, $"{nama}/belanja belum ada RAB");
                    iv.Buka(2, 1); Tunggu();
                    hb = iv.HalamanAktif!;
                    hb.Pencarian = ""; Tunggu();
                    Cek(hb.JumlahTampil >= 1, $"{nama}: Belanja › kosongkan pencarian, daftar bidang terpilih tampil lagi");
                    // Alur Ubah → Simpan pada kegiatan dan rincian RAB tanpa mengubah nilai
                    iv.Buka(0, 2); Tunggu();
                    var total = S.Hasil!.TotalBelanja;
                    iv.HalamanAktif!.Ubah(); Tunggu();
                    Render(w, Path.Combine(folder, $"{nama}_isian_mengubah.png"));
                    Cek(iv.HalamanAktif!.Simpan(), $"{nama}: Ubah → Simpan kegiatan");
                    iv.Buka(2, 4); Tunggu();
                    iv.HalamanAktif!.Ubah(); Tunggu();
                    Cek(iv.HalamanAktif!.Simpan(), $"{nama}: Ubah → Simpan rincian RAB");
                    S.Hitung();
                    Cek(S.Hasil!.TotalBelanja == total, $"{nama}: total belanja tetap setelah Ubah/Simpan");
                    continue;
                }
                if (h is BantuanView bv)
                {
                    // Setiap bab Petunjuk: tidak ada teks terpotong/bertumpuk.
                    for (int bab = 0; bab < bv.JumlahBab; bab++)
                    {
                        bv.BukaBab(bab); Tunggu();
                        if (nama == "1366x768" && bab < 3) Render(w, Path.Combine(folder, $"{nama}_bantuan_{bab}.png"));
                        CekTerpotong(w, $"{nama}/bantuan bab {bab + 1}");
                        AuditTampilan.Periksa(w, $"{nama}/bantuan bab {bab + 1}");
                    }
                    bv.BukaBab(0); Tunggu();
                }
                if (h is ParameterView pv0)
                {
                    // Kotak Cari pada Referensi Kegiatan dan Rekening.
                    pv0.BukaTab(4); Tunggu();
                    var hk = pv0.Halaman(4);
                    int semua = hk.JumlahTampil;
                    hk.Pencarian = "jalan desa"; Tunggu();
                    int cocok = hk.JumlahTampil;
                    Cek(cocok > 0 && cocok < semua, $"{nama}: cari \"jalan desa\" di Referensi Kegiatan ({cocok} dari {semua})");
                    if (nama == "1366x768") Render(w, Path.Combine(folder, $"{nama}_parameter_cari.png"));
                    AuditTampilan.Periksa(w, $"{nama}/parameter cari");
                    if (nama == "1366x768")
                    {
                        // Uji kontrol: pemeriksa teks bertumpuk harus mendeteksi dua teks di posisi yang sama.
                        var gk = new Grid();
                        gk.Children.Add(new TextBlock { Text = "Kode Rekening", Margin = new Thickness(10) });
                        gk.Children.Add(new TextBlock { Text = "Tidak ada data yang cocok", Margin = new Thickness(14, 12, 0, 0) });
                        var wk = new Window { Content = gk, FontFamily = (System.Windows.Media.FontFamily)Application.Current.FindResource("FontUtama"), FontSize = Huruf.Isi, Width = 400, Height = 200, Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
                        wk.Show(); Tunggu();
                        int sebelum = AuditTampilan.Bertumpuk.Count;
                        AuditTampilan.Periksa(wk, "uji kontrol tumpuk");
                        Cek(AuditTampilan.Bertumpuk.Count == sebelum + 1, "Pemeriksa teks bertumpuk mendeteksi kasus kontrol");
                        AuditTampilan.Bertumpuk.RemoveRange(sebelum, AuditTampilan.Bertumpuk.Count - sebelum);
                        wk.Close();
                    }
                    hk.Pencarian = "zzzzqq"; Tunggu();
                    if (nama == "1366x768") Render(w, Path.Combine(folder, $"{nama}_parameter_cari_kosong.png"));
                    AuditTampilan.Periksa(w, $"{nama}/parameter cari tanpa hasil");
                    Cek(hk.JumlahTampil == 0, $"{nama}: cari kata yang tidak ada → 0 data");
                    hk.Pencarian = ""; Tunggu();
                    Cek(hk.JumlahTampil == semua, $"{nama}: kosongkan pencarian → semua data tampil lagi");
                    pv0.BukaTab(0); Tunggu();
                    var hr = pv0.Halaman(0);
                    hr.Pencarian = "5.2.1"; Tunggu();
                    Cek(hr.JumlahTampil > 0 && hr.JumlahTampil < S.Referensi.Rekening.Count, $"{nama}: cari kode \"5.2.1\" di Rekening ({hr.JumlahTampil})");
                    hr.Pencarian = ""; Tunggu();
                    // Parameter › Sumber Dana: klik dua kali membuka Penggunaan Sumber Dana untuk kode baris itu.
                    pv0.BukaTab(1); Tunggu();
                    var hsd = pv0.Halaman(1);
                    string? sdDibuka = null;
                    var lamaSd = ParameterView.BukaSumberDanaDipakai;
                    ParameterView.BukaSumberDanaDipakai = k => sdDibuka = k;
                    hsd.AksiKlikGanda?.Invoke(); Tunggu();
                    ParameterView.BukaSumberDanaDipakai = lamaSd;
                    Cek(hsd.AksiKlikGanda != null && sdDibuka != null && sdDibuka == (hsd.Terpilih as RefSumberDana)?.Kode,
                        $"{nama}: klik dua kali Sumber Dana membuka Penggunaan Sumber Dana ({sdDibuka ?? "-"})");
                    pv0.BukaTab(0); Tunggu();
                }
                if (h is PerencanaanView pr)
                {
                    foreach (var (bagian, tab) in new[] { (0, 0), (0, 1), (0, 2), (1, 0), (1, 1) })
                    {
                        pr.Buka(bagian, tab); Tunggu();
                        Render(w, Path.Combine(folder, $"{nama}_perencanaan_{bagian}{tab}.png"));
                        CekTerpotong(w, $"{nama}/perencanaan {bagian}.{tab}");
                        AuditTampilan.Periksa(w, $"{nama}/perencanaan {bagian}.{tab}");
                        if (nama == "1366x768") AuditTampilan.KlikSemua(w, $"perencanaan {bagian}.{tab}");
                    }
                    continue;
                }
                if (h is AnggaranKasView kv)
                {
                    for (int b = 0; b < 3; b++)
                    {
                        kv.BukaBagian(b); Tunggu();
                        Render(w, Path.Combine(folder, $"{nama}_kas_{b}.png"));
                        CekTerpotong(w, $"{nama}/kas {b}");
                        AuditTampilan.Periksa(w, $"{nama}/kas {b}");
                    }
                    continue;
                }
                Render(w, Path.Combine(folder, $"{nama}_{kunci}.png"));
                CekTerpotong(w, $"{nama}/{kunci}");
                AuditTampilan.Periksa(w, $"{nama}/{kunci}");
                if (nama == "1366x768") AuditTampilan.KlikSemua(w, kunci);
                if (h is RingkasanView rv)
                {
                    Cek(rv.Dasbor.JumlahGrafik >= 11, $"{nama}: dasbor Beranda tampil ({rv.Dasbor.JumlahGrafik} kartu & grafik)");
                    rv.Gulir.ScrollToVerticalOffset(380);
                    Tunggu();
                    Render(w, Path.Combine(folder, $"{nama}_{kunci}_bawah.png"));
                    CekTerpotong(w, $"{nama}/{kunci}-bawah");
                    rv.GulirKePeringatan();
                    Tunggu();
                    Render(w, Path.Combine(folder, $"{nama}_{kunci}_peringatan.png"));
                    CekTerpotong(w, $"{nama}/{kunci}-peringatan");
                    AuditTampilan.Periksa(w, $"{nama}/{kunci} peringatan");
                    rv.Gulir.ScrollToTop();
                }
                if (h is DataDesaView dv)
                {
                    dv.BukaTab(1); Tunggu();
                    Render(w, Path.Combine(folder, $"{nama}_{kunci}_pka.png"));
                    CekTerpotong(w, $"{nama}/{kunci}-pka");
                    AuditTampilan.Periksa(w, $"{nama}/{kunci}-pka");
                    dv.BukaTab(0);
                }
            }
        }
        var pv = new PratinjauWindow { Width = 1100, Height = 800, Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
        pv.Show();
        Tunggu();
        Render(pv, Path.Combine(folder, "pratinjau.png"));
        pv.Close();
        var pv3 = new PratinjauWindow(Laporan.Lampiran1c) { Width = 1100, Height = 800, Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
        pv3.Show();
        Tunggu();
        Render(pv3, Path.Combine(folder, "pratinjau_lampiran1c.png"));
        pv3.Close();
        var pvRek = new PratinjauWindow(Laporan.DaftarRekening) { Width = 1100, Height = 800, Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
        pvRek.Show();
        Tunggu();
        Render(pvRek, Path.Combine(folder, "pratinjau_daftar_rekening.png"));
        pvRek.Close();
        var pv2 = new PratinjauWindow(Laporan.Perubahan) { Width = 1100, Height = 800, Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
        pv2.Show();
        Tunggu();
        Render(pv2, Path.Combine(folder, "pratinjau_perubahan.png"));
        AuditTampilan.Periksa(pv2, "pratinjau perubahan");
        pv2.Close();
        var tiruan = Path.Combine(folder, "tiruan_siskeudes.xlsx");
        if (File.Exists(tiruan))
        {
            var hasilImpor = ImporSiskeudes.Baca(new[] { tiruan });
            var di = new DialogImpor(hasilImpor, DateTime.Today.Year) { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            di.Show();
            Tunggu();
            Render(di, Path.Combine(folder, "dialog_impor.png"));
            AuditTampilan.Periksa(di, "dialog impor");
            di.Close();
        }
        if (S.SkenarioAktif != null && S.Data != null)
        {
            var dt = new DialogTahunBaru(S.SkenarioAktif, S.Data) { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            dt.Show();
            Tunggu();
            Render(dt, Path.Combine(folder, "dialog_tahun_baru.png"));
            AuditTampilan.Periksa(dt, "dialog tahun baru");
            dt.Close();
            var kodeSd = S.Hasil?.PerSumberDana.OrderByDescending(x => x.Dipakai).FirstOrDefault()?.Kode;
            var ps = new PenggunaanSdWindow(kodeSd) { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            ps.Show();
            Tunggu();
            Render(ps, Path.Combine(folder, "penggunaan_sd.png"));
            AuditTampilan.Periksa(ps, "penggunaan sumber dana");
            Cek(ps.KodeTerpilih != "" && ps.JumlahRincian > 0, $"Jendela Penggunaan Sumber Dana {ps.KodeTerpilih}: {ps.JumlahKegiatan} kegiatan, {ps.JumlahRincian} rincian");
            ps.Width = 720; ps.Height = 460; Tunggu();
            AuditTampilan.Periksa(ps, "penggunaan sumber dana (kecil)");
            ps.Close();
            var namaPka = S.Data.Kegiatan.Select(k => k.Pelaksana).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
            var kp = new KegiatanPelaksanaWindow(namaPka) { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            kp.Show();
            Tunggu();
            Render(kp, Path.Combine(folder, "kegiatan_pelaksana.png"));
            AuditTampilan.Periksa(kp, "kegiatan per pelaksana");
            Cek(namaPka == null || (kp.NamaTerpilih == namaPka.Trim() && kp.JumlahTampil == KegiatanPelaksana.Daftar(S.Data, namaPka).Count),
                $"Jendela Kegiatan per Pelaksana {kp.NamaTerpilih}: {kp.JumlahTampil} kegiatan");
            kp.Width = 720; kp.Height = 420; Tunggu();
            AuditTampilan.Periksa(kp, "kegiatan per pelaksana (kecil)");
            kp.Close();
            var rekPakai = S.Data.Kegiatan.SelectMany(k => k.Paket).SelectMany(p => p.Rincian).Select(r => r.KodeRekening).FirstOrDefault() ?? "5";
            var rd = new RekeningDipakaiWindow(rekPakai) { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            rd.Show(); Tunggu();
            Render(rd, Path.Combine(folder, "rekening_dipakai.png"));
            AuditTampilan.Periksa(rd, "rekening dipakai");
            Cek(rd.JumlahRincian > 0, $"Jendela Rekening Dipakai {rekPakai}: {rd.JumlahKegiatan} kegiatan, {rd.JumlahRincian} rincian");
            rd.Width = 720; rd.Height = 420; Tunggu();
            AuditTampilan.Periksa(rd, "rekening dipakai (kecil)");
            rd.Close();
            var rb = new DialogRekeningBaru("5", "RAB", "5.2.98.01") { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            rb.Show(); Tunggu();
            Render(rb, Path.Combine(folder, "rekening_baru.png"));
            AuditTampilan.Periksa(rb, "rekening baru");
            rb.Close();
            var sj = new SejarahWindow { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            sj.Show(); Tunggu();
            Render(sj, Path.Combine(folder, "sejarah.png"));
            AuditTampilan.Periksa(sj, "sejarah");
            Cek(sj.JumlahLangkah >= 1, $"Panel Sejarah: {sj.JumlahLangkah} langkah tampil");
            sj.Close();
            var tw = new TentangWindow { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            tw.Show(); Tunggu();
            Render(tw, Path.Combine(folder, "tentang.png"));
            AuditTampilan.Periksa(tw, "tentang");
            tw.Close();
            var dh = new DasarHukumWindow { Left = 0, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false };
            dh.Show(); Tunggu();
            Render(dh, Path.Combine(folder, "dasar_hukum.png"));
            AuditTampilan.Periksa(dh, "dasar hukum");
            dh.Close();
        }
        w.Close();
    }

    static void Render(Window w, string path)
    {
        var el = (FrameworkElement)w.Content;
        el.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(el.ActualWidth), (int)Math.Ceiling(el.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
            dc.DrawRectangle(new VisualBrush(el), null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
        }
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    /// <summary>Mencari TextBlock yang terlihat tetapi tidak mendapat ruang sebesar yang dibutuhkan.</summary>
    static void CekTerpotong(Window w, string halaman)
    {
        int n = 0;
        var contoh = new List<string>();
        foreach (var tb in UiBantu.Turunan<TextBlock>(w))
        {
            if (!tb.IsVisible || string.IsNullOrWhiteSpace(tb.Text) || tb.ActualWidth < 1) continue;
            var m = tb.Margin;
            tb.Measure(new Size(tb.ActualWidth + m.Left + m.Right, double.PositiveInfinity));
            var perlu = new Size(Math.Max(0, tb.DesiredSize.Width - m.Left - m.Right), Math.Max(0, tb.DesiredSize.Height - m.Top - m.Bottom));
            if (perlu.Height > tb.ActualHeight + 1.5 || (tb.TextWrapping == TextWrapping.NoWrap && perlu.Width > tb.ActualWidth + 1.5))
            {
                n++;
                if (contoh.Count < 8) contoh.Add($"\"{(tb.Text.Length > 50 ? tb.Text[..50] + "…" : tb.Text)}\" perlu {perlu.Width:0}x{perlu.Height:0}, dapat {tb.ActualWidth:0}x{tb.ActualHeight:0}");
                continue;
            }
            // Kata yang dipotong di tengah karena kolom terlalu sempit (mis. "Volum|e")
            if (tb.TextWrapping != TextWrapping.NoWrap)
            {
                var tf = new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch);
                var lebar = tb.ActualWidth - tb.Padding.Left - tb.Padding.Right + 0.5;
                var dpi = VisualTreeHelper.GetDpi(tb).PixelsPerDip;
                foreach (var kata in tb.Text.Split(new[] { ' ', '/', '\\', '-', '\n', '(', ')' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var ft = new FormattedText(kata, Budaya.Id, FlowDirection.LeftToRight, tf, tb.FontSize, Brushes.Black, dpi);
                    if (ft.Width > lebar + 1.5)
                    {
                        n++;
                        if (contoh.Count < 8) contoh.Add($"kata \"{kata}\" terpotong (perlu {ft.Width:0}, dapat {lebar:0})");
                        break;
                    }
                }
            }
        }
        // Tombol yang (sebagian) berada di luar jendela dan tidak bisa digulir
        var akar = (FrameworkElement)w.Content;
        foreach (var b in UiBantu.Turunan<Button>(w))
        {
            if (!b.IsVisible || b.ActualWidth < 1 || UiBantu.Leluhur<ScrollViewer>(VisualTreeHelper.GetParent(b)) != null) continue;
            var r = b.TransformToAncestor(akar).TransformBounds(new Rect(0, 0, b.ActualWidth, b.ActualHeight));
            for (var p = VisualTreeHelper.GetParent(b) as FrameworkElement; p != null; p = VisualTreeHelper.GetParent(p) as FrameworkElement)
            {
                var rp = p.TransformToAncestor(akar).TransformBounds(new Rect(0, 0, p.ActualWidth, p.ActualHeight));
                if (r.Bottom > rp.Bottom + 1 || r.Right > rp.Right + 1)
                {
                    n++;
                    if (contoh.Count < 8) contoh.Add($"tombol \"{b.Content}\" terpotong oleh {p.GetType().Name} ({r.Bottom:0} > {rp.Bottom:0})");
                    break;
                }
                if (ReferenceEquals(p, akar)) break;
            }
        }
        Cek(n == 0, $"Teks terpotong di {halaman}: {n}" + (contoh.Count > 0 ? "\n        " + string.Join("\n        ", contoh) : ""));
    }
}
