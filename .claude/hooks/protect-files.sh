#!/usr/bin/env bash
input=$(cat)

path=$(grep -oE '"file_path"[[:space:]]*:[[:space:]]*"[^"]*"' <<<"$input" | head -1)

if grep -qE '[/\\](\.env(\.[^/\\"]*)?|secrets\.json|appsettings\.[^/\\"]*\.local\.json|[^/\\"]*\.(pfx|snk|pem|key))"$' <<<"$path" \
  && ! grep -qE '\.env\.example"$' <<<"$path"; then
  echo "Bloqueado: arquivo de segredo. Segredos ficam em User Secrets ou variáveis de ambiente, nunca no repositório." >&2
  exit 2
fi

exit 0
