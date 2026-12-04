using System.Text.RegularExpressions;

namespace RancangAPBDes.Core;

/// <summary>Menambah kode rekening rincian (4 tingkat) beserta induknya yang belum ada, langsung dari pengisian RAB/RAP.</summary>
public static class RekeningBaru
{
    static readonly Regex Pola = new(@"^\d(\.\d{1,2}){3}$");

    /// <summary>Kode induk (tingkat 2 dan 3) yang belum ada di referensi, mis. "5.2.9".</summary>
    public static List<string> IndukHilang(Referensi r, string kode)
    {
        var s = Batas.Kode(kode).Split('.');
        var hasil = new List<string>();
        for (int n = 2; n <= Math.Min(3, s.Length - 1); n++)
        {
            var k = string.Join('.', s.Take(n));
            if (!r.Rekening.Any(x => x.Kode == k)) hasil.Add(k);
        }
        return hasil;
    }

    public static string NamaTingkat(string kode) => kode.Split('.').Length switch { 1 => "Akun", 2 => "Kelompok", 3 => "Jenis", _ => "Objek" };

    /// <summary>
    /// Periksa isian; bila valid, kembalikan rekening yang perlu ditambahkan (induk yang hilang + rinciannya).
    /// Kode objek ditulis 2 digit (5.2.1.9 → 5.2.1.09).
    /// </summary>
    public static string? Periksa(Referensi r, string awalan, string kodeMentah, string nama, IReadOnlyDictionary<string, string> namaInduk, out string kode, out List<RefRekening> tambah)
    {
        tambah = new();
        kode = Batas.Kode(kodeMentah).Replace(" ", "");
        if (!Pola.IsMatch(kode)) return "Kode harus 4 tingkat angka, contoh 5.2.1.99.";
        var s = kode.Split('.');
        s[3] = s[3].PadLeft(2, '0');
        kode = string.Join('.', s);
        if (!Batas.Cocok(kode, awalan)) return $"Kode untuk bagian ini harus diawali {awalan}.";
        var k0 = kode;
        var ada = r.Rekening.FirstOrDefault(x => x.Kode == k0);
        if (ada != null) return $"Kode {kode} sudah ada ({ada.Nama}). Pilih dari daftar.";
        if (string.IsNullOrWhiteSpace(nama)) return "Nama rekening belum diisi.";
        foreach (var k in IndukHilang(r, kode))
        {
            if (!namaInduk.TryGetValue(k, out var n) || string.IsNullOrWhiteSpace(n)) return $"{NamaTingkat(k)} {k} belum ada di referensi — isi namanya.";
            tambah.Add(new RefRekening { Kode = k, Nama = n.Trim() });
        }
        tambah.Add(new RefRekening { Kode = kode, Nama = nama.Trim() });
        return null;
    }

    /// <summary>Simpan ke referensi (urut kode) dan perbarui daftar pilihan.</summary>
    public static void Simpan(AppState s, IEnumerable<RefRekening> tambah)
    {
        foreach (var x in tambah)
        {
            var list = s.Referensi.Rekening;
            int i = 0;
            while (i < list.Count && KodeComparer.Instance.Compare(list[i].Kode, x.Kode) < 0) i++;
            list.Insert(i, x);
        }
        s.PerbaruiDaftarReferensi();
    }
}
