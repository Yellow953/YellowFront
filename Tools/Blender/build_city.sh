#!/bin/bash
# Regenerates the city pieces for Moscow and Berlin, one Blender job at a time.   usage: build_city.sh [Name ...]
cd "$(dirname "$0")/../.."
B=/Applications/Blender.app/Contents/MacOS/Blender
NAMES=${@:-"MoscowBlockA MoscowBlockB MoscowBlockC MoscowRuinA BerlinBlockA BerlinBlockB BerlinBlockC BerlinBlockD BerlinRuinA BerlinRuinB BerlinRuinC Basil Brandenburg StreetLamp TramWreck Barricade Chimney"}
for n in $NAMES; do $B -b --python Tools/Blender/models/city.py -- $n 2>&1 | grep -E "^MODEL|Traceback|Error:|line [0-9]+, in"; done
echo ALLDONE
