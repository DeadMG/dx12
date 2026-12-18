#!/usr/bin/env bash
# Opens Game.sln in Visual Studio. Run from Git Bash (or any bash on Windows).
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")"
sln="Game.sln"

# Find the latest Visual Studio install via vswhere, which ships with VS 2017+.
vswhere="/c/Program Files (x86)/Microsoft Visual Studio/Installer/vswhere.exe"
if [[ -x "$vswhere" ]]; then
    devenv="$("$vswhere" -latest -prerelease -property productPath | tr -d '\r')"
    if [[ -n "$devenv" ]]; then
        command -v cygpath >/dev/null && devenv="$(cygpath -u "$devenv")"
        "$devenv" "$sln" &>/dev/null &
        disown
        exit 0
    fi
fi

# Fall back to whatever program is associated with .sln files.
cmd.exe //c start "" "$sln"
