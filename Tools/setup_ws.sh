#!/bin/bash
# Prepares a fresh git worktree for work: copies Unity's import cache from the main checkout (saves ~10 minutes of importing).
cd "$(dirname "$0")/.."; M="$(dirname "$(git rev-parse --path-format=absolute --git-common-dir)")"; git config core.longpaths true
[ -d Library ] || cp -r "$(cygpath -u "$M")/Library" Library; mkdir -p TestOutput; ls Library | wc -l; echo "ready: $PWD"
