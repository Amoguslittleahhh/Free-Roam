source GripShots/fx.sh
# shot <name> <C# giving Vector3 pos> <C# giving Vector3 look> <fov> [w h]
shot() { ev "var c=Camera.main; Vector3 P=$2, L=$3; var op=c.transform.position; var or=c.transform.rotation; float of=c.fieldOfView, on=c.nearClipPlane; c.transform.position=P; c.transform.LookAt(L); c.fieldOfView=$4; c.nearClipPlane=0.03f; int w=${5:-1280},h=${6:-720}; var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var ot=c.targetTexture; c.targetTexture=rt; c.aspect=(float)w/h; c.Render(); c.Render(); RenderTexture.active=rt; var x=new Texture2D(w,h,TextureFormat.RGB24,false); x.ReadPixels(new Rect(0,0,w,h),0,0); x.Apply(); System.IO.File.WriteAllBytes(\"_work/shots/s/$1.png\", x.EncodeToPNG()); RenderTexture.active=null; c.targetTexture=ot; c.ResetAspect(); c.transform.position=op; c.transform.rotation=or; c.fieldOfView=of; c.nearClipPlane=on; UnityEngine.Object.Destroy(x); rt.Release(); UnityEngine.Object.Destroy(rt); return \"$1\";"; }
grid() { python - "$@" <<'P'
import sys; from PIL import Image
o=sys.argv[1]; n=int(sys.argv[2]); I=[Image.open(f'_work/shots/s/{x}.png') for x in sys.argv[3:]]; w,h=I[0].size; s=min(1.0,1900/(n*w)); w,h=int(w*s),int(h*s); r=-(-len(I)//n); O=Image.new('RGB',(w*n,h*r))
for i,m in enumerate(I): O.paste(m.resize((w,h)),((i%n)*w,(i//n)*h))
O.save(f'_work/shots/{o}.jpg',quality=88)
P
}
