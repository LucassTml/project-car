#!/bin/bash
# Publishes clean snapshots to the public repository: one commit per version, no README, no notes for helpers, no private e-mail address. The private repository (origin) stays as it is.
#   Tools/public.sh <version tag...>   first time: v3.0 v4.0 v5.0 v6.0 v7.0; later only the new tag
set -e; cd "$(dirname "$0")/.."; REPO=LucassTml/project-b-car; ID=$(gh api user -q .id); L=$(gh api user -q .login)
export GIT_AUTHOR_NAME="$L" GIT_COMMITTER_NAME="$L" GIT_AUTHOR_EMAIL="$ID+$L@users.noreply.github.com" GIT_COMMITTER_EMAIL="$ID+$L@users.noreply.github.com"
gh repo view $REPO >/dev/null 2>&1 || gh repo create $REPO --public --description "Project car: a game about building Brazilian cars, made with Unity"
git remote get-url public >/dev/null 2>&1 || git remote add public "https://github.com/$REPO.git"; git fetch -q public 2>/dev/null || true; P=$(git rev-parse -q --verify refs/remotes/public/main || true); R=()
PRIVATE="$(git config user.email | cut -d@ -f1)|$USERNAME|Claude-[D]ata"      # must not appear anywhere in a public snapshot
for t in "$@"; do
  export GIT_INDEX_FILE="$(git rev-parse --git-dir)/index_public" GIT_AUTHOR_DATE="$(git log -1 --format=%cI $t)"; export GIT_COMMITTER_DATE="$GIT_AUTHOR_DATE"; rm -f "$GIT_INDEX_FILE"; git read-tree "$t"; git rm -q -f --cached --ignore-unmatch README.md BRIEF.md
  if git grep -I -l --cached -i -E "$PRIVATE" >/dev/null; then echo "private text in $t:"; git grep -I -l --cached -i -E "$PRIVATE"; exit 1; fi
  P=$(git commit-tree "$(git write-tree)" ${P:+-p $P} -m "Project B-Car ${t#v}" -m "Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>"); R+=("$P:refs/tags/$t"); echo "$t -> ${P:0:8}"; rm -f "$GIT_INDEX_FILE"; unset GIT_INDEX_FILE
  git push -q public "$P:refs/heads/main" "$P:refs/tags/$t"
done
git log --format='%h %an <%ae> %s' $P | head
