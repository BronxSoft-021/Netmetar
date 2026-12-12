; BronxSoft Netmetar - Windows Setup (Inno Setup 7).
; Made by "Napravi instalaciju.bat": first dist-prenos (the program and the meter with .NET inside), then this script.
; The Setup carries everything: the other computer needs no .NET. It installs for the current user only, without
; administrator rights, like the program itself runs; only the meter (exact traffic per program) asks for them, once.

#define Exe "BronxSoft Netmetar.exe"
#define Ver GetStringFileInfo(AddBackslash(SourcePath) + "..\dist-prenos\" + Exe, "ProductVersion")
#define VerBroj GetVersionNumbersString(AddBackslash(SourcePath) + "..\dist-prenos\" + Exe)

[Setup]
AppId={{D7B0EA77-50B3-4197-8DB6-7016BDD63698}
AppName=BronxSoft Netmetar
AppVersion={#Ver}
AppVerName=BronxSoft Netmetar {#Ver}
AppPublisher=BronxSoft
AppPublisherURL=https://github.com/BronxSoft-021/Netmetar
AppSupportURL=https://github.com/BronxSoft-021/Netmetar/issues
DefaultDirName={autopf}\BronxSoft Netmetar
DefaultGroupName=BronxSoft Netmetar
DisableProgramGroupPage=yes
UninstallDisplayName=BronxSoft Netmetar
UninstallDisplayIcon={app}\{#Exe}
OutputDir=..\setup
OutputBaseFilename=Netmetar-Setup-{#Ver}
SetupIconFile=..\assets\app.ico
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; per user, no UAC: {autopf} is then %LOCALAPPDATA%\Programs and the shortcuts are the user's own
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#VerBroj}
VersionInfoCompany=BronxSoft
VersionInfoDescription=BronxSoft Netmetar - instalacija
VersionInfoProductName=BronxSoft Netmetar

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Prečica na radnoj površini / Desktop shortcut"; GroupDescription: "Prečice / Shortcuts:"

[Files]
Source: "..\dist-prenos\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\BronxSoft Netmetar"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"
Name: "{autodesktop}\BronxSoft Netmetar"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#Exe}"; Description: "Pokreni BronxSoft Netmetar / Start BronxSoft Netmetar"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; the running copy saves its last minute and closes; the history and the settings in %APPDATA% stay
Filename: "{app}\{#Exe}"; Parameters: "--izlaz"; RunOnceId: "Zatvori"; Flags: runhidden waituntilterminated

[UninstallDelete]
; the program makes this shortcut itself (Start with Windows)
Type: files; Name: "{userstartup}\BronxSoft Netmetar.lnk"
Type: dirifempty; Name: "{app}"

[Code]

function ZatvoriKopiju(Exe: String): Boolean;
var
  Kod: Integer;
begin
  { --izlaz asks the running copy (wherever it was started from) to save and close, and waits for it }
  Result := True;
  if not FileExists(Exe) then Exit;
  Result := Exec(Exe, '--izlaz', '', SW_HIDE, ewWaitUntilTerminated, Kod);
  if Result then Result := Kod = 0;
end;

const
  Zadatak = 'BronxSoft Netmetar Merac';

{ The helper meter runs with administrator rights, so a Setup without them cannot close it. It stops by itself a few
  seconds after the main program is gone; until then its files are in use, so the Setup waits for it (at most 30 s). }
procedure CekajMerac();
var
  Kod, I: Integer;
begin
  { ending its scheduled task stops it at once, and the task's owner may do that without administrator rights }
  Exec(ExpandConstant('{sys}\schtasks.exe'), '/end /tn "' + Zadatak + '"', '', SW_HIDE, ewWaitUntilTerminated, Kod);
  for I := 1 to 60 do
  begin
    if not Exec(ExpandConstant('{cmd}'), '/c tasklist /FI "IMAGENAME eq BronxSoft Netmetar Merac.exe" | find /i "Merac"', '', SW_HIDE, ewWaitUntilTerminated, Kod) then Exit;
    if Kod <> 0 then Exit;
    Sleep(500);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  { an older installed copy holds its files open: it is closed cleanly before they are replaced }
  Result := '';
  if not ZatvoriKopiju(ExpandConstant('{app}\{#Exe}')) then
    Result := 'Zatvorite BronxSoft Netmetar pa pokušajte ponovo. / Close BronxSoft Netmetar and try again.'
  else
    CekajMerac();
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  { a copy started from somewhere else (a zip, the build folder) would keep running next to the installed one:
    the new program asks it to close before it starts itself }
  if CurStep = ssPostInstall then
    if not ZatvoriKopiju(ExpandConstant('{app}\{#Exe}')) then
      Log('The running copy of BronxSoft Netmetar did not close after installation.');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Kod: Integer;
begin
  { the meter's scheduled task was made with administrator rights, so removing it asks for them once }
  if CurUninstallStep <> usUninstall then Exit;
  CekajMerac();   { --izlaz closed the program; the meter follows it within seconds and must let go of its files }
  if Exec(ExpandConstant('{sys}\schtasks.exe'), '/query /tn "' + Zadatak + '"', '', SW_HIDE, ewWaitUntilTerminated, Kod) and (Kod = 0) then
    ShellExec('runas', ExpandConstant('{app}\BronxSoft Netmetar Merac.exe'), '--remove', '', SW_HIDE, ewWaitUntilTerminated, Kod);
end;
