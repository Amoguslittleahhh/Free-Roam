import sys,json,urllib.request,io
from PIL import Image,ImageDraw
ids=sys.argv[2:]; out=sys.argv[1]
W=300; cols=6; rows=(len(ids)+cols-1)//cols
s=Image.new('RGB',(W*cols,(W+16)*rows),'white'); d=ImageDraw.Draw(s)
for i,a in enumerate(ids):
    j=json.load(urllib.request.urlopen(urllib.request.Request(f'https://ambientcg.com/api/v2/full_json?id={a}&include=imageData',headers={'User-Agent':'texture-browser'})))
    im=j['foundAssets'][0]['previewImage']; url=im.get('512-PNG') or im.get('256-PNG') or list(im.values())[0]
    img=Image.open(io.BytesIO(urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'texture-browser'})).read())).convert('RGB').resize((W,W))
    x,y=(i%cols)*W,(i//cols)*(W+16); s.paste(img,(x,y)); d.text((x+4,y+W+2),a,fill='black')
s.save(out)
