rm -f _work/grip/y*.txt _work/grip/done5
python _work/grip/fit3.py Remy glock17,mp5 420 3 x > _work/grip/y1.txt 2>&1 &
python _work/grip/fit3.py Remy r870,p90 420 3 x > _work/grip/y2.txt 2>&1 &
python _work/grip/fit3.py Swat sar21,r870 420 3 x > _work/grip/y3.txt 2>&1 &
python _work/grip/fit3.py Swat p90,ak47.mag,awm.mag 420 3 x > _work/grip/y4.txt 2>&1 &
python _work/grip/fit3.py Remy ak47.mag,sar21.rack,awm.mag 420 2 x > _work/grip/y5.txt 2>&1 &
wait; echo done > _work/grip/done5
