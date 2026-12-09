#define AppName "MinimizeToTray"
#define AppExe "MinimizeToTray.exe"
#define AppVersion GetStringFileInfo(AddBackslash(SourcePath) + AppExe, "FileVersion")
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{45AD13D5-64BA-43C3-A961-22764B4E2E81}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Artem Khanter
AppPublisherURL=https://github.com/kakagawa/MinimizeToTray
AppSupportURL=https://github.com/kakagawa/MinimizeToTray/issues
DefaultDirName={localappdata}\Programs\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
OutputDir=dist
OutputBaseFilename=MinimizeToTray-Setup-{#AppVersion}
SetupIconFile=assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
; The app holds this mutex while running, so setup asks to close it instead of killing it
; (killing would leave the windows it hid invisible).
AppMutex=MinimizeToTray_SingleInstance
CloseApplications=no

[Languages]
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
uk.Autostart=Запускати разом з Windows
en.Autostart=Start with Windows

[Tasks]
Name: "autostart"; Description: "{cm:Autostart}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"""; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\MinimizeToTray.ini"

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  // Autostart may also have been enabled from the app's settings, not only by the installer task.
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, '{#RunKey}', '{#AppName}');
end;
