# SSH Configuration Action

Configura ambiente SSH para clonagem de repositórios e submódulos em runners Windows.

## 📋 Visão Geral

Este action automatiza a configuração completa do SSH em ambientes Windows para autenticação com repositórios Git, especialmente útil para:

- Clonagem de repositórios privados
- Operações com submódulos Git
- Autenticação segura sem senhas
- Configuração automática de chaves de host conhecidos

## 🚀 Uso Básico

```yaml
- name: Configurar SSH
  uses: ColibriAgile/build-tools/.github/actions/ssh@master
  with:
    ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
```

## 📥 Inputs

| Input | Descrição | Obrigatório | Padrão |
|-------|-----------|-------------|---------|
| `ssh-private-key` | Chave privada SSH para autenticação | ✅ Sim | - |

### Formato da Chave Privada

A chave deve estar no formato OpenSSH padrão:

```
-----BEGIN OPENSSH PRIVATE KEY-----
b3BlbnNzaC1rZXktdjEAAAAABG5vbmUAAAAEbm9uZQAAAAAAAAAB...
...
-----END OPENSSH PRIVATE KEY-----
```

## 🔧 Funcionalidades

### ✅ Configuração Automática

1. **📁 Criação do Diretório SSH**
   - Cria `%USERPROFILE%\.ssh` se não existir
   - Configuração no perfil do usuário atual

2. **🔑 Instalação da Chave Privada**
   - Salva como `id_ed25519` no formato ASCII
   - Validação de formato e conteúdo
   - Adição automática de quebra de linha final

3. **🔒 Configuração de Permissões**
   - Restringe acesso apenas ao usuário atual
   - Usa PowerShell ACL ou icacls como fallback
   - Segurança compatível com Windows

4. **🌐 Known Hosts**
   - Adiciona chaves do GitHub automaticamente
   - Suporte a ed25519 e RSA
   - Previne prompts de confirmação

5. **⚙️ Configuração do Git**
   - Configura `core.sshCommand` globalmente
   - Aponta para a chave e known_hosts corretos

6. **🧪 Teste de Conectividade**
   - Verifica conexão com `git@github.com`
   - Fallback com `StrictHostKeyChecking=no`
   - Feedback claro sobre o status

## 🗂️ Estrutura de Arquivos Criada

```
%USERPROFILE%\.ssh\
├── id_ed25519          # Chave privada SSH
└── known_hosts         # Chaves de hosts conhecidos (GitHub)
```

## 📖 Exemplos de Uso

### Uso Simples

```yaml
steps:
  - name: Configurar SSH
    uses: ColibriAgile/build-tools/.github/actions/ssh@master
    with:
      ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
      
  - name: Clonar repositório privado
    run: git clone git@github.com:empresa/repo-privado.git
```

### Uso com Checkout e Submódulos

```yaml
steps:
  - name: Configurar SSH
    uses: ColibriAgile/build-tools/.github/actions/ssh@master
    with:
      ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
      
  - name: Checkout com submódulos
    uses: actions/checkout@v5
    with:
      submodules: recursive
      ssh-key: ${{ secrets.SSH_PRIVATE_KEY }}
```

### Workflow Completo

```yaml
name: Build com Repositórios Privados

on:
  push:
    branches: [master, production]

jobs:
  build:
    runs-on: windows-latest
    
    steps:
      - name: Configurar SSH
        uses: ColibriAgile/build-tools/.github/actions/ssh@master
        with:
          ssh-private-key: ${{ secrets.SSH_PRIVATE_KEY }}
          
      - name: Checkout
        uses: actions/checkout@v5
        with:
          submodules: true
          
      - name: Operações Git adicionais
        run: |
          git clone git@github.com:empresa/bibliotecas.git
          git clone git@github.com:empresa/configs.git
```

## 🔐 Configuração de Secrets

### 1. Gerar Chave SSH

```bash
# Gerar par de chaves ed25519
ssh-keygen -t ed25519 -C "your.email@example.com" -f ~/.ssh/github_key

# Visualizar chave pública para adicionar ao GitHub
cat ~/.ssh/github_key.pub

# Visualizar chave privada para adicionar ao secret
cat ~/.ssh/github_key
```

### 2. Adicionar ao GitHub

**Chave Pública (Deploy Key ou SSH Key):**
1. Vá para Settings → SSH and GPG keys
2. Clique em "New SSH key"
3. Cole o conteúdo da chave pública

**Chave Privada (Secret):**
1. Vá para Settings → Secrets and variables → Actions
2. Clique em "New repository secret"
3. Nome: `SSH_PRIVATE_KEY`
4. Valor: Conteúdo completo da chave privada

## ⚠️ Considerações de Segurança

### ✅ Boas Práticas

- Use chaves ed25519 (mais seguras e rápidas)
- Mantenha chaves privadas apenas em secrets
- Use deploy keys específicas por repositório quando possível
- Monitore logs para detectar problemas de autenticação

### 🚫 Evitar

- Nunca commite chaves privadas no código
- Não use a mesma chave para múltiplos propósitos
- Evite chaves sem passphrase em ambientes compartilhados

## 🐛 Troubleshooting

### Problema: "Permission denied (publickey)"

**Causa:** Chave não configurada corretamente ou não adicionada ao GitHub

**Solução:**
```yaml
- name: Debug SSH
  run: |
    ssh -vT git@github.com
    cat $env:USERPROFILE\.ssh\id_ed25519.pub
```

### Problema: "Host key verification failed"

**Causa:** GitHub não está no known_hosts

**Solução:** O action já resolve isso automaticamente, mas pode forçar:
```yaml
- name: Adicionar GitHub ao known_hosts
  run: ssh-keyscan github.com >> $env:USERPROFILE\.ssh\known_hosts
```

### Problema: Timeout de conexão

**Causa:** Firewall ou proxy bloqueando SSH

**Solução:** Use HTTPS com token:
```yaml
- name: Configurar Git com HTTPS
  run: |
    git config --global url."https://x-access-token:${{ secrets.GITHUB_TOKEN }}@github.com/".insteadOf "git@github.com:"
```

## 📊 Logs e Debugging

O action fornece logs detalhados:

```
✅ SSH configurado e testado com sucesso
📁 Diretório SSH criado: C:\Users\runner\.ssh
🔑 Permissões da chave SSH configuradas usando PowerShell ACL
🌐 Chave ed25519 do GitHub adicionada
🌐 Chave RSA do GitHub adicionada
⚙️ Git configurado para usar SSH
```

### Logs de Erro Comuns

```
❌ SSH configurado, mas teste de conectividade falhou
⚠️ Resultado do teste SSH: [detalhes do erro]
Info: Falha ao configurar permissões da chave SSH (não é crítico)
```

## 🔄 Compatibilidade

- **SO:** Windows (runners `windows-latest`, `windows-2022`, `windows-2019`)
- **Shell:** PowerShell 5.1+
- **Git:** Qualquer versão com suporte SSH
- **Chaves:** ed25519, RSA, ECDSA

## 📚 Referências

- [GitHub SSH Documentation](https://docs.github.com/en/authentication/connecting-to-github-with-ssh)
- [OpenSSH Windows](https://docs.microsoft.com/en-us/windows-server/administration/openssh/openssh_overview)
- [Git SSH Configuration](https://git-scm.com/docs/git-config#Documentation/git-config.txt-coresshCommand)

---

## 🤝 Contribuição

Para melhorias neste action:

1. Teste mudanças em repositório de exemplo
2. Verifique compatibilidade com diferentes tipos de chave
3. Atualize documentação conforme necessário
4. Considere impacto em workflows existentes
