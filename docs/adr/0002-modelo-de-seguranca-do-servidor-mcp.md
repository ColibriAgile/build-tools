# Modelo de segurança do servidor MCP

Um agente chama as Tools sem a revisão linha a linha que uma pessoa faz na CLI, e o cliente MCP pode estar em modo automático. Por isso, o servidor MCP aplica 3 regras que a CLI não aplica: a Liberação de produção, os segredos só por variável de ambiente e os caminhos só absolutos.

## Regras

- **Liberação de produção**: sem `mcp --permitir-producao`, as Tools `deploy` e `notificar_market` rejeitam o Ambiente `producao`. A pessoa que configura o cliente MCP decide; o agente não decide. `forcar` em `desenvolvimento` e `stage` continua livre, com anotação destructive.
- **Segredos**: as Tools não têm parâmetros de segredo. O servidor lê `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `BUILDTOOLS_CHAVE_PERM` e `BUILDTOOLS_SENHA_PACOTE` do ambiente do processo. Um argumento de Tool fica no transcript do agente e nos logs do cliente. A Tool `empacotar` tem só `usarSenha: bool`.
- **Caminhos**: as Tools rejeitam caminhos relativos. O cliente MCP define o diretório de trabalho do servidor, e um caminho relativo aponta para um lugar que o agente não conhece.

## Opções consideradas

- **Só anotações MCP**: rejeitada. Num cliente em modo automático, o agente publica em produção sem barreira.
- **Produção fora do MCP**: rejeitada. A Liberação de produção dá o mesmo controle sem tirar a capacidade do agente.
- **Deploy simulado obrigatório antes do real**: rejeitada. Adiciona estado ao servidor. A Tool de leitura `planejar_deploy` cobre o caso "ver antes de publicar".
- **Segredo como argumento opcional (igual à CLI)**: rejeitada pelo vazamento no transcript.

## Consequências

- A CLI continua a aceitar `--aws-access-key`, `--aws-secret-key`, `--chave` e `--senha`. A diferença entre CLI e MCP é intencional.
- Todas as senhas de Pacote de uma sessão MCP são iguais. Um Pacote com outra senha exige outro servidor ou a CLI.
