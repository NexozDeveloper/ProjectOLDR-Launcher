; Inno Setup script for Project OLDR (English US).
; Requires Inno Setup 6.3 or newer: https://jrsoftware.org/isinfo.php
;
; Build order:
;   1. dotnet publish Project_OLDR/Project_OLDR.csproj -c Release
;   2. Compile this script (Inno Setup Compiler, or: iscc installer\ProjectOLDR.iss)
; The installer is written to installer\Output\OLDR-Setup-<version>.exe

#define MyAppName "Project OLDR"
#define MyAppVersion "3.8.0"
#define MyAppPublisher "OLDR Team"
#define MyAppURL "https://github.com/NexozDeveloper/ProjectOLDR-Launcher"
#define MyAppExeName "ProjectOLDR.exe"
#define RepoRoot ".."
#define PublishDir "..\Project_OLDR\bin\Release\net10.0-windows\win-x64\publish"

[Setup]
; Keep this GUID forever, it is how Windows recognizes upgrades of the same app.
AppId={{44CD0AFF-B3C7-424C-9E41-D67F2D352D2F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#MyAppVersion}
VersionInfoCompany={#MyAppPublisher}
VersionInfoProductName={#MyAppName}
AppCopyright=Copyright (C) 2026 Nexoz

; The launcher expects to live in %AppData%\Nexoz, so the folder is fixed and no admin rights are needed.
DefaultDirName={userappdata}\Nexoz
DisableDirPage=yes
DisableProgramGroupPage=yes
DefaultGroupName={#MyAppName}
PrivilegesRequired=lowest
UsePreviousAppDir=yes

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Close a running launcher during install and upgrade.
CloseApplications=yes
CloseApplicationsFilter={#MyAppExeName}
RestartApplications=no

LicenseFile={#RepoRoot}\LICENSE
SetupIconFile={#RepoRoot}\Project_OLDR\assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
WizardStyle=modern
Compression=lzma2/ultra64
SolidCompression=yes
OutputDir=Output
OutputBaseFilename=OLDR-Setup-{#MyAppVersion}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "{#PublishDir}\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; The launcher can also create its own desktop shortcut, so remove that one too.
Type: files; Name: "{autodesktop}\{#MyAppName}.lnk"

[Code]
// Ask before removing user data on uninstall. The default answer is No, so game files are kept.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Answer: Integer;
begin
  if (CurUninstallStep = usPostUninstall) and (not UninstallSilent()) then
  begin
    Answer := MsgBox(
      'Do you also want to delete your game files, settings, themes and saved login?' + #13#10 + #13#10 +
      'Choose No to keep them in case you reinstall Project OLDR later.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2);

    if Answer = IDYES then
    begin
      DelTree(ExpandConstant('{app}'), True, True, True);
      DelTree(ExpandConstant('{userappdata}\ProjectOLDR'), True, True, True);
    end;
  end;
end;
