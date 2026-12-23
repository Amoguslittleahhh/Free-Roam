import sys,json,struct
for p in sys.argv[1:]:
    with open(p,'rb') as f:
        magic,ver,ln=struct.unpack('<III',f.read(12)); cl,ct=struct.unpack('<II',f.read(8)); j=json.loads(f.read(cl))
    tris=0
    for m in j.get('meshes',[]):
        for pr in m['primitives']:
            a=j['accessors'][pr['indices']] if 'indices' in pr else j['accessors'][pr['attributes']['POSITION']]
            tris+=a['count']//3
    imgs=j.get('images',[]); ext=[i.get('uri') for i in imgs if 'uri' in i]
    print(f"{p.split('/')[-1][:45]:45s} nodes={len(j.get('nodes',[])):4d} meshes={len(j.get('meshes',[])):4d} mats={len(j.get('materials',[])):3d} imgs={len(imgs):3d} ext={len(ext)} tris={tris/1000:.0f}k ext_used={j.get('extensionsUsed',[])}")
