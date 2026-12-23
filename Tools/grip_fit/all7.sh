rm -f _work/grip/v*.txt _work/grip/done7
python _work/grip/fit3.py Remy p90 460 3 x > _work/grip/v1.txt 2>&1 &
python _work/grip/fit3.py Remy r870 460 3 x > _work/grip/v2.txt 2>&1 &
python _work/grip/fit3.py Remy ak47 460 3 x > _work/grip/v3.txt 2>&1 &
python _work/grip/fit3.py Swat sar21 460 3 x > _work/grip/v4.txt 2>&1 &
python _work/grip/fit3.py Swat p90 460 3 x > _work/grip/v5.txt 2>&1 &
wait; echo done > _work/grip/done7
