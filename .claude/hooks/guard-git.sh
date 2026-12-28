#!/usr/bin/env bash
input=$(cat)

if grep -qE '(^|[^[:alnum:]])gh[[:space:]]+(pr|issue|release)[[:space:]]' <<<"$input" \
  && grep -qiE 'generated with|claude\.com/claude-code' <<<"$input"; then
  echo "Bloqueado: o CLAUDE.md proíbe atribuição a IA em PR, issue e release. Remova a linha e tente de novo." >&2
  exit 2
fi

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
