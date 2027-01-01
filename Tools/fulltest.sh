#!/bin/bash
# Every automatic check of a build, J games at a time (default 3).   Tools/fulltest.sh <out folder>
cd "$(dirname "$0")/.."; export OUT="$1"; mkdir -p "$OUT"; export LINES_MAX=6
one() { case $1 in custom) export ST=460;; vale10*|mato11*|carona11*|voando*) export ST=420;; *) export ST=300;; esac; ./selftest.sh "$1" 2>&1 | grep -v "^shot" | cut -c1-330; }; export -f one
echo ${MODES:-custom vale10-r mato11 vale10-m carona11 vale10-p voando10 sim flow loja10 motor10 v5 v7 v6 v7b swap mysaves-0 hands road booth8 fest pc8 loja8 rua8 barn8 bolo8 zebra8 touch-1 touch-2 bookpics leak mysaves-99 plugs menu8 rua9 item9 loja9 guincho9 dica9 fraco9 poke-stock poke-kits carro11 carro11-itens erro11 banco11 bujao11-1 bujao11-2 salas11 bike11 rua11 yard11 raiz11 gente11 v12 ordem12 costas12 gait12 potes12 oficina12 guincho12 cacamba12 agua12 agua12-m batida13 uso13 cinta13 mapa13 abre13 vista13 v13visual} | tr ' ' '\n' | xargs -P ${J:-3} -I{} bash -c 'one {}'
[ -n "$MODES" ] || Tools/storytests.sh "$OUT/story" quests tutorial campaign folk oldsave coach saveload missions cargo engine 2>&1 | tail -14 | cut -c1-260
echo "ALL TESTS RAN"
