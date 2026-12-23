A="ak47.mag,m16a4.mag,mp5.mag,sar21.mag,glock17.mag"; B="awm.mag,p90.mag,r870.shell,glock17.rack,sar21.rack"; C="p90.rack,m16a4.catch,mp5.catch,ak47.rack,awm.bolt"
rm -f _work/grip/w*.txt _work/grip/done3
python _work/grip/fit2.py Remy glock17,sar21,m16a4,ak47 380 2 > _work/grip/w1.txt 2>&1 &
python _work/grip/fit2.py Remy mp5,p90,r870,awm 380 2 > _work/grip/w2.txt 2>&1 &
python _work/grip/fit2.py Remy $A,$B,$C 340 2 > _work/grip/w3.txt 2>&1 &
python _work/grip/fit2.py Swat glock17,sar21,m16a4,ak47 380 2 > _work/grip/w4.txt 2>&1 &
python _work/grip/fit2.py Swat mp5,p90,r870,awm 380 2 > _work/grip/w5.txt 2>&1 &
python _work/grip/fit2.py Swat $A,$B 340 2 > _work/grip/w6.txt 2>&1 &
python _work/grip/fit2.py Swat $C 340 2 > _work/grip/w7.txt 2>&1 &
wait; echo done > _work/grip/done3
