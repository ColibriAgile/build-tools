# Executar com Python + Invoke

Action composta para executar tasks do Invoke em runners Windows do GitHub Actions, útil para empacotamento com cxFreeze (ou outras automações Python). Ela garante Python no PATH, instala dependências essenciais e valida as tasks antes de executá-las.

## Requisitos

- Runner Windows (pwsh).
- Python instalado no runner.
- `tasks.py` no diretório de trabalho, com as tasks do Invoke.

## Inputs

- `working-dir`: Diretório onde as tasks serão executadas. Padrão: `.`
- `python-dir`: Diretório raiz do Python (onde fica `python.exe`). Ex.: `C:\\Python311` ou `${{ env.pythonLocation }}` quando usar `actions/setup-python`. Padrão: `C:/Python311-32` (ajuste conforme o seu ambiente/runner).
- `tasks`: Lista de tasks do Invoke a executar. Uma por linha ou separadas por vírgula. Parâmetros são suportados, por exemplo: `empacotar --build-number=123`.

## Exemplos de uso

Usando Python do `actions/setup-python`:

```yaml
- name: Checkout
  uses: actions/checkout@v4

- name: Setup Python
  uses: actions/setup-python@v5
  with:
    python-version: '3.11'

- name: Empacotar com cxFreeze
  uses: ColibriAgile/build-tools/.github/actions/invoke@master
  with:
    python-dir: ${{ env.pythonLocation }}
    working-dir: .
    tasks: |
      preparar_ambiente
      empacotar --build-number=${{ github.run_number }}
```

Usando Python fixo (self-hosted):

```yaml
- name: Empacotar
  uses: ColibriAgile/build-tools/.github/actions/invoke@master
  with:
    python-dir: C:\\Python311
    working-dir: caminho/do/projeto
    tasks: |
      limpar
      empacotar --build-number=42 --variant=win32
```

Também é possível separar tasks por vírgula:

```yaml
with:
  tasks: preparar_ambiente, empacotar --build-number=${{ github.run_number }}
```

## O que a action faz

- Adiciona `python-dir` e `Scripts/` ao PATH do job (persistente entre steps).
- Atualiza `pip` e instala `invoke`, `virtualenv` e `virtualenvwrapper-win`.
- Valida a presença do `tasks.py` no `working-dir`.
- Confere se as tasks informadas existem (`invoke -l`).
- Executa cada task, respeitando os parâmetros fornecidos.

## Notas

- Recomenda-se usar `actions/setup-python` e passar `${{ env.pythonLocation }}` em `python-dir`.
- A validação de tasks é por nome; evite nomes ambíguos.
- Projetada para Windows (pwsh). Para Linux/macOS, é necessário adaptar.

