; AuraSensorTestTool installer (Inno Setup 6)
; Save this file as UTF-8 with BOM
#define MyAppVersion "1.0.1"
#define MyAppPublisher "AURIC"
#define MyAppExeName "AuraSensorTestTool.exe"

[Setup]
AppId={{B8E4F2A1-9C3D-4E5F-A1B2-3D4E5F607182}
AppName={cm:AppMenuName}
AppVersion={#MyAppVersion}
AppVerName={cm:AppMenuName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\AURIC\AuraSensorTestTool
DefaultGroupName=AURIC
DisableProgramGroupPage=yes
OutputDir=output
OutputBaseFilename=AURIC_AuraSensorTestTool_Setup_v{#MyAppVersion}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x86 x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
ShowLanguageDialog=yes

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"; InfoBeforeFile: "info_ko.txt"
Name: "english"; MessagesFile: "compiler:Default.isl"; InfoBeforeFile: "info_en.txt"
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"; InfoBeforeFile: "info_zh.txt"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "stage\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "info_ko.txt"; DestDir: "{app}"; DestName: "README_ko.txt"; Flags: ignoreversion
Source: "info_en.txt"; DestDir: "{app}"; DestName: "README_en.txt"; Flags: ignoreversion
Source: "info_zh.txt"; DestDir: "{app}"; DestName: "README_zh.txt"; Flags: ignoreversion
Source: "stage\samples\*"; DestDir: "{app}\samples"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{cm:AppMenuName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:ReadmeMenu}"; Filename: "{app}\{cm:ReadmeFile}"
Name: "{group}\{cm:UninstallProgram,{cm:AppMenuName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{cm:AppMenuName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{cm:AppMenuName}}"; Flags: nowait postinstall skipifsilent

[CustomMessages]
korean.AppMenuName=AURIC 센서 호환성 테스트 도구
korean.ReadmeMenu=사용 안내
korean.ReadmeFile=README_ko.txt
english.AppMenuName=AURIC Sensor Compatibility Test Tool
english.ReadmeMenu=Readme
english.ReadmeFile=README_en.txt
chinesesimplified.AppMenuName=AURIC 传感器兼容性测试工具
chinesesimplified.ReadmeMenu=使用说明
chinesesimplified.ReadmeFile=README_zh.txt

[Messages]
korean.WelcomeLabel2=AuraCom / AURIC 센서 하드웨어 호환성 검수용 도구를 설치합니다.%n%n설치 언어: 한국어 / English / 中文%n이 도구에서 PASS가 나오면 AuraCom·AURIC에서 동일하게 동작해야 합니다.
english.WelcomeLabel2=This installs the AuraCom / AURIC sensor hardware compatibility test tool.%n%nInstaller language: Korean / English / Chinese%nA PASS in this tool means the board must work the same in AuraCom and AURIC.
chinesesimplified.WelcomeLabel2=将安装 AuraCom / AURIC 传感器硬件兼容性测试工具。%n%n安装语言：韩语 / 英语 / 中文%n本工具检测通过（PASS）后，该硬件应在 AuraCom 与 AURIC 中同样正常工作。
