# Membangun installer Windows Siskeudes Manager Merden.
# Butuh: .NET SDK 10 dan Inno Setup 6 (https://jrsoftware.org/isinfo.php).
# Jalankan: powershell -ExecutionPolicy Bypass -File installer\buat-installer.ps1
$ErrorActionPreference = 'Stop'
$akar = Resolve-Path (Join-Path $PSScriptRoot '..')
$proyek = Join-Path $akar 'src\RancangAPBDes\RancangAPBDes.csproj'
$keluar = Join-Path $akar 'dist\SiskeudesManagerMerden'

$versi = ([xml](Get-Content $proyek)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
Write-Output "Versi $versi"

if (-not (Test-Path (Join-Path $akar 'src\RancangAPBDes\Assets\app.ico'))) { & (Join-Path $PSScriptRoot 'buat-ikon.ps1') }

dotnet publish $proyek -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $keluar -nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish gagal" }

$iscc = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 tidak ditemukan. Pasang dari https://jrsoftware.org/isinfo.php" }

& $iscc /Q "/DVersi=$versi" (Join-Path $PSScriptRoot 'SiskeudesManagerMerden.iss')
if ($LASTEXITCODE -ne 0) { throw "Inno Setup gagal" }
Get-ChildItem (Join-Path $akar 'dist\installer') -Filter "*$versi*.exe" | Select-Object Name, Length
