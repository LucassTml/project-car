#!/bin/bash
# Makes the zip for friends from Build/.   Tools/package.sh [version]
cd "$(dirname "$0")/.."; V="${1:-8.0}"; D="Dist/OficinaKawaii-$V"; rm -rf "$D" "Dist/OficinaKawaii-$V-Windows.zip"; mkdir -p "$D"
for f in Build/*; do case "$(basename "$f")" in *BackUpThisFolder*|*DoNotShip*) ;; *) cp -r "$f" "$D/";; esac; done
sed 's/$/\r/' Tools/LEIA-ME.txt > "$D/LEIA-ME.txt"
[ -f Dist/OficinaKawaii-Guia.pdf ] && cp Dist/OficinaKawaii-Guia.pdf "$D/Guia do jogo (tem spoilers).pdf"
# files for the update button: versao.json goes into the zip, into Build/ and, with the .pack, next to the zip in the release
rm -rf Dist/update; python -I -X utf8 Tools/update_pack.py "$D" "$V" Dist/update "https://github.com/LucassTml/project-car/releases/download/v$V" "Tools/novidades/$V.txt"; cp Dist/update/versao.json Build/versao.json
( cd Dist && /c/Windows/System32/tar.exe -a -cf "OficinaKawaii-$V-Windows.zip" "OficinaKawaii-$V" ); rm -rf "$D"
python -I -c "
import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); print(len(z.namelist()),'files, damaged:',z.testzip()); print([n for n in z.namelist() if n.endswith(('.exe','.txt'))])" "Dist/OficinaKawaii-$V-Windows.zip"; ls -la Dist/*.zip | cut -c24-
