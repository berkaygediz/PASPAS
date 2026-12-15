#ifndef MyArch
  #define MyArch "win-x64"
#endif
#ifndef MyVersion
  #define MyVersion "2.2.0.0"
#endif

#if MyArch == "win-x86"
  #define ArchAllowed "x86"
#elif MyArch == "win-arm64"
  #define ArchAllowed "arm64"
#else
  #define ArchAllowed "x64"
#endif

[Setup]
AppId=PASPAS
AppName=PASPAS
AppVersion={#MyVersion}
AppPublisher=Berkay Gediz
AppPublisherURL=https://github.com/berkaygediz/PASPAS
AppSupportURL=https://github.com/berkaygediz/PASPAS/issues
AppUpdatesURL=https://github.com/berkaygediz/PASPAS/releases
DefaultDirName={localappdata}\Programs\PASPAS
DefaultGroupName=PASPAS
UninstallDisplayIcon={app}\PASPAS.exe
LicenseFile=LICENSE
SetupIconFile=Assets\paspas.ico
CloseApplications=yes
Compression=lzma2
SolidCompression=yes
OutputDir=.
OutputBaseFilename=PASPAS-{#MyVersion}-Setup-{#MyArch}
PrivilegesRequired=lowest
ArchitecturesAllowed={#ArchAllowed}
ArchitecturesInstallIn64BitMode=x64 arm64
VersionInfoVersion={#MyVersion}
VersionInfoProductVersion={#MyVersion}
VersionInfoDescription=PASPAS Installer
VersionInfoProductName=PASPAS
VersionInfoCompany=Berkay Gediz

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs

[Icons]
Name: "{group}\PASPAS"; Filename: "{app}\PASPAS.exe"
Name: "{group}\{cm:UninstallProgram,PASPAS}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\PASPAS"; Filename: "{app}\PASPAS.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\PASPAS.exe"; Description: "{cm:LaunchProgram,PASPAS}"; Flags: nowait postinstall skipifsilent
