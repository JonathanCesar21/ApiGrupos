#define MyAppName "ApiGrupos Controle"
#define MyAppVersion "1.3.16"
#define MyAppPublisher "ApiGrupos"
#define MyAppURL "https://api.apiaob.com.br"
#define MyAppExeName "ApiGrupos.Manager.exe"

[Setup]
AppId={{7F6CF43C-4F4F-430F-9390-1D8A6E08684A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\ApiGrupos
DisableProgramGroupPage=yes
OutputDir=..\dist\Installer
OutputBaseFilename=ApiGrupos-Setup-{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Files]
Source: "..\dist\ApiGrupos\*"; DestDir: "{app}\Api"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\dist\PainelControle\*"; DestDir: "{app}\Painel"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\dist\Cloudflared\*"; DestDir: "{app}\Cloudflared"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\installer\start-api.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\installer\stop-api.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\installer\abrir-painel.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\installer\start-tunnel.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\installer\stop-tunnel.bat"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\DOCUMENTACAO_API.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\INTEGRACAO_CLIENTES_CRM.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\DESEMPENHO_CLIENTES_CRM.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\INTEGRACAO_TRANSFERENCIAS_AUTOMATICAS.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\INTEGRACAO_DASHBOARD_LOVABLE.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\VALIDACAO_DASHBOARD.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\ApiGrupos.http"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\docs\openapi.json"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\CONTAS_A_PAGAR.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\CAPITALIZACAO.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\CONTAS_A_RECEBER.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\HISTORICO_ACORDOS.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\RH.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\PROMPT_MIGRACAO_CRM_CRECEBER.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\docs\ATUALIZACAO_1.3.10.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\scripts\conferir-dashboard-esquema.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\conferir-contas-pagar.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\conferir-recebimentos-esquema.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\conferir-recebimentos-vinculos.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\conferir-cobranca-externa-loja.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\diagnosticar-divergencia-terceiros-loja11.sql"; DestDir: "{app}\scripts"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\ApiGrupos\Painel de Controle"; Filename: "{app}\Painel\{#MyAppExeName}"
Name: "{autoprograms}\ApiGrupos\Iniciar API"; Filename: "{app}\start-api.bat"
Name: "{autoprograms}\ApiGrupos\Parar API"; Filename: "{app}\stop-api.bat"
Name: "{autoprograms}\ApiGrupos\Iniciar Tunnel"; Filename: "{app}\start-tunnel.bat"
Name: "{autoprograms}\ApiGrupos\Parar Tunnel"; Filename: "{app}\stop-tunnel.bat"
Name: "{autodesktop}\Painel ApiGrupos"; Filename: "{app}\Painel\{#MyAppExeName}"

[Run]
Filename: "{app}\Painel\{#MyAppExeName}"; Description: "Abrir Painel de Controle"; Flags: nowait postinstall skipifsilent
