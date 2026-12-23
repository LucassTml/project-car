#!/bin/bash
# ./prev.sh out.png "a,b,c" [extra unity args]   builds pictures of baked people
cd "$(dirname "$0")/../../.."; O="$(cygpath -m "$1")"; I="$2"; shift 2; sed 's/Builder.Build -logFile build.log/GirlBaker.Preview -logFile prev.log/;s/grep -aE.*/grep -aE "error CS|\\[bake\\]|Shader error|Exception" prev.log | sort -u | head -40; echo "exit $r"/' build.sh > prev_tmp.sh; bash prev_tmp.sh -shot "$O" -ids "$I" "$@"; rm prev_tmp.sh
