# Servidor MCP no mesmo executável, via stdio

Um agente precisa usar os Comandos do BuildTools na máquina da pessoa que desenvolve. O servidor MCP é o comando `BuildTools.exe mcp`, no mesmo executável da CLI, com transporte stdio. Assim, a CLI e o servidor usam os mesmos serviços, a mesma versão e o mesmo instalador.

## Opções consideradas

- **Projeto separado (`BuildTools.Mcp`)**: isola as dependências do SDK MCP, mas exige outra distribuição e outro instalador, e as versões da CLI e do servidor podem divergir.
- **Transporte HTTP**: permite um servidor central, mas exige autenticação, hospedagem e controle de acesso aos arquivos locais e às credenciais AWS.

## Consequências

- No stdio, o stdout é o canal do protocolo. No modo `mcp`, nenhuma saída do Spectre.Console vai para o stdout: o console padrão vai para o stderr, e as Tools de ação capturam as mensagens e as devolvem no resultado.
- O build Release usa `PublishTrimmed`. O servidor registra as Tools com `WithTools<T>()` (não com `WithToolsFromAssembly()`), e todos os tipos de parâmetro e resultado, incluindo enums, ficam num `JsonSerializerContext` gerado.
