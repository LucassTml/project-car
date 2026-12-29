#!/bin/bash
# Fast type-check without opening Unity. Usage: ./typecheck.sh
cd "$(dirname "$0")"; U="/c/Program Files/Unity 6000.3.12f1/Editor/Data"; W="C:/Program Files/Unity 6000.3.12f1/Editor/Data"
R="$(mktemp -d)/a.rsp"; { echo "-nologo -target:library -langversion:9.0 -nostdlib+ -nowarn:0649,0169,0414,0618,0436 -define:UNITY_EDITOR -out:$(cygpath -m "$(dirname "$R")")/o.dll"
for d in "$U"/Managed/UnityEngine/*.dll; do echo "-r:\"$(cygpath -m "$d")\""; done
echo "-r:\"$W/NetStandard/ref/2.1.0/netstandard.dll\""; for d in "$U"/NetStandard/compat/2.1.0/shims/netfx/*.dll; do echo "-r:\"$(cygpath -m "$d")\""; done
for d in $(ls Library/ScriptAssemblies/Unity.Postprocessing.Runtime.dll Build/OficinaKawaii_Data/Managed/Unity.Postprocessing.Runtime.dll 2>/dev/null | head -1); do [ -f "$d" ] && echo "-r:\"$d\""; done
find Assets -name '*.cs' | sed 's/.*/"&"/'; } > "$R"
D=$(ls -d "$U"/DotNetSdkRoslyn/csc.dll); dotnet "$(cygpath -m "$D")" "@$(cygpath -m "$R")" 2>&1 | grep -E "error|warning CS01" | sort -u | head -${1:-40}; echo "typecheck done"
