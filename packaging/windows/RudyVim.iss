#define ProjectRoot AddBackslash(SourcePath) + "..\..\"
#define AppOutput ProjectRoot + "dist\windows-x64\"
[Setup]
AppId={{A073E84A-4AA4-4464-9367-FF6E46A76ABA}
AppName=RudyVim C# Rewrite
AppVersion=0.1.0
DefaultDirName={localappdata}\Programs\RudyVim
DefaultGroupName=RudyVim
OutputDir={#ProjectRoot + "dist\installers"}
OutputBaseFilename=RudyVim-CSharp-0.1-Windows-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\RudyVim.exe

[Files]
Source: "{#AppOutput}*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\RudyVim"; Filename: "{app}\RudyVim.exe"; WorkingDir: "{userdocs}"
Name: "{autodesktop}\RudyVim"; Filename: "{app}\RudyVim.exe"; Tasks: desktopicon

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Run]
Filename: "{app}\RudyVim.exe"; Description: "Launch RudyVim"; Flags: nowait postinstall skipifsilent
