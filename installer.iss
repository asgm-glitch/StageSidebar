[Setup]
AppId={{8D4C6B6D-DF1C-4D76-ADCA-4A6F79E3B2C1}
AppName=Stage Sidebar
#define AppVersion GetFileVersion("artifacts\publish\StageSidebar.exe")
AppVersion={#AppVersion}
AppPublisher=Abdallah Sayed
AppPublisherURL=https://github.com/asgm-glitch/StageSidebar
AppSupportURL=https://github.com/asgm-glitch/StageSidebar/issues
AppUpdatesURL=https://github.com/asgm-glitch/StageSidebar/releases
LicenseFile=LICENSE
DefaultDirName={localappdata}\Programs\StageSidebar
DefaultGroupName=Stage Sidebar
PrivilegesRequired=lowest
OutputDir=artifacts\installer
OutputBaseFilename=StageSidebar-Setup
ArchitecturesInstallIn64BitMode=x64
CloseApplications=yes
SetupIconFile=app.ico
UninstallDisplayIcon={app}\StageSidebar.exe
WizardStyle=modern

[Files]
Source: "artifacts\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "StageSidebar"; Flags: dontcreatekey uninsdeletevalue

[Icons]
Name: "{group}\Stage Sidebar"; Filename: "{app}\StageSidebar.exe"

[Run]
Filename: "{app}\StageSidebar.exe"; Description: "Launch Stage Sidebar"; Flags: nowait postinstall skipifsilent
