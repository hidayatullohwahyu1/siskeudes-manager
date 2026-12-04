# Siskeudes Manager Merden

![ikon](src/RancangAPBDes/Assets/app-256.png)

Aplikasi desktop Windows untuk **menyusun dan mensimulasikan perencanaan & penganggaran desa** saat musyawarah,
sebelum data diinput dan di-posting di Siskeudes resmi.

- Offline penuh, satu file data `.apbdes` (SQLite) yang mudah dibawa.
- Struktur dan istilah mengikuti Siskeudes (Bidang, Sub Bidang, Kegiatan, Paket, RAP/RAB, Sumberdana).
- Beberapa skenario per tahun anggaran, bisa dibandingkan dan dikunci (Posting).
- Laporan cetak/PDF dan ekspor Excel, termasuk daftar siap input ke Siskeudes.
- Ekspor buku kerja "APP APBDes": BERANDA (dashboard + menu navigasi), Ringkasan, Tracking Triwulan, RAB per kegiatan
  (Semula/Menjadi/Realisasi), Pendapatan & Pembiayaan — rekap memakai rumus Excel.
- Perubahan APBDes di tengah tahun yang tertaut ke APBDes Semula: Beranda menghitung otomatis Semula/Menjadi,
  kegiatan baru/berubah, dan kecukupan dana per sumber dana.
- APBDes tahun baru dengan memilih kode rekening yang dibawa.
- Referensi kegiatan resmi lengkap (±300 kode Bidang 1–5) tersimpan di aplikasi untuk setiap tahun anggaran.
- Tidak mencakup penatausahaan (SPP, pencairan, dll.) dan pembukuan — itu tetap di Siskeudes.

Aplikasi ini **bukan** produk resmi BPKP/Kemendagri dan tidak terhubung ke Siskeudes.

## Build

Butuh .NET SDK 10.

```bash
dotnet build src/RancangAPBDes
```

## Installer Windows

Butuh juga [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
powershell -ExecutionPolicy Bypass -File installer\buat-installer.ps1
```

Hasil: `dist\installer\Setup-SiskeudesManagerMerden-<versi>.exe` (Windows 10/11 64-bit, bisa dipasang tanpa hak admin).
Ikon dibuat ulang dengan `installer\buat-ikon.ps1`. File data tetap di `Dokumen\Rancang APBDes`.

## Uji otomatis

```bash
SiskeudesManagerMerden.exe --uji "C:\folder-hasil-uji"
```

Mengisi data contoh, menguji simpan/batalkan/skenario/ekspor/laporan, lalu memotret setiap halaman di beberapa
ukuran layar dan memeriksa teks yang terpotong. Hasil di `hasil.txt`.

Rancangan dan catatan alur kerja: [ALUR_KERJA_SISKEUDES.md](ALUR_KERJA_SISKEUDES.md).
