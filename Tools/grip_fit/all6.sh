rm -f _work/grip/z*.txt _work/grip/done6
python _work/grip/fit3.py Remy p90 460 3 x > _work/grip/z1.txt 2>&1 &
python _work/grip/fit3.py Remy r870,m16a4.catch 460 3 x > _work/grip/z2.txt 2>&1 &
python _work/grip/fit3.py Swat r870 460 3 x > _work/grip/z3.txt 2>&1 &
python _work/grip/fit3.py Swat sar21 460 3 x > _work/grip/z4.txt 2>&1 &
python _work/grip/fit3.py Swat mp5 460 3 x > _work/grip/z5.txt 2>&1 &
wait; echo done > _work/grip/done6
