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
  run Tools/Blender/models/tiger.py
  run Tools/Blender/models/trucks.py
  run Tools/Blender/models/infantry.py
  run Tools/Blender/models/economy.py -- SovietDozer
  run Tools/Blender/models/economy.py -- GermanDozer
  run Tools/Blender/models/panzer4.py
  run Tools/Blender/models/infantry_special.py
  run Tools/Blender/models/vehicles.py
  run Tools/Blender/models/planes.py
  run Tools/Blender/models/flak.py
  run Tools/Blender/models/howitzers.py
fi
if [ "$G" = all ] || [ "$G" = buildings ]; then
  run Tools/Blender/models/hq.py
  for n in SovietBarracks GermanBarracks SovietMotorPool GermanMotorPool SovietDepot GermanDepot SovietHouse GermanHouse SovietPlant GermanPlant; do
    run Tools/Blender/models/buildings2.py -- $n   # the five buildable types (larger, detailed)
  done
  run Tools/Blender/models/economy.py -- SupplyPile
  run Tools/Blender/models/airfield.py
  run Tools/Blender/models/defences.py
  run Tools/Blender/models/scaffold.py   # building-site scaffolds, one per footprint
fi
echo ALLDONE
