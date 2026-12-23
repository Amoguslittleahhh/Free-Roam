import sys,glob; from PIL import Image,ImageDraw
b=sys.argv[1]; fs=[f'_work/grip/out/{b}_{g}.png' for g in sys.argv[2].split(',')]; ims=[Image.open(f) for f in fs]; w=max(i.width for i in ims); o=Image.new('RGB',(w,sum(i.height for i in ims))); y=0
for f,i in zip(fs,ims): o.paste(i,(0,y)); ImageDraw.Draw(o).text((5,y+5),f.split('_')[-1],fill=(200,0,0)); y+=i.height
o.save('_work/grip/sheet.png')
