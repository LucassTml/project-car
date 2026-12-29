#!/bin/bash
# Tools/tl.sh <out.jpg> <columns> <width> <pictures...>: one sheet of many pictures
o="$1"; c=$2; w=$3; shift 3; n=$#; a=(); f=""; i=0; for p in "$@"; do a+=(-i "$p"); f+="[$i]scale=$w:-2,setsar=1,format=rgb24[a$i];"; i=$((i+1)); done
[ $n = 1 ] && { ffmpeg -v error -y -i "$1" -vf "scale=$w:-2" "$o"; exit; }
l=""; h=$(ffprobe -v error -select_streams v -show_entries stream=width,height -of csv=p=0 "$1" | awk -F, -v w=$w '{print int(w*$2/$1/2+.5)*2}'); m=""; for ((k=0;k<n;k++)); do m+="[a$k]"; l+="$((k%c*w))_$((k/c*h))|"; done
ffmpeg -v error -y "${a[@]}" -filter_complex "$f${m}xstack=inputs=$n:layout=${l%|}:fill=black" -frames:v 1 "$o"
