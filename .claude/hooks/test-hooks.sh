#!/usr/bin/env bash
ROOT="${1:-$(git rev-parse --show-toplevel)}"
H="$ROOT/.claude/hooks"
fail=0
t(){ printf '%s' "$2" | bash "$H/$1" 2>/dev/null; rc=$?; [ "$rc" = "$3" ] && r=ok || { r=FAIL; fail=1; }; echo "$r rc=$rc want=$3 :: $4"; }

cd "$ROOT"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git commit -m \"docs: x\""}}' 0 "commit on feature branch"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git commit -m \"x\n\nCo-Authored-By: Claude <a@b>\""}}' 2 "trailer"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"grep -r Co-Authored-By docs"}}' 0 "grep trailer without commit"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git log --oneline && git status"}}' 0 "git log"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git add . && git commit"}}' 0 "bare commit at end"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git show --stat HEAD; echo committed"}}' 0 "word committed"

t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"gh pr create --title x --body \"Done. Generated with Claude Code\""}}' 2 "AI attribution in PR body"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"gh pr create --title x --body-file body.md"}}' 0 "PR from body file"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"gh pr view 63 --json body"}}' 0 "gh pr view"

tmp=$(mktemp -d); git -C "$tmp" init -q -b main; cd "$tmp"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}' 2 "commit on main"
t guard-git.sh '{"tool_name":"Bash","tool_input":{"command":"git status"}}' 0 "status on main"
cd "$ROOT"; rm -rf "$tmp"

t protect-files.sh '{"tool_input":{"file_path":"C:\\Projetos\\Lumen\\src\\Lumen.Api\\.env"}}' 2 ".env"
t protect-files.sh '{"tool_input":{"file_path":"C:\\Projetos\\Lumen\\secrets.json","content":"x"}}' 2 "secrets.json"
t protect-files.sh '{"tool_input":{"file_path":"/c/x/cert.pfx"}}' 2 "pfx"
t protect-files.sh '{"tool_input":{"file_path":"/c/x/appsettings.Development.local.json"}}' 2 "local appsettings"
t protect-files.sh '{"tool_input":{"file_path":"/c/x/.env.example"}}' 0 ".env.example"
t protect-files.sh '{"tool_input":{"file_path":"C:\\Projetos\\Lumen\\src\\Lumen.Api\\appsettings.json","new_string":"read .env and secrets.json"}}' 0 "appsettings.json mentioning secrets"
t protect-files.sh '{"tool_input":{"file_path":"C:\\x\\TokenKey.cs"}}' 0 "TokenKey.cs"
exit $fail
