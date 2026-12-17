; Inno Setup script for the Windows installer.
; Built by .github/workflows/release.yml after Windows/build.py has compiled the app.
#ifndef AppVersion
  #define AppVersion "1.8.0"
#endif

[Setup]
AppId={{6F7C2E2A-4B1D-4C8E-9A57-3D2B8E5A1F10}
AppName=StarFM Riga Player
AppVersion={#AppVersion}
AppPublisher=StarFM Riga Player contributors
AppPublisherURL=https://github.com/andrewxeg/starfm-riga-player
AppSupportURL=https://github.com/andrewxeg/starfm-riga-player/issues
; Per-user install: the app keeps its Data folder beside the .exe, so it must
; live somewhere the user can write. No administrator rights are needed.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\StarFM Riga
DefaultGroupName=StarFM Riga
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=StarFM-Riga-Setup-{#AppVersion}
SetupIconFile=..\Windows\StarFM.ico
UninstallDisplayIcon={app}\StarFMNotifier.exe
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start StarFM Riga when I sign in to Windows"; Flags: unchecked

[Files]
Source: "..\Windows\StarFMNotifier.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\Microsoft.Web.WebView2.WinForms.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\StarFM.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\logo.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\docs\USER-GUIDE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\Windows\Player\*"; Excludes: "*.test.js"; DestDir: "{app}\Player"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\StarFM Riga"; Filename: "{app}\StarFMNotifier.exe"
Name: "{group}\Uninstall StarFM Riga"; Filename: "{uninstallexe}"
Name: "{userdesktop}\StarFM Riga"; Filename: "{app}\StarFMNotifier.exe"; Tasks: desktopicon
Name: "{userstartup}\StarFM Riga"; Filename: "{app}\StarFMNotifier.exe"; Tasks: startup

[Run]
Filename: "{app}\StarFMNotifier.exe"; Description: "Start StarFM Riga now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C taskkill /IM StarFMNotifier.exe /F"; Flags: runhidden; RunOnceId: "StopStarFM"

[UninstallDelete]
; Settings, history and caches. Removed so an uninstall leaves nothing behind.
Type: filesandordirs; Name: "{app}\Data"
