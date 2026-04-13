; Free Screen Recorder — Inno Setup Installer Script
; Разработка: ASTAR IT (https://astar-it.com)
;
; Сборка установщика:
;   1. dotnet publish (см. build-release.ps1)
;   2. ISCC.exe installer\setup.iss
;
; Требования: Inno Setup 6+ (https://jrsoftware.org/isinfo.php)

#define MyAppName "Free Screen Recorder"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "ASTAR IT"
#define MyAppURL "https://astar-it.com"
#define MyAppExeName "FreeScreenRecorder.exe"
#define MyAppDescription "Free screen recorder + basic editor (AVI/GIF) — Bandicam alternative. No limits, no watermarks."

[Setup]
AppId={{A5TAR-FREE-SCREEN-RECORDER-2026}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL=https://github.com/Astar-IT/free-video-screener-recorder/issues
AppUpdatesURL=https://github.com/Astar-IT/free-video-screener-recorder/releases
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir=..\release
OutputBaseFilename=FreeScreenRecorder-Setup-{#MyAppVersion}
SetupIconFile=..\src\FreeScreenRecorder\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; Брендинг ASTAR IT
AppComments={#MyAppDescription}
AppContact=info@astar-it.com
VersionInfoCompany={#MyAppPublisher}
VersionInfoCopyright=Copyright (c) 2026 {#MyAppPublisher} (astar-it.com)
VersionInfoDescription={#MyAppDescription}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
VersionInfoVersion={#MyAppVersion}.0

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{group}\ASTAR IT Website"; Filename: "https://astar-it.com"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
// Показываем информацию о разработчике после установки
procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
  begin
    WizardForm.FinishedLabel.Caption :=
      'Free Screen Recorder успешно установлен.' + #13#10 + #13#10 +
      'Разработано компанией ASTAR IT (astar-it.com)' + #13#10 +
      'Бесплатная альтернатива Bandicam — без ограничений, без водяных знаков.' + #13#10 + #13#10 +
      'Нажмите «Завершить» для выхода из программы установки.';
  end;
end;
