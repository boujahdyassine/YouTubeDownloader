; Inno Setup Script for YouDM YouTube Downloader (Windows 10 & 11 x64)
#define MyAppName "YouDM"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Yassine Boujahd"
#define MyAppURL "https://github.com/boujahdyassine"
#define MyAppExeName "YouTubeDownloader.exe"
#define PublishDir "..\artifacts\publish\win-x64"

[Setup]
AppId={{8E92D17B-54F9-4D12-B031-42D35A8C7001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\YouDM
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\artifacts\installer
OutputBaseFilename=YouDM-Setup-x64-{#MyAppVersion}
SetupIconFile=..\YouTubeDownloader\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
DisableWelcomePage=no
WizardImageFile=..\YouTubeDownloader\Assets\wizard-banner.bmp
WizardSmallImageFile=..\YouTubeDownloader\Assets\wizard-small.bmp
WizardImageStretch=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
SetupWindowTitle=YouDM v{#MyAppVersion} Setup
WelcomeLabel1=Welcome to YouDM
WelcomeLabel2=Independent YouTube desktop downloader created by Yassine Boujahd.%n%nDownload permitted YouTube videos, playlists, and channels with FFmpeg muxing and smart metadata tagging.%n%nGitHub: https://github.com/boujahdyassine%n%nClick Next to begin installation.
FinishedHeadingLabel=Completing YouDM Setup
FinishedLabelNoIcons=YouDM has been installed on your computer.
FinishedLabel=YouDM has been installed on your computer. You can launch it using the installed shortcuts.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  FFmpegPath: string;
begin
  if CurStep = ssPostInstall then
  begin
    FFmpegPath := ExpandConstant('{app}\ffmpeg.exe');
    if not FileExists(FFmpegPath) then
    begin
      // Notify user cleanly if ffmpeg.exe wasn't pre-placed in publish folder
      if FileSearch('ffmpeg.exe', GetEnv('PATH')) = '' then
      begin
        MsgBox('FFmpeg was not detected in PATH or bundled in the install folder. High-definition muxing and MP3/M4A/FLAC conversion require ffmpeg.exe, which you can place in the installation folder or configure in Settings > Advanced.', mbInformation, MB_OK);
      end;
    end;
  end;
end;
