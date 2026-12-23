import sys; from PIL import Image
n=sys.argv[2:]; O=Image.new('RGB',(1800,300*len(n)),'white')
for i,g in enumerate(n):
    try: O.paste(Image.open(f'_work/grip/out6/{g}.png').crop((0,0,1800,300)),(0,300*i))
    except Exception as e: print(e)
O.save(f'_work/grip/{sys.argv[1]}.png')
