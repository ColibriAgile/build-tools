# BuildTools.exe - Guia de Help (CLI)

Este documento existe para terceiros utilizarem o `BuildTools.exe` pela linha de comando.

## Como consultar ajuda

```powershell
BuildTools.exe --help
BuildTools.exe <comando> --help
```

Exemplos:

```powershell
BuildTools.exe empacotar --help
BuildTools.exe deploy --help
```

## Opções globais

Estas opções podem ser usadas em qualquer comando:

| Opção | Atalho | Escopo | Valor padrão | Descrição |
|---|---|---|---|---|
| `--silencioso` | `-sl` | Global | `false` | Exibe apenas erros. |
| `--sem-cor` | `-sc` | Global | `false` | Desabilita cores ANSI na saída. |
| `--resumo` | `-r` | Global | `nenhum` | Formato de resumo final: `nenhum`, `markdown`, `console`. |

## Comandos disponíveis

| Comando | Finalidade | Entrada principal | Saída principal |
|---|---|---|---|
| `empacotar` | Gera pacote `.cmpkg` conforme manifesto | Pasta de origem + manifesto | Pacote `.cmpkg` |
| `empacotar_scripts` | Empacota scripts SQL em zip | Pasta com scripts | Arquivos `.zip` de scripts |
| `deploy` | Envia pacote para S3 e notifica marketplace | Pasta com `.cmpkg` e `manifesto.dat` | Upload + notificação |
| `notificar-market` | Notifica marketplace sem upload S3 | Pasta com `manifesto.dat` | Notificação de pacote |
| `assinar` | Assina/valida arquivo executável | Arquivo `.exe` | Assinatura/validação |
| `gerar-perm` | Gera arquivos `.perm` criptografados | Arquivo(s) `.yml` + chave | Arquivos `.perm` |
| `gerar-eventos` | Gera `eventos.json` a partir do source | Pastas com `*.eventos.pas` | Arquivo `eventos.json` |

---

## 1) `empacotar`

Empacota arquivos de uma pasta em pacote `.cmpkg` conforme manifesto.

### Sintaxe

```powershell
BuildTools.exe empacotar --pasta <origem> --saida <destino> [--senha <senha>] [--versao <versao>] [--develop] [--scripts <pasta_scripts>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--pasta` | `-p` | Sim | - | Pasta de origem dos arquivos. |
| `--saida` | `-sa` | Sim | - | Pasta de saída. |
| `--senha` | `-se` | Não | vazio | Senha do pacote zip. |
| `--versao` | `-v` | Não | versão do manifesto | Sobrescreve a versão do manifesto. |
| `--develop` | `-d` | Não | `false` | Marca pacote como desenvolvimento. |
| `--scripts` | `-sc` | Não | vazio | Pasta com scripts para inclusão. |

### Uso de `--scripts` (2 formas aceitas)

O parâmetro `--scripts` aceita duas formas de entrada:

| Forma | O que deve existir na pasta | O que o BuildTools faz | Quando usar |
|---|---|---|---|
| Scripts já empacotados (zip pronto) | Arquivos `*scripts*.zip` | Inclui os zips no pacote final | Quando o zip já foi gerado anteriormente |
| Scripts brutos (fonte) | Estrutura de scripts SQL/migration | Gera zips automaticamente (equivalente a `empacotar_scripts`) e inclui no pacote | Quando você ainda tem apenas os scripts fonte |

### Organização esperada dos scripts brutos

Para funcionar corretamente no modo bruto, organize a pasta informada em `--scripts` com:

- Arquivo `config.json` na raiz da pasta de scripts.
- Subpastas de scripts (normalmente numeradas por ordem de execução, por exemplo `01Base`, `02Extras`, etc.).
- Dentro das subpastas, arquivos `.sql` e/ou `.migration`.

Exemplo:

```text
C:\ScriptsFonte\
├── config.json
├── 01Base\
│   ├── 0001_criar_tabelas.sql
│   └── 0002_indices.migration
└── 02Extras\
	 └── 0001_carga_inicial.sql
```

### Regras práticas

- Se existir ao menos um `*scripts*.zip`, o BuildTools usa os zips existentes.
- Se não existir zip e houver estrutura bruta válida, o BuildTools gera os zips automaticamente.
- Se a pasta de scripts estiver desorganizada (sem `config.json` e sem estrutura de scripts), o comando pode não gerar os pacotes esperados.

### Checklist rápido antes de executar

- [ ] O caminho informado em `--scripts` existe e está acessível.
- [ ] Escolhi uma das formas: **zip pronto** (`*scripts*.zip`) ou **scripts brutos**.
- [ ] Se for scripts brutos, existe `config.json` na raiz da pasta.
- [ ] Se for scripts brutos, os arquivos estão em subpastas e com extensão `.sql` e/ou `.migration`.
- [ ] Tenho permissão de escrita na pasta de saída (`--saida`) para gerar/copiar os pacotes.

### Erros comuns e como corrigir

| Erro | Causa provável | Como corrigir |
|---|---|---|
| Nenhum script foi incluído no pacote | A pasta de `--scripts` não tem `*scripts*.zip` e também não está em estrutura bruta válida | Verifique se há zip pronto **ou** organize os scripts no formato bruto esperado |
| Modo bruto não gerou zip | Ausência de `config.json` na raiz ou falta de arquivos `.sql`/`.migration` em subpastas | Confirme `config.json` na raiz e scripts dentro das subpastas |
| Erro de caminho não encontrado | Caminho inválido ou relativo ao diretório errado | Revise `--scripts` e prefira caminho absoluto |
| Falha por permissão de escrita | Usuário sem permissão no destino | Execute com permissão adequada ou ajuste `--saida` |
| Arquivos com espaço no caminho não funcionam | Caminho sem aspas | Use aspas, por exemplo: `--scripts "C:\Meus Scripts\Fonte"` |

### Exemplos

| Cenário | Comando |
|---|---|
| Empacotamento básico | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida` |
| Com senha e versão | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida -se MinhaSenha -v 2.3.1` |
| Modo develop com resumo | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --develop --resumo markdown` |
| Usando scripts já prontos | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --scripts C:\ScriptsProntos` |
| Usando scripts brutos | `BuildTools.exe empacotar -p C:\Pacote\Origem -sa C:\Pacote\Saida --scripts C:\ScriptsFonte` |

---

## 2) `empacotar_scripts`

Empacota scripts SQL em arquivos zip.

### Sintaxe

```powershell
BuildTools.exe empacotar_scripts --pasta <origem> --saida <destino> [--padronizar_nomes <true|false>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--pasta` | `-p` | Sim | - | Pasta de origem dos scripts. |
| `--saida` | `-sa` | Sim | - | Pasta de saída dos zips. |
| `--padronizar_nomes` | `-pn` | Não | `true` | Padroniza nomes dos arquivos zip gerados. |

### Exemplos

| Cenário | Comando |
|---|---|
| Empacotamento padrão | `BuildTools.exe empacotar_scripts -p C:\Scripts -sa C:\Saida` |
| Sem padronização de nome | `BuildTools.exe empacotar_scripts -p C:\Scripts -sa C:\Saida -pn false --resumo console` |

---

## 3) `deploy`

Faz deploy de pacotes `.cmpkg` para S3 e notifica o marketplace.

### Sintaxe

```powershell
BuildTools.exe deploy <pasta> [--ambiente <ambiente>] [--mkt-url <url>] [--simulado] [--forcar] [--bucket <nome>] [--aws-access-key <key>] [--aws-secret-key <secret>] [--aws-region <regiao>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<pasta>` | - | Sim | - | Pasta com `.cmpkg` e `manifesto.dat`. |
| `--ambiente` | `-a` | Não | `desenvolvimento` | Ambiente: `desenvolvimento`, `producao`, `stage`. |
| `--mkt-url` | `-m` | Não | URL padrão por ambiente | URL do marketplace. |
| `--simulado` | `-si` | Não | `false` | Simula sem upload real. |
| `--forcar` | `-f` | Não | `false` | Força upload mesmo se já existir no S3. |
| `--bucket` | `-bk` | Não | bucket interno da aplicação | Bucket S3 de destino. |
| `--aws-access-key` | - | Não | variável de ambiente | AWS Access Key. |
| `--aws-secret-key` | - | Não | variável de ambiente | AWS Secret Key. |
| `--aws-region` | - | Não | `us-east-1` | Região AWS. |

### Exemplos

| Cenário | Comando |
|---|---|
| Deploy para produção | `BuildTools.exe deploy C:\Pacotes -a producao` |
| Deploy simulado para stage | `BuildTools.exe deploy C:\Pacotes -a stage -m https://marketplace.exemplo.com --simulado` |
| Deploy forçado com credenciais AWS | `BuildTools.exe deploy C:\Pacotes -a desenvolvimento --forcar --aws-access-key ABC --aws-secret-key XYZ --aws-region us-east-1` |

---

## 4) `notificar-market`

Notifica o marketplace usando os dados de `manifesto.dat`.

### Sintaxe

```powershell
BuildTools.exe notificar-market <pasta> [--ambiente <ambiente>] [--mkt-url <url>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<pasta>` | - | Sim | - | Pasta contendo `manifesto.dat`. |
| `--ambiente` | `-a` | Não | `desenvolvimento` | Ambiente: `desenvolvimento`, `producao`, `stage`. |
| `--mkt-url` | `-m` | Não | URL padrão por ambiente | URL do marketplace. |

### Exemplos

| Cenário | Comando |
|---|---|
| Notificação padrão | `BuildTools.exe notificar-market C:\Pacotes\Saida` |
| Notificação para produção | `BuildTools.exe notificar-market C:\Pacotes\Saida -a producao` |
| Notificação stage com URL customizada | `BuildTools.exe notificar-market C:\Pacotes\Saida -a stage -m https://marketplace.exemplo.com --silencioso` |

---

## 5) `assinar`

Assina arquivo `.exe` ou valida assinatura existente.

### Sintaxe

```powershell
BuildTools.exe assinar <arquivo> [--validar] [--forcar] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `<arquivo>` | - | Sim | - | Caminho completo do `.exe`. |
| `--validar` | `-v` | Não | `false` | Valida assinatura em vez de assinar. |
| `--forcar` | `-f` | Não | `false` | Força re-assinatura. |

### Exemplos

| Cenário | Comando |
|---|---|
| Assinar executável | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe` |
| Forçar re-assinatura | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe --forcar` |
| Validar assinatura | `BuildTools.exe assinar C:\BuildTools\BuildTools.exe --validar` |

---

## 6) `gerar-perm`

Gera arquivos `.perm` criptografados a partir de `.yml`.

### Sintaxe

```powershell
BuildTools.exe gerar-perm --origem <arquivo_ou_mascara> --chave <chave> [--destino <pasta>] [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--origem` | `-o` | Sim | - | Arquivo `.yml` ou máscara (`pasta\*.yml`). |
| `--chave` | `-c` | Sim | - | Chave para criptografia. |
| `--destino` | `-d` | Não | diretório atual | Pasta de saída. |

### Exemplos

| Cenário | Comando |
|---|---|
| Gerar a partir de arquivo único | `BuildTools.exe gerar-perm -o C:\Permissoes\usuario.yml -c MinhaChaveSegura` |
| Gerar a partir de máscara | `BuildTools.exe gerar-perm -o C:\Permissoes\*.yml -c MinhaChaveSegura -d C:\Permissoes\Saida` |

---

## 7) `gerar-eventos`

Gera `eventos.json` a partir de arquivos `*.eventos.pas`.

### Sintaxe

```powershell
BuildTools.exe gerar-eventos --source-folders <pastas> --target-file <arquivo_ou_pasta_saida> [opções globais]
```

### Parâmetros

| Parâmetro | Alias | Obrigatório | Padrão | Descrição |
|---|---|---|---|---|
| `--source-folders` | `-sf` | Sim | - | Lista de pastas de origem. |
| `--target-file` | `-tf` | Sim | - | Arquivo final `.json` ou pasta de saída. |

### Exemplos

| Cenário | Comando |
|---|---|
| Duas pastas de origem e arquivo final explícito | `BuildTools.exe gerar-eventos -sf C:\Fonte\ModuloA C:\Fonte\ModuloB -tf C:\Saida\eventos.json` |
| Pastas em lista separada por vírgula | `BuildTools.exe gerar-eventos --source-folders "C:\Fonte\ModuloA,C:\Fonte\ModuloB" --target-file C:\Saida` |
| Geração com resumo markdown | `BuildTools.exe gerar-eventos -sf C:\Fonte\ModuloA -tf C:\Saida --resumo markdown` |

---

## Dicas rápidas

- Para ajuda detalhada de qualquer comando, use `BuildTools.exe <comando> --help`.
- Quando houver dúvida de parsing em parâmetros com espaço, use aspas (`"C:\Minha Pasta\Origem"`).
- Para automação (CI/CD), prefira `--silencioso` e capture o código de retorno do processo.
