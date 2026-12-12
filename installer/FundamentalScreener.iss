; FundamentalScreener Inno Setup Installer Script
; Copyright (c) 2026 Bhushan Kamble

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

[Setup]
AppId={{7E8E6F8D-4B7A-4F62-9E15-9E41D5F4A201}
AppName=Indian Stock Fundamental Screener
AppVersion={#AppVersion}
AppPublisher=Bhushan Kamble
AppPublisherURL=https://github.com/bhushankamble/FundamentalScreener
DefaultDirName={autopf}\FundamentalScreener
DefaultGroupName=FundamentalScreener
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename=FundamentalScreener-Setup-v{#AppVersion}
SetupIconFile=..\src\FundamentalScreener.Presentation.Wpf\Assets\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\FundamentalScreener.Presentation.Wpf.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Indian Stock Fundamental Screener"; Filename: "{app}\FundamentalScreener.Presentation.Wpf.exe"
Name: "{group}\{cm:UninstallProgram,Indian Stock Fundamental Screener}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Indian Stock Fundamental Screener"; Filename: "{app}\FundamentalScreener.Presentation.Wpf.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\FundamentalScreener.Presentation.Wpf.exe"; Description: "{cm:LaunchProgram,Indian Stock Fundamental Screener}"; Flags: nowait postinstall skipifsilent
