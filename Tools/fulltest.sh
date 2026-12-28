#!/bin/bash
# Every automatic check of a build, two games at a time.   Tools/fulltest.sh <out folder>
cd "$(dirname "$0")/.."; export OUT="$1"; mkdir -p "$OUT"; export LINES_MAX=6
P_() { ST=${ST:-240} ./selftest.sh "$@" 2>&1 | grep -v "^shot" | cut -c1-330; }
P() { P_ "$@"; }; P sim flow; P loja10 motor10; P vale10-r vale10-m; P vale10-p voando10; P ingles10; P v5 v7; P v6 v7b; P swap mysaves-0; P hands road; ST=460 P_ custom & P booth8; P booth8; P fest; wait; P pc8 loja8; P rua8 barn8; P bolo8 zebra8; P touch-1 touch-2; P bookpics leak; P mysaves-99 hitch; P plugs menu8; P rua9 item9; P loja9 guincho9; P dica9 fraco9; P poke-stock poke-kits
Tools/storytests.sh "$OUT/story" quests tutorial campaign folk oldsave coach saveload missions cargo engine 2>&1 | tail -14 | cut -c1-260
echo "ALL TESTS RAN"
