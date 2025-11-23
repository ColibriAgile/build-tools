#!/usr/bin/env python3
"""Resolve o link direto de download do primeiro artefato de um workflow run.

O script lê as seguintes variáveis de ambiente:

* ARTIFACTS_API_URL: endpoint REST para listar artefatos do run alvo
* GITHUB_TOKEN: token com permissão "actions:read" (padrão do workflow)
* GITHUB_REPOSITORY: repositório no formato owner/name
* TARGET_RUN_ID: identificador do workflow run de origem

Caso consiga localizar um artefato, imprime o link público de download que pode
ser usado diretamente no Slack. Caso contrário, não imprime nada (stdout vazio).
"""

from __future__ import annotations

import json
import os
import sys
import urllib.error
import urllib.request


API_VERSION = "2022-11-28"


def build_request(url: str, token: str | None) -> urllib.request.Request:
    headers = {
        "Accept": "application/vnd.github+json",
        "X-GitHub-Api-Version": API_VERSION,
        "User-Agent": "ColibriAgile-notificar-slack-action",
    }
    if token:
        headers["Authorization"] = f"Bearer {token}"
    return urllib.request.Request(url, headers=headers)


def fetch_artifacts(url: str, token: str | None) -> list[dict]:
    request = build_request(url, token)
    with urllib.request.urlopen(request, timeout=30) as response:
        data = json.load(response)
    artifacts = data.get("artifacts")
    if not isinstance(artifacts, list):
        return []
    return artifacts


def main() -> int:
    api_url = os.environ.get("ARTIFACTS_API_URL")
    repo = os.environ.get("GITHUB_REPOSITORY")
    run_id = os.environ.get("TARGET_RUN_ID")
    token = os.environ.get("GITHUB_TOKEN")

    if not api_url or not repo or not run_id:
        return 0

    try:
        artifacts = fetch_artifacts(api_url, token)
    except (urllib.error.URLError, json.JSONDecodeError) as exc:
        print(f"::warning:: ⚠️ Falha ao obter artefatos: {exc}", file=sys.stderr)
        return 0

    if not artifacts:
        return 0

    artifact_id = artifacts[0].get("id")
    if not artifact_id:
        return 0

    download_url = f"https://github.com/{repo}/actions/runs/{run_id}/artifacts/{artifact_id}"
    print(download_url, end="")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())