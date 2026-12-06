; Inno Setup Script for ProLyric
; Author: Joel Boban
; Supports both Full (self-contained) and Lite (/DLiteMode) installers.

#define MyAppName "ProLyric"
#define MyAppVersion "1.1.0"
#define MyAppPublisher "Joel Boban"
#define MyAppExeName "ProLyric.exe"

#ifdef LiteMode
  #define MyOutputBaseFilename "ProLyric-Lite-Setup"
  #define MySourceDir "dist\small"
#else
  #define MyOutputBaseFilename "ProLyric-Setup"
  #define MySourceDir "dist\publish"
#endif

[Setup]
; App Identity
AppId={{C24B8B4D-4F2A-4C21-9541-19B6F3E6D88A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes

; Output Configuration
OutputDir=dist
OutputBaseFilename={#MyOutputBaseFilename}
SetupIconFile=ProLyric\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}

; Modern Compression & UI
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern

; 64-bit Configuration (for win-x64 build)
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
DisableProgramGroupPage=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#MySourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
#ifdef LiteMode
function HasDotNet8DesktopInReg(RootKey: Integer): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
begin
  Result := False;
  if RegGetValueNames(RootKey, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App', Names) then
  begin
    for I := 0 to GetArrayLength(Names) - 1 do
    begin
      if Pos('8.', Names[I]) = 1 then
      begin
        Result := True;
        Exit;
      end;
    end;
  end;
end;

function HasDotNet8DesktopInFolder(): Boolean;
var
  FindRec: TFindRec;
  SearchPath: String;
begin
  Result := False;
  SearchPath := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\8.*');
  if FindFirst(SearchPath, FindRec) then
  begin
    try
      Result := True;
    finally
      FindClose(FindRec);
    end;
  end;
end;

function IsDotNet8DesktopRuntimeInstalled(): Boolean;
begin
  Result := HasDotNet8DesktopInReg(HKLM64) or HasDotNet8DesktopInReg(HKLM32) or HasDotNet8DesktopInFolder();
end;

function InitializeSetup(): Boolean;
var
  ErrorCode: Integer;
begin
  if IsDotNet8DesktopRuntimeInstalled() then
  begin
    Result := True;
    Exit;
  end;

  if MsgBox(
    'Required package is not installed: Microsoft .NET 8.0 Desktop Runtime (x64).' + #13#10#13#10 +
    'ProLyric (Lite) requires this package to run. Would you like to download it now?',
    mbError, MB_YESNO) = IDYES then
  begin
    ShellExec('open', 'https://dotnet.microsoft.com/en-us/download/dotnet/8.0/runtime', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;

  Result := False;
end;
#else
// ProLyric (Full) is published as a self-contained application including the .NET runtime.
// No external runtime installation is required.
function InitializeSetup(): Boolean;
begin
  Result := True;
end;
#endif
