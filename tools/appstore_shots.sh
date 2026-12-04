#!/bin/bash
# App-Store-Bilder: $1 = Breite, $2 = Höhe, $3 = Präfix
source $HOME/rc.sh; cd "$P"
W=$1; H=$2; X=$3
pre(){ c "setcr 2480000 1240" 5 >/dev/null; c "call Attend" 5 >/dev/null; c "day $1" 5 >/dev/null; }
c "gvsize $W $H" 10
# 1 Basis
pre 0.3; c "call StopDrive" 5; c "travel moon" 5; sleep 4; c "travel mars" 5; sleep 5; pre 0.3; c "rot 0" 5; c "zoom 70" 5; sleep 8; c "shot ${X}1" 15
# 2 Boss
pre 0.3; c "call DevMonster" 5; c "call StartMission" 5; sleep 9; c lookboss 5; c "zoom 40" 5; pre 0.3; sleep 6; c "shot ${X}2" 15; c "call DevMonKill" 5; sleep 2; c "call DevLootHere" 5
# 3 Flitzer
pre 0.3; c "call StartDrive" 5; c "call DevDriveDirty" 5; c "call DevDriveStraight" 5; sleep 10; pre 0.3; sleep 2; c "shot ${X}3" 15; c "call StopDrive" 5
# 4 Fangtrichter + Erzkanonen
pre 0.28; c lookcatch 5; c "zoom 90" 5; sleep 8; c "shot ${X}4" 15
# 5 Planet
pre 0.3; c "zoom 400" 5; sleep 8; c "shot ${X}5" 15
# 6 Upgrades
pre 0.3; c "zoom 70" 5; sleep 3; c "sheet upgrades" 5; sleep 3; c "shot ${X}6" 15; c closesheet 5
