#ifndef AppVersion
  #define AppVersion "0.1"
  #define FileVersion "0.1.0.0"
#endif

#define DisableLanguageSupport
#define SetupBaseName "Colibri_BuildTools_"
#define AppName "Colibri Build Tools"
#define PastaComum "..\..\comum"
#define PastaInno PastaComum + "\inno"
#define PastaNSSM PastaComum + "\nssm"

#include PastaInno + "\ano.iss"
#include PastaInno + "\servico.iss"
#include PastaInno + "\logs.iss"
#include PastaInno + "\register.iss"  
#include PastaInno + "\desinstalacao.iss"  
#include PastaInno + "\pasta_base.iss"

[Setup]
AppCopyright={#AppCopyright}
AppId={code:ObterAppID}
AppName={#AppName}
AppPublisher={#AppPublisher}
AppVersion={#AppVersion}
CloseApplications=force
Compression=lzma
DefaultDirName={code:ObterPastaBase|c:\Sistema Colibri}
DisableDirPage=yes
DisableProgramGroupPage=yes
OutputBaseFilename={#SetupBaseName + FileVersion}
OutputDir=.\pacote
SolidCompression=yes
Uninstallable=yes
UninstallDisplayName={#AppName}
UninstallFilesDir={app}\bin\tools
UsePreviousAppDir=no
UsePreviousLanguage=no
VersionInfoVersion={#FileVersion}

[Languages]
Name: "br"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "temp\*.*"; DestDir: "{app}\bin\tools"; Flags: ignoreversion createallsubdirs recursesubdirs; Excludes: "*.pdb"

[Registry]
; Criar a variável de ambiente ColibriTools
Root: HKLM; Subkey: "SYSTEM\CurrentControlSet\Control\Session Manager\Environment"; ValueType: string; ValueName: "ColibriTools"; ValueData: "{app}\bin\tools"; Flags: preservestringtype uninsdeletevalue

[Code]
const
  APP_ID = '{9c3d3a51-e1fd-4c17-8213-459ed311736b}';
  
{------------------------------------------------------------------------------}
// Função para adicionar o caminho ao PATH se não existir
procedure AdicionarAoPATH(const umaPasta: string);
var
  PathAtual: string;
  NovoPath: string;
begin
  LogComMoldura('Adicionando pasta no PATH');
  Log(umaPasta);
  
  // Obter o PATH atual do sistema
  if (RegQueryStringValue(HKLM, 'SYSTEM\CurrentControlSet\Control\Session Manager\Environment', 'Path', PathAtual)) then
  begin
    // Verificar se o caminho já existe no PATH
    if (Pos(Uppercase(umaPasta), Uppercase(PathAtual)) = 0) then
    begin
      // Adicionar o novo caminho ao PATH
      if (PathAtual <> '') then
        NovoPath := PathAtual + ';' + umaPasta
      else
        NovoPath := umaPasta;
      
      // Salvar o novo PATH no registro
      RegWriteStringValue(HKLM, 'SYSTEM\CurrentControlSet\Control\Session Manager\Environment', 'Path', NovoPath);
     
      Log('Pasta adicionada ao PATH: ' + umaPasta);
    end
    else
      Log('Pasta já existe no PATH: ' + umaPasta);
  end;
end;
{------------------------------------------------------------------------------}
// Função para remover o caminho do PATH
procedure RemoverDoPATH(const pastaParaRemover: string);
var
  PathAtual: string;
  NovoPath: string;
  Posicao: Integer;
begin
  LogComMoldura('Removenddo pasta do PATH');
  Log(pastaParaRemover);
  
  if RegQueryStringValue(HKLM, 'SYSTEM\CurrentControlSet\Control\Session Manager\Environment', 'Path', PathAtual) then
  begin
    // Verificar se o caminho existe no PATH
    Posicao := Pos(Uppercase(pastaParaRemover), Uppercase(PathAtual));
    
    if (Posicao > 0) then
    begin
      // Remover o caminho e o ponto e vírgula
      NovoPath := PathAtual;
      StringChangeEx(NovoPath, ';' + pastaParaRemover, '', True);
      StringChangeEx(NovoPath, pastaParaRemover + ';', '', True);
      StringChangeEx(NovoPath, pastaParaRemover, '', True);
      
      // Salvar o novo PATH no registro
      RegWriteStringValue(HKLM, 'SYSTEM\CurrentControlSet\Control\Session Manager\Environment', 'Path', NovoPath);
      
      Log('Pasta removida do PATH');
    end
    else
      Log('Pasta não encontrada no PATH');
  end;
end;
{------------------------------------------------------------------------------}
function ObterAppID(dummy: string): string;
begin
  Result := APP_ID;
end;
{------------------------------------------------------------------------------}
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  desinstalador: string;
begin
  Result := '';

  desinstalador := ObterCaminhoDoDesinstalador('{' + APP_ID + '_is1');
  if (desinstalador <> '') then
  begin
    desinstalador := RemoveQuotes(desinstalador);
    ExecutarcomLog(desinstalador, '/REMOVER /SILENT /VERYSILENT /SUPPRESSMSGBOXES /NORESTART');
  end;
end;
{------------------------------------------------------------------------------}
// Evento chamado após a instalação ser concluída
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    // Adicionar o caminho ColibriTools ao PATH
    AdicionarAoPATH(ExpandConstant('{app}\bin\tools'));
  end;
end;
{------------------------------------------------------------------------------}
// Evento chamado durante a desinstalação
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    // Remover o caminho ColibriTools do PATH
    RemoverDoPATH(ExpandConstant('{app}\bin\tools'));
  end;
end;