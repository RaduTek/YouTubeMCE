; Installer for the YouTube plugin. Inno Setup 5.6 or later 5.x, Unicode.
; Compiled by package.ps1, which passes in Version and Token.
; Parameters besides Inno Setup's own:
;   /SERVER=<url>  the BackTube server, for silent installs
;   /REOPEN=1      open the plugin afterwards; used by the plugin's updater
#ifndef Version
  #error Run package.ps1 instead of compiling this directly.
#endif

[Setup]
; Never change the AppId: it is how an update finds the installed version.
AppId={{B5B0F0B6-6E0B-4B0E-9C39-7D8C1F3C52A4}
AppName=YouTube for Windows Media Center
AppVersion={#Version}
AppPublisher=RaduTek
AppPublisherURL=https://github.com/RaduTek/YouTubeMCE
VersionInfoVersion={#Version}
DefaultDirName={pf}\YouTubeMCE
DisableWelcomePage=no
DisableDirPage=yes
DisableProgramGroupPage=yes
MinVersion=6.1
PrivilegesRequired=admin
; Media Center has the same bitness as Windows.
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\dist
OutputBaseFilename=YouTubeMCE-Setup-{#Version}
Compression=lzma2
SolidCompression=yes

[Messages]
WelcomeLabel2=This will install [name/ver] on your computer.%n%nIt adds YouTube to Media Center, where you can browse, search and watch videos through a BackTube server. The next page asks for the address of that server.

[Files]
; ignoreversion: the file version never changes, only the assembly version does.
Source: "..\bin\YouTubeMCE.dll"; DestDir: "{app}"; StrongAssemblyName: "YouTubeMCE, Version={#Version}, Culture=neutral, PublicKeyToken={#Token}, ProcessorArchitecture=MSIL"; Flags: gacinstall ignoreversion
Source: "..\bin\*.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Registration.xml"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
; The server for all users. Updates leave it alone.
Root: HKLM; Subkey: "Software\YouTubeMCE"; Flags: uninsdeletekey dontcreatekey
Root: HKLM; Subkey: "Software\YouTubeMCE"; ValueType: string; ValueName: "Server"; ValueData: "{code:GetServer}"; Check: ServerEntered

[Run]
Filename: "{win}\ehome\ehshell.exe"; Description: "Open Media Center"; Flags: postinstall nowait skipifsilent

[Code]
var
  RegisterFailed: Boolean;
  ServerPage: TInputQueryWizardPage;

function Reopen: Boolean;
begin
  Result := ExpandConstant('{param:REOPEN|0}') = '1';
end;

function RegisterTool: String;
begin
  Result := ExpandConstant('{win}\ehome\RegisterMCEApp.exe');
end;

function RegistrationFile: String;
begin
  Result := ExpandConstant('{app}\Registration.xml');
end;

function RunRegister(Options: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(RegisterTool, '/allusers "' + RegistrationFile + '"' + Options, '', SW_HIDE, ewWaitUntilTerminated, Code)
    and (Code = 0);
end;

function MediaCenterRunning: Boolean;
var
  Locator, Service: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    Result := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''ehshell.exe''').Count > 0;
  except
    Log('Could not look for Media Center: ' + GetExceptionMessage);
  end;
end;

{ Like GDataClient.NormalizeServer: adds a missing http:// and drops trailing slashes. }
function NormalizeServer(Address: String): String;
begin
  Result := Trim(Address);
  while (Result <> '') and (Result[Length(Result)] = '/') and (Copy(Result, Length(Result) - 2, 3) <> '://') do Delete(Result, Length(Result), 1);
  if (Result <> '') and (Pos('://', Result) = 0) then Result := 'http://' + Result;
end;

function IsServerValid(Address: String): Boolean;
var
  Host: String;
begin
  Host := '';
  if Pos('http://', Lowercase(Address)) = 1 then Host := Copy(Address, 8, Length(Address));
  if Pos('https://', Lowercase(Address)) = 1 then Host := Copy(Address, 9, Length(Address));
  Result := (Host <> '') and (Host[1] <> '/') and (Host[1] <> ':') and (Pos(' ', Host) = 0);
end;

function ServerParameter: String;
begin
  Result := NormalizeServer(ExpandConstant('{param:SERVER}'));
end;

function GetServer(Param: String): String;
begin
  Result := ServerParameter;
  if not WizardSilent then Result := NormalizeServer(ServerPage.Values[0]);
end;

{ A silent update keeps the current settings. }
function ServerEntered: Boolean;
begin
  Result := not WizardSilent or IsServerValid(ServerParameter);
end;

procedure InitializeWizard;
var
  Server: String;
begin
  ServerPage := CreateInputQueryPage(wpWelcome, 'Settings', 'Where does YouTube get its videos from?',
    'Enter the address of the computer that runs BackTube, such as http://192.168.1.10:5000. ' +
    'You can change it later in Media Center, in the settings of YouTube.');
  ServerPage.Add('BackTube server:', False);
  Server := ServerParameter;
  if Server = '' then RegQueryStringValue(HKCU, 'Software\YouTubeMCE', 'Server', Server);
  if Server = '' then RegQueryStringValue(HKLM, 'Software\YouTubeMCE', 'Server', Server);
  if Server = '' then Server := 'http://localhost:5000';
  ServerPage.Values[0] := Server;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if WizardSilent or (CurPageID <> ServerPage.ID) then exit;
  Result := IsServerValid(NormalizeServer(ServerPage.Values[0]));
  if Result then
    ServerPage.Values[0] := NormalizeServer(ServerPage.Values[0])
  else
    MsgBox('Enter a server address that starts with http:// or https://.', mbError, MB_OK);
end;

function UpdateReadyMemo(Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo,
  MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := 'BackTube server:' + NewLine + Space + GetServer('');
end;

function InitializeSetup: Boolean;
begin
  Result := FileExists(RegisterTool);
  if not Result then
    SuppressibleMsgBox('Windows Media Center is not installed on this PC.', mbCriticalError, MB_OK, IDOK);
end;

{ Media Center keeps the old DLL loaded until it is closed. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code, Tries: Integer;
begin
  Result := '';
  if not MediaCenterRunning then exit;
  if SuppressibleMsgBox('Media Center is open and has to be closed to load the new version.' + #13#10#13#10 +
    'Close it now?', mbConfirmation, MB_YESNO, IDYES) <> IDYES then exit;
  { Without /f this asks the window to close, as its Close button does. }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/im ehshell.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Tries := 0;
  while MediaCenterRunning and (Tries < 20) do begin
    Sleep(500);
    Tries := Tries + 1;
  end;
  { The updater has already asked, so don't leave the old version running. }
  if MediaCenterRunning and Reopen then begin
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im ehshell.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
    Sleep(1000);
  end;
  if MediaCenterRunning then
    SuppressibleMsgBox('Media Center did not close. Close and reopen it after the installation.', mbInformation, MB_OK, IDOK);
end;

procedure FillInFolder;
var
  Lines: TArrayOfString;
  I: Integer;
begin
  if not LoadStringsFromFile(RegistrationFile, Lines) then RaiseException('Could not read ' + RegistrationFile);
  for I := 0 to GetArrayLength(Lines) - 1 do
    StringChangeEx(Lines[I], '__INSTALLDIR__', ExpandConstant('{app}'), True);
  if not SaveStringsToUTF8File(RegistrationFile, Lines, False) then RaiseException('Could not write ' + RegistrationFile);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if CurStep = ssInstall then begin
    { The old registration names the old DLL version, so remove it before its file is replaced. }
    if FileExists(RegistrationFile) then RunRegister(' /u');
  end else if CurStep = ssPostInstall then begin
    RegisterFailed := True;
    FillInFolder;
    RegisterFailed := not RunRegister('');
    if RegisterFailed then
      SuppressibleMsgBox('The plugin could not be registered with Media Center.', mbCriticalError, MB_OK, IDOK);
    { Media Center's own copy of the Extras icon. It compares local time with UTC, so east of
      Greenwich it can keep showing an old icon after an update. }
    ExecAsOriginalUser(ExpandConstant('{cmd}'),
      '/c del /q "%APPDATA%\Microsoft\eHome\mcl_images\8b66ec09-f290-422c-855a-5f02bb42d73f.png"', '',
      SW_HIDE, ewWaitUntilTerminated, Code);
    { What the user saved in Media Center would win over the address that was just entered. This
      has to be the user who started Setup, not the administrator who approved it. }
    if ServerEntered then
      ExecAsOriginalUser(ExpandConstant('{sys}\reg.exe'), 'delete HKCU\Software\YouTubeMCE /v Server /f', '',
        SW_HIDE, ewWaitUntilTerminated, Code);
  end else if (CurStep = ssDone) and Reopen then
    { The same entry point as in Registration.xml. }
    ExecAsOriginalUser(ExpandConstant('{win}\ehome\ehshell.exe'),
      '"/entrypoint:{0fb03130-4486-4120-a8d6-1762ba082a72}\{8b66ec09-f290-422c-855a-5f02bb42d73f}"', '',
      SW_SHOWNORMAL, ewNoWait, Code);
end;

function GetCustomSetupExitCode: Integer;
begin
  Result := 0;
  if RegisterFailed then Result := 100;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then RunRegister(' /u');
end;
