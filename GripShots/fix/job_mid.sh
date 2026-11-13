#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
for c in "50 40 26" "45 48 30"; do
  set -- $c
  python - "$1" "$2" "$3" <<'PY'
import json,sys
f='Assets/Resources/SarHoldRefined.json'; d=json.load(open(f)); a=[float(x) for x in sys.argv[1:4]]
d['l']['mcp'][1],d['l']['pip'][1],d['l']['dip'][1]=a; json.dump(d,open(f,'w'))
PY
  echo "### middle $c"; bash GripShots/fix/rh_fast.sh 1 2>&1 | grep -E "^RULE (1|2|7)" | sed 's/(.*)//' | tr '\n' ' '; echo
  d=HoldScans/$(ls -t HoldScans | head -1); grep -E "PENETRATES|HAND vs HAND: FAIL" $d/report.txt | cut -c1-120; grep -A30 "^RULE 7" $d/report.txt | grep -E "^  LEFT" | cut -c1-100
  unity command editor.playmode stop >/dev/null 2>&1; sleep 3
done
echo 0 > GripShots/fix/rightonly.txt
