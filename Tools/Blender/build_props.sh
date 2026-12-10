#!/bin/bash
# Regenerates the map props, one Blender job at a time.   usage: build_props.sh [Name ...]
cd "$(dirname "$0")/../.."
B=/Applications/Blender.app/Contents/MacOS/Blender
NAMES=${@:-"PineA PineB PineC BirchA BirchB Boulder BoulderBig RuinHouseA RuinHouseB Izba IzbaB Haystack Windmill Church Embankment Hedgehog WireFence Pole Sandbags PlankFence Crates Barrels LogPile Debris"}
for n in $NAMES; do $B -b --python Tools/Blender/models/props.py -- $n 2>&1 | grep -E "^MODEL|Traceback|Error:|line [0-9]+, in"; done
echo ALLDONE
