#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
for c in "$@"; do
  echo "$c" > GripShots/fix/firing_override.txt; echo "### $c"
  bash GripShots/fix/rh_fast.sh 3 2>&1 | grep -E "^RULE (1|2|3|5|7|9)" | sed 's/(.*)//' | tr '\n' ' '; echo
  d=HoldScans/$(ls -t HoldScans | head -1); echo "$d"
  sed -n '/^RIGHT hand, real mesh/,/^LEFT hand, real/p' $d/report.txt | grep -E "^  (palm|thumb|index|middle|ring|little)   *min" | cut -c1-110 | grep -v TOUCHING$
  grep -m1 "axis clearance" $d/report.txt | cut -c1-120
  grep -A25 "^RULE 7" $d/report.txt | grep -E "^  RIGHT" | grep -v "index:\|thumb grips" | cut -c1-100
  unity command editor.playmode stop >/dev/null 2>&1; sleep 3
done
rm -f GripShots/fix/firing_override.txt; echo 0 > GripShots/fix/rightonly.txt
