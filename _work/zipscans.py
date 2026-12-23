import os,zipfile,ctypes,collections,sys
from concurrent.futures import ProcessPoolExecutor
def job(a):
    try: ctypes.windll.kernel32.SetPriorityClass(ctypes.windll.kernel32.GetCurrentProcess(),0x40)
    except Exception: pass
    name,files=a; tmp=name+'.tmp'
    with zipfile.ZipFile(tmp,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
        for f in files: z.write(f)
    with zipfile.ZipFile(tmp) as z:
        ok=sum(i.file_size for i in z.infolist())==sum(os.path.getsize(f) for f in files) and len(z.infolist())==len(files)
    os.replace(tmp,name); return name,len(files),os.path.getsize(name),ok
if __name__=='__main__':
    os.makedirs('Archive',exist_ok=True); g=collections.defaultdict(list)
    for r,_,fs in os.walk('HoldScans'):
        for f in fs:
            p=os.path.join(r,f).replace('\\','/'); d=p.split('/')[1][:8]; g[d if d.isdigit() else 'other'].append(p)
    jobs=sorted(((f'Archive/HoldScans_{k}.zip',v) for k,v in g.items() if not os.path.exists(f'Archive/HoldScans_{k}.zip')),key=lambda j:-len(j[1])); tot=n=0
    with ProcessPoolExecutor(5) as ex:
        for nme,c,s,ok in ex.map(job,jobs): tot+=s; n+=c; print(nme,c,round(s/1e6),'MB','ok' if ok else 'BAD',flush=True)
    print('files',n,'total MB',round(tot/1e6))
