#!/bin/bash
# Makes the zip for friends from Build/.   Tools/package.sh [version]
cd "$(dirname "$0")/.."; V="${1:-8.0}"; D="Dist/ProjectB-Car-$V"; rm -rf "$D" "Dist/ProjectB-Car-$V-Windows.zip"; mkdir -p "$D"
for f in Build/*; do case "$(basename "$f")" in *BackUpThisFolder*|*DoNotShip*) ;; *) cp -r "$f" "$D/";; esac; done
sed 's/$/\r/' Tools/LEIA-ME.txt > "$D/LEIA-ME.txt"
[ -f Dist/ProjectB-Car-Guia.pdf ] && cp Dist/ProjectB-Car-Guia.pdf "$D/Guia do jogo (tem spoilers).pdf"
# files for the update button: versao.json goes into the zip, into Build/ and, with the .pack, next to the zip in the release
rm -rf Dist/update; python -I -X utf8 Tools/update_pack.py "$D" "$V" Dist/update "https://github.com/LucassTml/project-car/releases/download/v$V" "Tools/novidades/$V.txt"; cp Dist/update/versao.json Build/versao.json
( cd Dist && /c/Windows/System32/tar.exe -a -cf "ProjectB-Car-$V-Windows.zip" "ProjectB-Car-$V" ); rm -rf "$D"
python -I -c "
import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); print(len(z.namelist()),'files, damaged:',z.testzip()); print([n for n in z.namelist() if n.endswith(('.exe','.txt'))])" "Dist/ProjectB-Car-$V-Windows.zip"; ls -la Dist/*.zip | cut -c24-
