# BuildTools

O BuildTools empacota, assina e publica soluções Colibri. Uma pessoa usa o BuildTools pela CLI; um agente usa o BuildTools pelo servidor MCP.

## Linguagem

### Operações

**Comando**:
Uma operação do BuildTools disponível na CLI (ex.: `empacotar`, `deploy`).
_Evitar_: funcionalidade, tarefa

**Tool**:
Uma operação do BuildTools disponível para um agente pelo servidor MCP. Cada Comando tem uma Tool; algumas Tools existem só para o agente.
_Evitar_: ferramenta, função

**Tool de leitura**:
Uma Tool que não altera arquivos nem serviços externos (S3, marketplace).
_Evitar_: tool segura, consulta

**Tool de ação**:
Uma Tool que altera arquivos locais ou serviços externos.
_Evitar_: tool destrutiva, tool de escrita

### Pacotes

**Pacote**:
Um arquivo `.cmpkg` com os arquivos de uma solução e o Manifesto expandido.
_Evitar_: plugin, zip

**Manifesto de origem**:
O arquivo `manifesto.server` ou `manifesto.local`, com regras que selecionam os arquivos do Pacote. O `manifesto.server` tem prioridade.
_Evitar_: manifesto (sem qualificador), manifesto fonte

**Manifesto expandido**:
O arquivo `manifesto.dat` gerado no empacotamento, com a lista final de arquivos do Pacote.
_Evitar_: manifesto gerado, manifesto de deploy

**Dependência**:
Um Pacote e um padrão de versão (ex.: `"POS": "11.2.*"`) que outro Pacote exige.
_Evitar_: requisito, pré-requisito

### Publicação

**Ambiente**:
O destino de uma publicação no marketplace: `desenvolvimento`, `stage` ou `producao`.
_Evitar_: stage (como sinônimo genérico), servidor

**Liberação de produção**:
A autorização explícita, dada por uma pessoa ao iniciar o servidor MCP, para que um agente publique no Ambiente `producao`.
_Evitar_: modo produção

**Planejamento de deploy**:
A lista do que um deploy faria (pacotes, destinos no S3, notificações) sem alterar nada.
_Evitar_: deploy simulado (o deploy simulado renomeia arquivos locais)

**Deploy simulado**:
Um deploy que não envia arquivos ao S3 nem notifica o marketplace, mas pode renomear o pacote local.
_Evitar_: dry-run, planejamento
