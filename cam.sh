#!/bin/bash
# Screenshots from the built game: ./cam.sh <out folder> "name,x,y,z,yaw,pitch,hour;..."   See SelfTest.CamMode. Prints errors.
O="$(cygpath -m "$(mkdir -p "$1" && cd "$1" && pwd)")"; cd "$(dirname "$0")"; rm -f "$O/log_cam.txt"; python Tools/hidden.py ${CT:-100} "$(cygpath -w "$PWD/Build/Project B-Car.exe")" -selftest "$O" cam -views "$2" -screen-fullscreen 0 -popupwindow -screen-width ${W:-1280} -screen-height ${H:-720} -logFile "$O/player_cam.log" $XARGS >/dev/null 2>&1
grep -A3 -E "^(ERROR|FAIL|DONE|startup)" "$O/log_cam.txt" | cut -c1-300 | head -30; grep "^shot" "$O/log_cam.txt" | tr '\n' ' '
