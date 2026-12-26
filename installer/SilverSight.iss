; SilverSight installer (Inno Setup 6). Built by build\publish.ps1 (or publish.bat), which passes /DAppVersion from
; Directory.Build.props and has just published the game to artifacts\release\app. Per user, no admin rights.
;
;   The game:   %LocalAppData%\Programs\SilverSight
;   Kept by an upgrade:    bindings.json, screenshots and levels made in the designer, which live beside the game
;   Kept by an uninstall:  those levels and screenshots, and the save files in %LocalAppData%\SilverSight
;
; AppId never changes: it is how a newer setup finds and upgrades an older install.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

#define AppName "SilverSight"
#define AppExe "SilverSight.exe"
#define AppBlurb "A late-90s-style first-person spy shooter"
#define Published "..\artifacts\release\app"

[Setup]
AppId={{B7C5E0D2-46A9-4F1B-9E83-52D1C07FA6E4}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Gavin Nicholls
AppCopyright=Copyright (c) 2026 Gavin Nicholls (MIT)
VersionInfoVersion={#AppVersion}.0
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} setup
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; MIT needs no acceptance: shown as an information page
InfoBeforeFile=..\LICENSE
SetupIconFile=..\src\SilverSight\Assets\SilverSight.ico
; Drawn by tools\icon\make-icon.ps1
WizardImageFile=WizardImage.bmp,WizardImage@2x.bmp
WizardSmallImageFile=WizardSmallImage.bmp,WizardSmallImage@2x.bmp
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName} {#AppVersion}
OutputBaseFilename=SilverSight-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=no
UsePreviousTasks=yes
; The game running is checked in [Code]: it is never closed for the player
CloseApplications=no
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[InstallDelete]
; What an older version may have left that this one doesn't use. Never the whole folder: see "kept" above.
Type: files; Name: "{app}\*.dll"
Type: filesandordirs; Name: "{app}\Content"
Type: filesandordirs; Name: "{app}\licenses"
Type: filesandordirs; Name: "{app}\assets\textures\generated"
Type: filesandordirs; Name: "{app}\assets\photos"
Type: filesandordirs; Name: "{app}\assets\voices"

[Files]
Source: "{#Published}\*"; DestDir: "{app}"; Excludes: "\assets\levels\custom\*"; Flags: ignoreversion recursesubdirs createallsubdirs
; The designer's example can be changed and saved over by the player, so an upgrade leaves it be
Source: "{#Published}\assets\levels\custom\*"; DestDir: "{app}\assets\levels\custom"; Flags: onlyifdoesntexist

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppBlurb}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{#AppBlurb}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Play {#AppName}"; Flags: postinstall nowait skipifsilent unchecked

[UninstallDelete]
; Written by the game itself
Type: files; Name: "{app}\bindings.json"
Type: files; Name: "{app}\crash.log"

[Code]
function IsProcessRunning(const FileName: String): Boolean;
var
  Locator, Service, Items: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Items := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = "' + FileName + '"');
    Result := Items.Count > 0;
  except
    Result := False; { can't tell: carry on (a locked file still makes setup ask) }
  end;
end;

{ The game holds the files this setup replaces: ask the player to close it (never closed for them) }
function GameClosed(const What: String): Boolean;
begin
  Result := True;
  while IsProcessRunning('{#AppExe}') do
  begin
    if MsgBox('Please close {#AppName} before ' + What + ', then choose Retry.', mbError, MB_RETRYCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
  end;
end;

function InitializeSetup: Boolean;
begin
  if WizardSilent then
    Result := not IsProcessRunning('{#AppExe}')
  else
    Result := GameClosed('installing');
end;

function InitializeUninstall: Boolean;
begin
  if UninstallSilent then
    Result := not IsProcessRunning('{#AppExe}')
  else
    Result := GameClosed('removing it');
end;
