#!/bin/bash
# one bounded Unity job: minimiser watcher for the duration only, then play mode stopped and the watcher killed. usage: bounded.sh <command...>
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
PID=$(powershell -NoProfile -Command "(Start-Process powershell -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"C:\Users\Tan Xuan Yu Alexus\Desktop\unity stuff\gta 6 ig\My project\Tools\keep_unity_hidden.ps1\"').Id")
"$@"
unity command editor.playmode stop >/dev/null 2>&1
powershell -NoProfile -Command "Stop-Process -Id $PID -Force" >/dev/null 2>&1
echo BOUNDED_DONE
