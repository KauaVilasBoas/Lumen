#!/usr/bin/env bash
input=$(cat)

grep -qE 'git[^|;&]*[[:space:]]commit([[:space:]]|\\|"|$)' <<<"$input" || exit 0

if grep -qi 'co-authored-by' <<<"$input"; then
  echo "Bloqueado: o CLAUDE.md proíbe trailer Co-Authored-By nos commits. Refaça o commit sem o trailer." >&2
  exit 2
fi

if [ "$(git branch --show-current 2>/dev/null)" = "main" ]; then
  echo "Bloqueado: nunca commitar direto na main. Crie a branch em um comando separado (git switch -c <tipo>/<nome>) e então commite." >&2
  exit 2
fi

exit 0
