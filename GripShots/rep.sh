#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
unity command eval 'var o=UnityEngine.Object.FindFirstObjectByType<OwnHands>(); return o.Report();' --json 2>&1 | python -c "
import sys,json
d=json.loads(sys.stdin.read()); print(d['data']['result']['result'])"
