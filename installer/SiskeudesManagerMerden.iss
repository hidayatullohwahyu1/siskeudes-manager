; Installer Siskeudes Manager Merden (Inno Setup 6)
; Buat dengan: powershell -ExecutionPolicy Bypass -File installer\buat-installer.ps1
#define NamaApp "Siskeudes Manager Merden"
#ifndef Versi
  #define Versi "1.11.0"
#endif
#define Exe "SiskeudesManagerMerden.exe"

[Setup]
AppId={{6C1E3B52-8F0A-4E1B-9D3C-5A7B2E4F9A11}
AppName={#NamaApp}
AppVersion={#Versi}
AppVerName={#NamaApp} {#Versi}
AppPublisher=Pemerintah Desa Merden
VersionInfoVersion={#Versi}
VersionInfoDescription=Installer {#NamaApp}
DefaultDirName={autopf}\{#NamaApp}
DefaultGroupName={#NamaApp}
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist\installer
OutputBaseFilename=Setup-SiskeudesManagerMerden-{#Versi}
SetupIconFile=..\src\RancangAPBDes\Assets\app.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#NamaApp}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
DisableWelcomePage=no
; Tutup aplikasi yang sedang berjalan sebelum file ditimpa saat pembaruan.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "id"; MessagesFile: "compiler:Default.isl"

; Teks wizard dalam Bahasa Indonesia (Inno Setup tidak menyertakan bahasa Indonesia secara resmi).
[Messages]
SetupAppTitle=Pemasangan
SetupWindowTitle=Pemasangan - %1
UninstallAppTitle=Penghapusan
UninstallAppFullTitle=Penghapusan %1
ButtonBack=< &Kembali
ButtonNext=&Lanjut >
ButtonInstall=&Pasang
ButtonOK=OK
ButtonCancel=Batal
ButtonYes=&Ya
ButtonNo=&Tidak
ButtonFinish=&Selesai
ButtonBrowse=&Telusuri...
ExitSetupTitle=Keluar dari Pemasangan
ExitSetupMessage=Pemasangan belum selesai. Jika keluar sekarang, program tidak akan terpasang.%n%nAnda dapat menjalankan pemasangan lagi nanti.%n%nKeluar dari Pemasangan?
WelcomeLabel1=Selamat datang di Pemasangan [name]
WelcomeLabel2=Program ini akan memasang [name/ver] di komputer Anda.%n%nTutup aplikasi lain sebelum melanjutkan.
WizardSelectDir=Pilih Lokasi Pemasangan
SelectDirDesc=Di mana [name] akan dipasang?
SelectDirLabel3=Pemasangan akan memasang [name] ke folder berikut.
SelectDirBrowseLabel=Klik Lanjut untuk melanjutkan. Untuk memilih folder lain, klik Telusuri.
DiskSpaceMBLabel=Dibutuhkan ruang kosong paling sedikit [mb] MB.
WizardSelectTasks=Pilih Tugas Tambahan
SelectTasksDesc=Tugas tambahan apa yang perlu dijalankan?
SelectTasksLabel2=Pilih tugas tambahan saat memasang [name], lalu klik Lanjut.
WizardReady=Siap Memasang
ReadyLabel1=Pemasangan siap memasang [name] di komputer Anda.
ReadyLabel2a=Klik Pasang untuk mulai, atau Kembali untuk meninjau pengaturan.
ReadyLabel2b=Klik Pasang untuk mulai memasang.
ReadyMemoDir=Lokasi pemasangan:
ReadyMemoTasks=Tugas tambahan:
WizardInstalling=Memasang
InstallingLabel=Mohon tunggu, [name] sedang dipasang di komputer Anda.
FinishedHeadingLabel=Pemasangan [name] Selesai
FinishedLabelNoIcons=[name] sudah terpasang di komputer Anda.
FinishedLabel=[name] sudah terpasang. Jalankan dari ikon di Start Menu atau Desktop.
ClickFinish=Klik Selesai untuk menutup Pemasangan.
StatusExtractFiles=Menyalin file...
StatusCreateIcons=Membuat ikon...
StatusUninstalling=Menghapus %1...
ConfirmUninstall=Hapus %1 beserta komponennya?%n%nFile data .apbdes di folder Dokumen TIDAK ikut dihapus.
UninstalledAll=%1 sudah dihapus dari komputer Anda.
PrivilegesRequiredOverrideTitle=Pilih Mode Pemasangan
PrivilegesRequiredOverrideInstruction=Pilih mode pemasangan
PrivilegesRequiredOverrideText1=%1 dapat dipasang untuk semua pengguna (perlu hak administrator) atau hanya untuk Anda.
PrivilegesRequiredOverrideText2=%1 dapat dipasang hanya untuk Anda atau untuk semua pengguna (perlu hak administrator).
PrivilegesRequiredOverrideAllUsers=Pasang untuk &semua pengguna
PrivilegesRequiredOverrideAllUsersRecommended=Pasang untuk &semua pengguna (disarankan)
PrivilegesRequiredOverrideCurrentUser=Pasang &hanya untuk saya
PrivilegesRequiredOverrideCurrentUserRecommended=Pasang &hanya untuk saya (disarankan)

[Tasks]
Name: "desktopicon"; Description: "Buat ikon di Desktop"; GroupDescription: "Ikon tambahan:"

[Files]
Source: "..\dist\SiskeudesManagerMerden\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NamaApp}"; Filename: "{app}\{#Exe}"
Name: "{group}\Hapus {#NamaApp}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#NamaApp}"; Filename: "{app}\{#Exe}"; Tasks: desktopicon

[Run]
; Segarkan cache ikon Windows agar ikon baru langsung tampil di taskbar/Start Menu.
Filename: "{sys}\ie4uinit.exe"; Parameters: "-show"; Flags: runhidden nowait skipifdoesntexist
Filename: "{app}\{#Exe}"; Description: "Jalankan {#NamaApp}"; Flags: nowait postinstall skipifsilent
