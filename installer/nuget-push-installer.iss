; Inno Setup script for NuGet-Devops-Push-Tool

[Setup]
AppName=NuGet Devops Push Tool
AppVersion=1.0
DefaultDirName={pf}\NuGet Devops Push Tool
DefaultGroupName=NuGet Devops Push Tool
OutputBaseFilename=NuGet-Devops-Push-Tool-Installer
Compression=lzma
SolidCompression=yes

[Files]
Source: "..\publish\windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\NuGet Devops Push Tool"; Filename: "{app}\NuGet-Devops-Push-Tool.exe"

[Run]
Filename: "{app}\NuGet-Devops-Push-Tool.exe"; Description: "Launch NuGet Devops Push Tool"; Flags: nowait postinstall skipifsilent
