var pf=Resources.Load<GameObject>("People/Lewis"); var go=UnityEngine.Object.Instantiate(pf, new Vector3(0,-500,0), Quaternion.identity);
foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()){ r.updateWhenOffscreen=true; r.forceMeshLod=0; }
var an=go.GetComponent<Animator>(); an.enabled=false; var ctrl=Resources.Load<RuntimeAnimatorController>("People/People");
var cg=new GameObject("animcam"); var cam=cg.AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.gray; cam.fieldOfView=25f; cam.nearClipPlane=0.1f; cam.farClipPlane=20f;
int W=160,Hh=240; string[] names={"Idle","Walk","Jog","Sprint"}; var clips=new System.Collections.Generic.List<AnimationClip>(ctrl.animationClips); var rt=new RenderTexture(W,Hh,24); cam.aspect=(float)W/Hh; var lg=new GameObject("pl").AddComponent<Light>(); lg.type=LightType.Directional; lg.transform.rotation=Quaternion.Euler(40,-30,0); cam.targetTexture=rt;
for(int c=0;c<4;c++){ var clip=clips[c]; var sheet=new Texture2D(W*8,Hh*2);
 for(int view=0;view<2;view++) for(int i=0;i<8;i++){ clip.SampleAnimation(go, clip.length*i/8f); Vector3 tgt=new Vector3(0,-500+0.95f,0); cam.transform.position= view==0? tgt+Vector3.right*5.5f: tgt+Vector3.forward*5.5f; cam.transform.LookAt(tgt); cam.Render(); RenderTexture.active=rt; sheet.ReadPixels(new Rect(0,0,W,Hh), i*W, (1-view)*Hh); }
 sheet.Apply(); System.IO.File.WriteAllBytes("_work/anim/"+names[c]+".png", sheet.EncodeToPNG()); }
RenderTexture.active=null; UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(cg); UnityEngine.Object.Destroy(lg.gameObject); return "ok";
