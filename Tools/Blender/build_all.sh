#!/bin/bash
# Regenerates every model, one Blender job at a time (parallel jobs run the GPU out of memory).
# usage: Tools/Blender/build_all.sh            all
#        Tools/Blender/build_all.sh buildings  only that group: units | buildings
cd "$(dirname "$0")/../.."
B=/Applications/Blender.app/Contents/MacOS/Blender
run() { echo ">> $*"; $B -b --python "$@" 2>&1 | grep -E "^MODEL|Traceback|Error:|line [0-9]+, in" ; }
G=${1:-all}
if [ "$G" = all ] || [ "$G" = units ]; then
  run Tools/Blender/models/t34.py
  run Tools/Blender/models/panzer4.py
  run Tools/Blender/models/trucks.py
  run Tools/Blender/models/infantry.py
  run Tools/Blender/models/economy.py -- SovietDozer
  run Tools/Blender/models/economy.py -- GermanDozer
fi
if [ "$G" = all ] || [ "$G" = buildings ]; then
  run Tools/Blender/models/hq.py
  for n in SovietBarracks GermanBarracks SovietMotorPool GermanMotorPool SovietDepot GermanDepot; do
    run Tools/Blender/models/buildings.py -- $n
  done
  for n in SovietHouse GermanHouse SovietPlant GermanPlant SupplyPile; do
    run Tools/Blender/models/economy.py -- $n
  done
fi
echo ALLDONE
