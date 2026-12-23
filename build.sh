#!/bin/bash
# Builds Build/OficinaKawaii.exe. At most two Unity editors run at once on this machine (memory), so this may wait for a free slot.
cd "$(dirname "$0")"; L="$(cygpath -u "$TEMP")/oficina_unity"; mkdir -p "$L"
while :; do for s in 1 2; do if mkdir "$L/slot$s" 2>/dev/null; then SLOT="$L/slot$s"; break 2; fi; o=$(cat "$L/slot$s/pid" 2>/dev/null); if [ -n "$o" ] && ! kill -0 "$o" 2>/dev/null; then rm -rf "$L/slot$s"; fi; done; sleep 3; done
echo $$ > "$SLOT/pid"; trap 'rm -rf "$SLOT"' EXIT
P="$(cygpath -w "$PWD")"; D=""
if [ ${#P} -gt 120 ]; then D="U:"; subst.exe U: "$P" 2>/dev/null; P="U:\\"; fi
python Tools/hidden.py 1500 "C:\\Program Files\\Unity 6000.3.12f1\\Editor\\Unity.exe" -batchmode -projectPath "$P" -executeMethod Builder.Build -logFile build.log "$@"; r=$?
[ -n "$D" ] && MSYS2_ARG_CONV_EXCL='*' subst.exe U: /d
grep -aE "error CS|\[build\]|\[bake\]|Shader error|Exception|Licens.*(fail|error)" build.log | sort -u | head -40; echo "exit $r"
