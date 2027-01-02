# Pictures of the interface without a window (Unity in batch mode, Play running). source this, then:  uion; uishot <name> ['<C# run first>'] [seconds to wait]
# The panel draws into a texture; the picture is the game's camera with the panel laid over it -> _work/shots/ui/<name>.jpg
source GripShots/fx.sh; mkdir -p _work/shots/ui
uion() { ev 'var t=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32){name="ui shot"}; t.Create(); Ui.Panel.clearColor=true; Ui.Panel.colorClearValue=Color.clear; Ui.Panel.targetTexture=t; return "ui -> texture, font "+Ui.FontName;'; }
uishot() {
  [ -n "$2" ] && ev "$2 return \"\";" ; sleep ${3:-1.2}
  ev "var c=Camera.main; var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var ot=c.targetTexture; c.targetTexture=rt; c.aspect=16f/9f; c.Render(); c.targetTexture=ot; c.ResetAspect(); foreach (var kv in new[]{(rt,\"cam\"),(Ui.Panel.targetTexture,\"ui\")}) { RenderTexture.active=kv.Item1; var x=new Texture2D(1920,1080,TextureFormat.RGBA32,false); x.ReadPixels(new Rect(0,0,1920,1080),0,0); x.Apply(); System.IO.File.WriteAllBytes(\"_work/shots/ui/_\"+kv.Item2+\".png\", x.EncodeToPNG()); UnityEngine.Object.Destroy(x); } RenderTexture.active=null; rt.Release(); return \"$1\";"
  python - "$1" <<'P'
import sys, numpy as np; from PIL import Image
D='_work/shots/ui/'; c=np.asarray(Image.open(D+'_cam.png').convert('RGB')).astype(float)/255; u=np.asarray(Image.open(D+'_ui.png').convert('RGBA')).astype(float)/255
lin=lambda v:v**2.2; o=(lin(u[...,:3])+lin(c)*(1-u[...,3:]))**(1/2.2); Image.fromarray((np.clip(o,0,1)*255).astype('uint8')).save(D+sys.argv[1]+'.jpg',quality=90)
P
}
# several pictures on one sheet:  uisheet <out> <columns> <name>...
uisheet() { python - "$@" <<'P'
import sys; from PIL import Image
o,n=sys.argv[1],int(sys.argv[2]); I=[Image.open(f'_work/shots/ui/{x}.jpg') for x in sys.argv[3:]]; w=1920//n; h=w*9//16; O=Image.new('RGB',(1920,h*-(-len(I)//n)))
for i,m in enumerate(I): O.paste(m.resize((w,h),Image.LANCZOS),((i%n)*w,(i//n)*h))
O.save(f'_work/shots/ui/{o}.jpg',quality=90)
P
}
uitab() { ev "typeof(Hud).GetMethod(\"SetTab\",(System.Reflection.BindingFlags)36).Invoke(Hud.I,new object[]{$1}); return 1;" >/dev/null; }
