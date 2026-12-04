using System.IO;
using ClosedXML.Excel;

namespace RancangAPBDes.Core;

/// <summary>
/// Ekspor seluruh referensi kode (rekening APB Desa, bidang/sub bidang/kegiatan, sumber dana, satuan) ke Excel.
/// Kolom Kode dan Uraian berdampingan sehingga file ini bisa diimpor kembali lewat Parameter › Impor dari Excel.
/// </summary>
public static class EksporReferensi
{
    static readonly XLColor Hijau = XLColor.FromHtml("#1B5E20");
    static readonly XLColor Tingkat1 = XLColor.FromHtml("#DCEBDD");
    static readonly XLColor Tingkat2 = XLColor.FromHtml("#EEF5EF");

    public static string NamaTingkatRekening(string kode) => kode.Split('.').Length switch
    {
        1 => "Akun", 2 => "Kelompok", 3 => "Jenis", _ => "Objek (rincian)"
    };

    public static void Simpan(string path, Referensi r, DataDesa desa)
    {
        using var wb = new XLWorkbook();
        wb.Style.Font.FontName = "Calibri";
        wb.Style.Font.FontSize = 11;
        var desaTeks = string.IsNullOrWhiteSpace(desa.NamaDesa) ? "" : desa.NamaDesa.Trim().StartsWith("Desa ", StringComparison.OrdinalIgnoreCase) ? $" — {desa.NamaDesa.Trim()}" : $" — Desa {desa.NamaDesa.Trim()}";

        // Rekening APB Desa
        var ws = wb.AddWorksheet("Rekening APB Desa");
        Judul(ws, $"DAFTAR KODE REKENING APB DESA{desaTeks.ToUpperInvariant()}", 3);
        Kepala(ws, 3, "KODE REKENING", "URAIAN", "TINGKAT");
        int b = 4;
        foreach (var x in r.Rekening.OrderBy(x => x.Kode, KodeComparer.Instance))
        {
            var seg = x.Kode.Split('.').Length;
            ws.Cell(b, 1).Value = x.Kode;
            ws.Cell(b, 2).Value = x.Nama;
            ws.Cell(b, 3).Value = NamaTingkatRekening(x.Kode);
            ws.Cell(b, 2).Style.Alignment.Indent = Math.Max(0, seg - 1);
            if (seg <= 2) { ws.Range(b, 1, b, 3).Style.Font.Bold = true; ws.Range(b, 1, b, 3).Style.Fill.BackgroundColor = seg == 1 ? Tingkat1 : Tingkat2; }
            else if (seg == 3) ws.Range(b, 1, b, 2).Style.Font.Bold = true;
            b++;
        }
        Rapikan(ws, 3, b - 1, 3, 16, 70, 16);
        Catatan(ws, b + 1, $"{r.Rekening.Count} kode, {r.Rekening.Count(x => x.Kode.Split('.').Length == 4)} di antaranya kode rincian (4 tingkat) yang dipakai di RAP/RAB.");

        // Bidang, Sub Bidang, Kegiatan
        ws = wb.AddWorksheet("Bidang & Kegiatan");
        Judul(ws, $"DAFTAR BIDANG, SUB BIDANG DAN KEGIATAN{desaTeks.ToUpperInvariant()}", 3);
        Kepala(ws, 3, "KODE", "URAIAN", "TINGKAT");
        b = 4;
        var subs = r.SubBidang.Select(x => x.Kode).Union(r.Kegiatan.Select(k => k.KodeSubBidang)).Where(x => x != "").Distinct().ToList();
        var bidangs = r.Bidang.Select(x => x.Kode).Union(subs.Select(s => s.Split('.')[0])).Distinct().OrderBy(x => x, KodeComparer.Instance);
        foreach (var bid in bidangs)
        {
            ws.Cell(b, 1).Value = bid; ws.Cell(b, 2).Value = r.Bidang.FirstOrDefault(x => x.Kode == bid)?.Nama ?? ""; ws.Cell(b, 3).Value = "Bidang";
            ws.Range(b, 1, b, 3).Style.Font.Bold = true; ws.Range(b, 1, b, 3).Style.Fill.BackgroundColor = Tingkat1;
            b++;
            foreach (var sub in subs.Where(s => s.Split('.')[0] == bid).OrderBy(x => x, KodeComparer.Instance))
            {
                ws.Cell(b, 1).Value = sub; ws.Cell(b, 2).Value = r.SubBidang.FirstOrDefault(x => x.Kode == sub)?.Nama ?? ""; ws.Cell(b, 3).Value = "Sub Bidang";
                ws.Cell(b, 2).Style.Alignment.Indent = 1;
                ws.Range(b, 1, b, 3).Style.Font.Bold = true; ws.Range(b, 1, b, 3).Style.Fill.BackgroundColor = Tingkat2;
                b++;
                foreach (var k in r.Kegiatan.Where(k => k.KodeSubBidang == sub).OrderBy(k => k.Kode, KodeComparer.Instance))
                {
                    ws.Cell(b, 1).Value = k.Kode; ws.Cell(b, 2).Value = k.Nama; ws.Cell(b, 3).Value = "Kegiatan";
                    ws.Cell(b, 2).Style.Alignment.Indent = 2;
                    b++;
                }
            }
        }
        Rapikan(ws, 3, b - 1, 3, 12, 80, 14);
        Catatan(ws, b + 1, $"{r.Bidang.Count} bidang, {r.SubBidang.Count} sub bidang, {r.Kegiatan.Count} kegiatan.");

        // Sumber dana & satuan
        ws = wb.AddWorksheet("Sumber Dana");
        Judul(ws, "DAFTAR SUMBER DANA", 2);
        Kepala(ws, 3, "KODE", "SUMBER DANA");
        b = 4;
        foreach (var x in r.SumberDana) { ws.Cell(b, 1).Value = x.Kode; ws.Cell(b, 2).Value = x.Nama; b++; }
        Rapikan(ws, 3, b - 1, 2, 12, 50);

        ws = wb.AddWorksheet("Satuan");
        Judul(ws, "DAFTAR SATUAN", 1);
        Kepala(ws, 3, "SATUAN");
        b = 4;
        foreach (var x in r.Satuan.OrderBy(x => x.Nama, StringComparer.OrdinalIgnoreCase)) { ws.Cell(b, 1).Value = x.Nama; b++; }
        Rapikan(ws, 3, b - 1, 1, 24);

        var tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) wb.SaveAs(fs);
        File.Move(tmp, path, overwrite: true);
    }

    static void Judul(IXLWorksheet ws, string teks, int kolom)
    {
        ws.Cell(1, 1).Value = teks;
        var g = ws.Range(1, 1, 1, kolom).Merge();
        g.Style.Font.Bold = true; g.Style.Font.FontSize = 13; g.Style.Font.FontColor = Hijau;
        ws.Cell(2, 1).Value = $"Dicetak {DateTime.Now:dd MMMM yyyy} dari Siskeudes Manager Merden";
        ws.Cell(2, 1).Style.Font.Italic = true; ws.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#555555");
    }

    static void Kepala(IXLWorksheet ws, int r, params string[] judul)
    {
        for (int i = 0; i < judul.Length; i++) ws.Cell(r, i + 1).Value = judul[i];
        var g = ws.Range(r, 1, r, judul.Length);
        g.Style.Font.Bold = true; g.Style.Font.FontColor = XLColor.White; g.Style.Fill.BackgroundColor = Hijau;
        g.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    static void Rapikan(IXLWorksheet ws, int barisKepala, int akhir, int kolom, params double[] lebar)
    {
        for (int i = 0; i < lebar.Length; i++) ws.Column(i + 1).Width = lebar[i];
        if (akhir > barisKepala)
        {
            var isi = ws.Range(barisKepala, 1, akhir, kolom);
            isi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin; isi.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            isi.Style.Border.InsideBorderColor = XLColor.FromHtml("#C8D0CA");
            isi.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            ws.Range(barisKepala, 1, akhir, kolom).SetAutoFilter();
        }
        ws.Column(1).Style.NumberFormat.Format = "@";
        if (kolom >= 2) ws.Column(2).Style.Alignment.WrapText = true;
        ws.SheetView.FreezeRows(barisKepala);
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.SetRowsToRepeatAtTop(barisKepala, barisKepala);
    }

    static void Catatan(IXLWorksheet ws, int r, string teks)
    {
        ws.Cell(r, 1).Value = teks;
        ws.Cell(r, 1).Style.Font.Italic = true;
    }
}
