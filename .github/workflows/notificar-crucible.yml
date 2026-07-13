name: Notificar Crucible - dev

on:
  workflow_dispatch:  # Adiciona suporte à execução manual
  push:
    branches:
      - '**'

jobs:
  notify_crucible:
    uses: ColibriAgile/build-tools/.github/workflows/crucible.yml@master
    with:
      repo_key: build-tools      
    secrets: inherit
