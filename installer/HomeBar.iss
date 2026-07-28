#ifndef MyAppVersion
  #define MyAppVersion "1.0.7"
#endif

[Setup]
AppId={{A917342A-439E-4A59-9C52-B45E0A5B1127}
AppName=Home Bar
AppVersion={#MyAppVersion}
AppPublisher=Home Bar contributors
AppPublisherURL=https://github.com/crowsley/homebar
AppSupportURL=https://github.com/crowsley/homebar/issues
AppUpdatesURL=https://github.com/crowsley/homebar/releases
DefaultDirName={autopf}\Home Bar
DefaultGroupName=Home Bar
DisableProgramGroupPage=yes
OutputDir=..\artifacts\installer
OutputBaseFilename=HomeBar-Setup-{#MyAppVersion}
SetupIconFile=..\src\HomeBar\Assets\HomeBar.ico
UninstallDisplayIcon={app}\HomeBar.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
VersionInfoVersion={#MyAppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &Desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "startup"; Description: "Start Home Bar when I sign in"; GroupDescription: "Startup:"

[Files]
Source: "..\artifacts\release\HomeBar.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\artifacts\release\HomeBar.pdb"; DestDir: "{app}"; Flags: ignoreversion
Source: "Sign-LocalDevelopment.ps1"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{group}\Home Bar"; Filename: "{app}\HomeBar.exe"
Name: "{autodesktop}\Home Bar"; Filename: "{app}\HomeBar.exe"; Tasks: desktopicon
Name: "{userstartup}\Home Bar"; Filename: "{app}\HomeBar.exe"; Tasks: startup

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{tmp}\Sign-LocalDevelopment.ps1"" -InstallPath ""{app}"""; Flags: runhidden waituntilterminated
Filename: "{app}\HomeBar.exe"; Description: "Launch Home Bar"; Flags: nowait postinstall
