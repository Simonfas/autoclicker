#ifndef AppVersion
  #error AppVersion must be passed by package.ps1
#endif
[Setup]
AppId={{B1E5B05D-3D21-45E6-91AD-1FAAD4CA06E3}
AppName=SF Autoclicker
AppVersion={#AppVersion}
AppPublisher=SF Autoclicker
DefaultDirName={localappdata}\Programs\SF Autoclicker
DefaultGroupName=SF Autoclicker
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=SF-Autoclicker-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0
AppMutex=Local\SF.Autoclicker.SingleInstance
CloseApplications=yes
RestartApplications=no
UninstallDisplayIcon={app}\sf-autoclicker.exe
VersionInfoVersion={#AppVersion}.0
#ifdef SignedBuild
SignTool=sfSign
SignedUninstaller=yes
#endif
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "danish"; MessagesFile: "compiler:Languages\Danish.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "..\sf-autoclicker.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\release-repository.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\sf-autoclicker-cli.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\QUICKSTART.md"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\SF Autoclicker"; Filename: "{app}\sf-autoclicker.exe"
Name: "{autodesktop}\SF Autoclicker"; Filename: "{app}\sf-autoclicker.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\sf-autoclicker.exe"; Description: "{cm:LaunchProgram,SF Autoclicker}"; Flags: nowait postinstall skipifsilent runasoriginaluser
[Registry]
; Remove this application's optional Windows-start entry on uninstall; leave user profiles intact.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "SF Autoclicker"; Flags: uninsdeletevalue dontcreatekey
