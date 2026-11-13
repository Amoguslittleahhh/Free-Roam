#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
try() {
  echo "$1" > GripShots/fix/mag_override.txt
  echo "### $1"
  bash GripShots/fix/rh_mag.sh 2>&1 | grep -E "^RULE|min|HAND vs HAND|tip \(|knuckle|inside surface" | grep -v "arm " | cut -c1-135
}
for z in "$@"; do try "$z"; done
