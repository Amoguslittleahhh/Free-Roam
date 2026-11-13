#!/bin/bash
# sheet.sh <scan> <outdir> <focus rh|lh> [layers]  -> 4-view sheet.png
S=$1; O=$2; F=$3; L=${4:-gun,rh}; mkdir -p $O
for v in left right below front; do python -I Tools/grip_inspector/inspect.py $S --view $v --focus $F --half 0.10 --layers $L --out $O/a >/dev/null 2>&1; done
python -I -c "
from PIL import Image
import glob,sys
fs=sorted(glob.glob('$O/a_*.png')); ims=[Image.open(f).resize((600,600)) for f in fs]
o=Image.new('RGB',(1200,1200),'white')
for k,i in enumerate(ims[:4]): o.paste(i,((k%2)*600,(k//2)*600))
o.save('$O/sheet.png')"
