#!/bin/bash
# Builds Build/Project B-Car.exe. At most two Unity editors run at once on this machine (memory), so this may wait for a free slot.
cd "$(dirname "$0")"; L="$(cygpath -u "$TEMP")/oficina_unity"; mkdir -p "$L"
while :; do for s in 1 2; do if mkdir "$L/slot$s" 2>/dev/null; then SLOT="$L/slot$s"; break 2; fi; o=$(cat "$L/slot$s/pid" 2>/dev/null); if [ -n "$o" ] && ! kill -0 "$o" 2>/dev/null; then rm -rf "$L/slot$s"; fi; done; sleep 3; done
echo $$ > "$SLOT/pid"; trap 'rm -rf "$SLOT"' EXIT
P="$(cygpath -w "$PWD")"; D=""
if [ ${#P} -gt 120 ]; then for x in U W Y R N O; do if subst.exe $x: "$P" >/dev/null 2>&1; then D="$x:"; P="$x:\\"; break; fi; done; fi  # own drive letter for every copy of the project
python Tools/hidden.py 1500 "C:\\Program Files\\Unity 6000.3.12f1\\Editor\\Unity.exe" -batchmode -projectPath "$P" -executeMethod Builder.Build -logFile build.log "$@"; r=$?
[ -n "$D" ] && MSYS2_ARG_CONV_EXCL='*' subst.exe $D /d
if [ -z "$REBUILD" ] && grep -aq "no valid script\|referenced script.*missing" build.log; then echo "stale script references in the cache, building again"; rm -rf "$SLOT"; f=Assets/Scripts/Characters/GirlRig.cs; sed -i '/^\/\/ cache key/d' $f; [ -n "$(tail -c1 $f)" ] && echo >> $f; echo "// cache key $(date +%s): a new text makes Unity import this script afresh" >> $f; export REBUILD=1; exec ./build.sh "$@"; fi
grep -aE "error CS|\[build\]|\[bake\]|Shader error|Exception|Licens.*(fail|error)" build.log | sort -u | head -40; echo "exit $r"
