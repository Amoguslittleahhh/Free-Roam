import sys,json,urllib.request,urllib.parse
q=dict(a.split('=',1) for a in sys.argv[1:])
q.setdefault('type','models'); q.setdefault('downloadable','true'); q.setdefault('count','24')
url='https://api.sketchfab.com/v3/search?'+urllib.parse.urlencode(q)
out=[]
for page in range(int(q.pop('pages','1')) if False else 1):
    pass
n=int(sys.argv[0] and 0)
d=json.load(urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'model-browser'})))
for r in d['results']:
    g=(r.get('archives') or {}).get('glb') or {}
    print(f"{r['likeCount']:6d} {r['license']['label'][:28]:28s} {r['faceCount']//1000:5d}kf glb={g.get('size',0)/1e6:5.0f}MB tex={g.get('textureMaxResolution')} {r['uid']} {r['name'][:60]} | {r['user']['username']}")
