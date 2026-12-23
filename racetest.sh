#!/bin/bash
# The test driver runs race events at 5x speed: ./racetest.sh <out folder> <event id> <car id> <game seconds>
O="$1/q_$2"; cd "$(dirname "$0")"; CT=${CT:-280} ./cam.sh "$O" "do:car_$3;wait:1;do:race_$2;wait:2;s0;do:fast;wait:40;s1;do:raceinfo;wait:$4;do:raceinfo;wait:.1;s2" >/dev/null; echo "== $2 ($3)"; grep -aE "\[fun\]" "$O/player_cam.log" | cut -c1-260 | tail -4; grep -A3 -E "^(ERROR|FAIL|DONE)" "$O/log_cam.txt" | head -5 | cut -c1-220
