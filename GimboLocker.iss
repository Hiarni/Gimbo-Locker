; ISCC /DAppVersion=<version> GimboLocker.iss  (needs publish-setup: EXE and its DLLs)

#define AppName "Gimbo Locker"
#define AppPublisher "Hiarni"
#define AppURL "https://github.com/Hiarni/Gimbo-Locker"
#define AppExeName "GimboLocker.exe"

[Setup]
AppId={{B5CD794F-32BE-450D-A795-47A73BE1A9D8}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
AppUpdatesURL={#AppURL}/releases
AppCopyright=© 2026 Hiarni · MIT-Lizenz
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; always under Program Files: only there the admin autostart is safe (not writable without admin rights)
DisableDirPage=yes
OutputDir=.
OutputBaseFilename=Gimbo-Locker-Setup-v{#AppVersion}
SetupIconFile=assets\gimbo-locker.ico
; without this Windows shows a generic icon under Apps
UninstallDisplayIcon={app}\{#AppExeName},0
UninstallDisplayName={#AppName}
WizardImageFile=installer\installerWizard.bmp
WizardSmallImageFile=installer\installerWizardSmall.bmp
LicenseFile=LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; setup and uninstall ask to close the running app
AppMutex=GimboLocker.Instance
CloseApplications=force
RestartApplications=no

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
german.DesktopShortcut=Gimbo Locker auf dem Desktop
english.DesktopShortcut=Gimbo Locker on the desktop

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopShortcut}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; the DLLs lie next to the EXE: a program with administrator rights must not load them from %TEMP%
; the EXE comes last: if another file cannot be replaced, the old version stays and offers the update again
Source: "publish-setup\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "publish-setup\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; old EXE name
Type: files; Name: "{app}\GIMBO-LOCKER.exe"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent shellexec runascurrentuser
; update from the program (silent): start the new version
Filename: "{app}\{#AppExeName}"; Parameters: "--updated"; Flags: nowait runascurrentuser; Check: IsAppUpdate

[UninstallRun]
; the autostart tasks (one per Windows account) would otherwise point to a deleted file
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command ""$env:PSModulePath = $PSHOME + '\Modules'; Get-ScheduledTask -TaskName 'Gimbo Locker*' -ErrorAction SilentlyContinue | Unregister-ScheduledTask -Confirm:$false"""; Flags: runhidden; RunOnceId: "RemoveAutostartTask"

[UninstallDelete]
; leftovers of an update
Type: files; Name: "{app}\{#AppExeName}.old"
Type: files; Name: "{app}\{#AppExeName}.new"
Type: files; Name: "{app}\.gimbo-update-*"

[Code]
var
  Installed: Boolean;

function IsAppUpdate: Boolean;
begin
  Result := ExpandConstant('{param:AppUpdate|0}') = '1';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    Installed := True;
end;

{ A silent update that gives up shows nothing: start the previous version again, it reports the failure.
  The update lies next to the program; the app constant is not known yet when the setup stops early. }
procedure DeinitializeSetup();
var
  Exe: String;
  Code: Integer;
begin
  Exe := ExtractFilePath(ExpandConstant('{srcexe}')) + '{#AppExeName}';
  if IsAppUpdate and not Installed and FileExists(Exe) then
    Exec(Exe, '--updated --update-failed', '', SW_SHOW, ewNoWait, Code);
end;
