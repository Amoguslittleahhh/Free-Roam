#!/bin/bash
# close.sh <out.png> <hand 0 right|1 left> <dir L|R|U|D|F|B> [dist m]: close-up of one hand in the running game from the left/right/above/below/front/behind (player's axes), with the scene lit flat so the dark gloves read
source GripShots/fx.sh >/dev/null 2>&1
P="$(pwd -W 2>/dev/null || pwd)/$1"
ev "var m=Camera.main; var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); Vector3 t=o.HandPos($2); string d=\"$3\"; float r=${4:-0.30}f; var tr=m.transform;
Vector3 off= d==\"L\"? -tr.right : d==\"R\"? tr.right : d==\"U\"? tr.up*0.95f-tr.forward*0.3f : d==\"D\"? -tr.up*0.95f-tr.forward*0.3f : d==\"F\"? tr.forward+tr.up*0.25f : -tr.forward+tr.up*0.35f;
var g=new GameObject(\"shotcam\"); var c=g.AddComponent<Camera>(); c.CopyFrom(m); c.fieldOfView=38f; c.nearClipPlane=0.02f; g.transform.position=t+off.normalized*r; g.transform.LookAt(t, (d==\"U\"||d==\"D\")? tr.forward : tr.up);
var lg=new GameObject(\"shotlight\"); var li=lg.AddComponent<Light>(); li.type=LightType.Directional; li.intensity=2.5f; lg.transform.rotation=g.transform.rotation*Quaternion.Euler(20f,25f,0f);
var rt=new RenderTexture(720,540,24); c.targetTexture=rt; c.Render(); RenderTexture.active=rt; var x=new Texture2D(720,540,TextureFormat.RGB24,false); x.ReadPixels(new Rect(0,0,720,540),0,0); x.Apply(); RenderTexture.active=null; c.targetTexture=null; System.IO.File.WriteAllBytes(@\"$P\", x.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(x); rt.Release(); UnityEngine.Object.DestroyImmediate(g); UnityEngine.Object.DestroyImmediate(lg); return \"ok\";"
