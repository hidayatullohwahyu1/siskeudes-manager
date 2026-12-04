; Installer Siskeudes Manager Merden (Inno Setup 6)
; Buat: installer\buat-installer.ps1
#define NamaApp "Siskeudes Manager Merden"
#define Versi "1.11.0"
#define Exe "SiskeudesManagerMerden.exe"

[Setup]
AppId={{6C1E3B52-8F0A-4E1B-9D3C-5A7B2E4F9A11}
AppName={#NamaApp}
AppVersion={#Versi}
AppPublisher=Pemerintah Desa Merden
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
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Buat ikon di Desktop"; GroupDescription: "Ikon tambahan:"

[Files]
Source: "..\dist\SiskeudesManagerMerden\{#Exe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#NamaApp}"; Filename: "{app}\{#Exe}"
Name: "{group}\Hapus {#NamaApp}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#NamaApp}"; Filename: "{app}\{#Exe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Exe}"; Description: "Jalankan {#NamaApp}"; Flags: nowait postinstall skipifsilent
