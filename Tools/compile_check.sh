#!/bin/bash
# Compiles the game scripts with Unity's own C# compiler but without starting Unity (uses the reference list from Unity's last build). Usage: Tools/compile_check.sh
D="C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Data"; CSC=$(ls -d "$D"/DotNetSdk/sdk/*/Roslyn/bincore/csc.dll | head -1); CC=${CC_DIR:-_work/cc}; mkdir -p $CC; rc=0   # CC_DIR: another output folder, so two checks can run side by side
for a in Assembly-CSharp Assembly-CSharp-Editor; do
  R=$(ls -t Library/Bee/artifacts/*/$a.rsp | head -1)
  grep -vE '^"?Assets/.*\.cs"?$|^-(out|refout|analyzer|additionalfile|warnaserror)' "$R" | sed "s#Library/Bee/artifacts/[^/]*/Assembly-CSharp.ref.dll#$CC/Assembly-CSharp.dll#" > $CC/$a.rsp
  if [ $a = Assembly-CSharp ]; then find Assets -name '*.cs' -not -path '*/Editor/*' -not -path '*/_Recovery/*'; else find Assets -path '*/Editor/*' -name '*.cs'; fi | sed 's/.*/"&"/' >> $CC/$a.rsp
  "$D/DotNetSdk/dotnet.exe" "$CSC" -nologo -noconfig -out:$CC/$a.dll @$CC/$a.rsp > $CC/$a.log 2>&1 || rc=1
  echo "$a: $(grep -c 'error CS' $CC/$a.log) errors, $(grep -c 'warning CS' $CC/$a.log) warnings"; grep 'error CS' $CC/$a.log | sort -u | head -20
done; exit $rc
