import sys,json,urllib.request,io
from PIL import Image,ImageDraw
uids=sys.argv[2:]; out=sys.argv[1]
W,H=512,288; cols=4; rows=(len(uids)+cols-1)//cols
sheet=Image.new('RGB',(W*cols,(H+20)*rows),'white'); d=ImageDraw.Draw(sheet)
for i,u in enumerate(uids):
    m=json.load(urllib.request.urlopen(urllib.request.Request('https://api.sketchfab.com/v3/models/'+u,headers={'User-Agent':'model-browser'})))
    im=sorted(m['thumbnails']['images'],key=lambda x:abs(x['width']-1024))[0]
    img=Image.open(io.BytesIO(urllib.request.urlopen(im['url']).read())).convert('RGB').resize((W,H))
    x,y=(i%cols)*W,(i//cols)*(H+20); sheet.paste(img,(x,y)); d.text((x+4,y+H+4),f"{i} {m['name'][:50]} {m['faceCount']//1000}k",fill='black')
sheet.save(out)
