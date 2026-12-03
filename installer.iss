[Setup]
AppId=PoniKu
AppName=PoniKu
AppVersion=1.0.0
DefaultDirName={localappdata}\Programs\PoniKu
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
OutputDir=installer
OutputBaseFilename=PoniKu-Setup
SetupIconFile=poni.ico
UninstallDisplayIcon={app}\PoniKu.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
AppMutex=PoniKuMutex

[Files]
Source: "hasil\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Tasks]
Name: "desktop"; Description: "Buat ikon di Desktop"
Name: "otomatis"; Description: "Jalankan PoniKu otomatis saat laptop menyala"

[Icons]
Name: "{userprograms}\PoniKu"; Filename: "{app}\PoniKu.exe"
Name: "{userdesktop}\PoniKu"; Filename: "{app}\PoniKu.exe"; Tasks: desktop
Name: "{userstartup}\PoniKu"; Filename: "{app}\PoniKu.exe"; Tasks: otomatis

[Run]
Filename: "{app}\PoniKu.exe"; Description: "Jalankan PoniKu sekarang"; Flags: nowait postinstall skipifsilent
