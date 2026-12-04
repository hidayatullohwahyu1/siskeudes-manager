# Membuat ikon aplikasi Siskeudes Manager Merden (app.ico multi-ukuran + PNG pratinjau).
# Jalankan: powershell -ExecutionPolicy Bypass -File installer\buat-ikon.ps1
param([string]$Keluar = (Join-Path $PSScriptRoot "..\src\RancangAPBDes\Assets"))

Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $Keluar | Out-Null

function Get-Bulat([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-Ikon([int]$n) {
    $bmp = New-Object System.Drawing.Bitmap $n, $n, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)
    $s = $n / 256.0

    # Latar: kotak membulat, gradasi hijau tua -> hijau zamrud (warna pemerintahan desa).
    $m = [Math]::Max(1, 8 * $s)
    $latar = Get-Bulat $m $m ($n - 2 * $m) ($n - 2 * $m) (56 * $s)
    $gr = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, 0)), ([System.Drawing.PointF]::new($n, $n)),
        ([System.Drawing.Color]::FromArgb(255, 0x0F, 0x5A, 0x2E)), ([System.Drawing.Color]::FromArgb(255, 0x1F, 0x9D, 0x6B))
    $g.FillPath($gr, $latar)
    # Kilau halus di bagian atas.
    $kilau = Get-Bulat $m $m ($n - 2 * $m) (($n - 2 * $m) * 0.5) (56 * $s)
    $gk = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, $m)), ([System.Drawing.PointF]::new(0, $n * 0.55)),
        ([System.Drawing.Color]::FromArgb(46, 255, 255, 255)), ([System.Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillPath($gk, $kilau)

    # Lembar anggaran putih.
    $dx = 58 * $s; $dy = 46 * $s; $dw = 140 * $s; $dh = 168 * $s
    $doc = Get-Bulat $dx $dy $dw $dh (18 * $s)
    if ($n -ge 48) {
        $bayang = Get-Bulat ($dx + 6 * $s) ($dy + 8 * $s) $dw $dh (18 * $s)
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(60, 0, 40, 20))), $bayang)
    }
    $g.FillPath([System.Drawing.Brushes]::White, $doc)

    $hijau = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 0x1B, 0x7A, 0x45))
    $muda = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 0xBF, 0xE3, 0xCD))
    if ($n -ge 32) {
        # Garis judul.
        $g.FillPath($muda, (Get-Bulat ($dx + 22 * $s) ($dy + 22 * $s) (96 * $s) (12 * $s) (6 * $s)))
    }
    # Grafik batang naik (anggaran tersusun).
    $tinggi = @(46, 74, 104)
    for ($i = 0; $i -lt 3; $i++) {
        $bw = 26 * $s; $bx = $dx + (22 + $i * 36) * $s; $bh = $tinggi[$i] * $s; $by = $dy + $dh - 20 * $s - $bh
        $g.FillPath($hijau, (Get-Bulat $bx $by $bw $bh ([Math]::Max(1, 5 * $s))))
    }

    # Lencana emas bertanda centang (APBDes seimbang).
    $cr = 46 * $s; $cx = $n - 62 * $s; $cy = $n - 62 * $s
    $emas = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new($cx - $cr, $cy - $cr)), ([System.Drawing.PointF]::new($cx + $cr, $cy + $cr)),
        ([System.Drawing.Color]::FromArgb(255, 0xFF, 0xD5, 0x4F)), ([System.Drawing.Color]::FromArgb(255, 0xF2, 0x9A, 0x0E))
    $tepi = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([Math]::Max(1.5, 7 * $s))
    $g.FillEllipse($emas, $cx - $cr, $cy - $cr, 2 * $cr, 2 * $cr)
    $g.DrawEllipse($tepi, $cx - $cr, $cy - $cr, 2 * $cr, 2 * $cr)
    $pc = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([Math]::Max(1.5, 11 * $s))
    $pc.StartCap = 'Round'; $pc.EndCap = 'Round'; $pc.LineJoin = 'Round'
    $g.DrawLines($pc, [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($cx - 20 * $s, $cy + 1 * $s),
        [System.Drawing.PointF]::new($cx - 5 * $s, $cy + 16 * $s),
        [System.Drawing.PointF]::new($cx + 22 * $s, $cy - 14 * $s)))
    $g.Dispose()
    return $bmp
}

$ukuran = 256, 128, 64, 48, 40, 32, 24, 20, 16

# Entri DIB (BMP 32-bit + AND mask) untuk ukuran < 256: dibaca semua komponen Windows, termasuk ikon jendela
# WPF dan taskbar. Hanya 256 px yang memakai PNG (format standar ikon besar).
function Get-Dib([System.Drawing.Bitmap]$bmp) {
    $n = $bmp.Width
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $ms
    $w.Write([UInt32]40); $w.Write([Int32]$n); $w.Write([Int32]($n * 2)); $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]0); $w.Write([UInt32]0); $w.Write([Int32]0); $w.Write([Int32]0); $w.Write([UInt32]0); $w.Write([UInt32]0)
    for ($y = $n - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $n; $x++) { $c = $bmp.GetPixel($x, $y); $w.Write([byte]$c.B); $w.Write([byte]$c.G); $w.Write([byte]$c.R); $w.Write([byte]$c.A) }
    }
    $stride = [int]([Math]::Ceiling($n / 32.0) * 4)
    for ($y = $n - 1; $y -ge 0; $y--) {
        $baris = New-Object byte[] $stride
        for ($x = 0; $x -lt $n; $x++) { if ($bmp.GetPixel($x, $y).A -eq 0) { $baris[[int][Math]::Floor($x / 8)] = $baris[[int][Math]::Floor($x / 8)] -bor (0x80 -shr ($x % 8)) } }
        $w.Write($baris)
    }
    $w.Flush()
    return $ms.ToArray()
}

$png = @()
foreach ($n in $ukuran) {
    $b = New-Ikon $n
    if ($n -eq 256) {
        $ms = New-Object System.IO.MemoryStream
        $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $b.Save((Join-Path $Keluar "app-256.png"), [System.Drawing.Imaging.ImageFormat]::Png)
        $data = $ms.ToArray()
    }
    else { $data = Get-Dib $b }
    $b.Dispose()
    $png += , @($n, $data)
}

# Susun file .ico.
$fs = [System.IO.File]::Create((Join-Path $Keluar "app.ico"))
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$png.Count)
$offset = 6 + 16 * $png.Count
foreach ($e in $png) {
    $n = $e[0]; $data = $e[1]
    $w.Write([byte]($(if ($n -ge 256) { 0 } else { $n }))); $w.Write([byte]($(if ($n -ge 256) { 0 } else { $n })))
    $w.Write([byte]0); $w.Write([byte]0); $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$data.Length); $w.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($e in $png) { $w.Write([byte[]]$e[1]) }
$w.Close()
Write-Output "Ikon dibuat: $(Join-Path $Keluar 'app.ico')"
