var ci=System.Globalization.CultureInfo.InvariantCulture; System.IO.Directory.CreateDirectory("_work/grip/d"); var log="";
foreach(var n in new[]{"Remy","Swat","Lewis","Jody"}){ var pf=Resources.Load<GameObject>("People/"+n); var g=(GameObject)UnityEngine.Object.Instantiate(pf); g.hideFlags=HideFlags.HideAndDontSave; var a=g.GetComponent<Animator>();
 foreach(bool left in new[]{false,true}){ var hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand); var fore=a.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
  var sb=new System.Text.StringBuilder(); var bones=new System.Collections.Generic.List<Transform>(hand.GetComponentsInChildren<Transform>()); bones.Insert(0,fore);
  float head=a.GetBoneTransform(HumanBodyBones.Head).position.y-g.transform.position.y; sb.AppendLine("H "+(head/0.87f).ToString("R",ci));
  var hb=new System.Collections.Generic.Dictionary<Transform,string>(); int b0=(int)(left?HumanBodyBones.LeftThumbProximal:HumanBodyBones.RightThumbProximal); for(int i=0;i<15;i++){var t=a.GetBoneTransform((HumanBodyBones)(b0+i)); if(t)hb[t]=i.ToString();}
  System.Func<Matrix4x4,string> M=m=>{var s="";for(int r=0;r<3;r++)for(int c=0;c<4;c++)s+=" "+m[r,c].ToString("R",ci);return s;};
  foreach(var t in bones) sb.AppendLine("B "+t.name.Replace(" ","_")+" "+(t==fore||!bones.Contains(t.parent)?-1:bones.IndexOf(t.parent))+" "+(hb.ContainsKey(t)?hb[t]:"-1")+M(t.localToWorldMatrix)+M(Matrix4x4.TRS(t.localPosition,t.localRotation,t.localScale)));
  foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()){ var me=r.sharedMesh; var map=new int[r.bones.Length]; bool any=false; for(int i=0;i<map.Length;i++){map[i]=bones.IndexOf(r.bones[i]); any|=map[i]>=0;} if(!any)continue;
   var bw=me.boneWeights; if(bw==null||bw.Length==0){log+=n+" "+r.name+" no weights;";continue;}
   var bp=me.bindposes; using(var da=UnityEditor.MeshUtility.AcquireReadOnlyMeshData(me)){ var d=da[0]; var vs=new Unity.Collections.NativeArray<Vector3>(d.vertexCount,Unity.Collections.Allocator.Temp); d.GetVertices(vs); var id=new int[d.vertexCount]; int k=0;
    sb.AppendLine("M "+r.name.Replace(" ","_"));
    for(int i=0;i<map.Length;i++) if(map[i]>=0) sb.AppendLine("P "+map[i]+M(bp[i]));
    for(int i=0;i<vs.Length;i++){ var w=bw[i]; int[] ix={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3}; float[] ww={w.weight0,w.weight1,w.weight2,w.weight3}; float tot=0; string s=""; for(int q=0;q<4;q++) if(ww[q]>0.001f&&map[ix[q]]>=0){tot+=ww[q]; s+=" "+map[ix[q]]+" "+ww[q].ToString("R",ci);} if(tot<0.95f){id[i]=-1;continue;} id[i]=k++; sb.AppendLine("V "+vs[i].x.ToString("R",ci)+" "+vs[i].y.ToString("R",ci)+" "+vs[i].z.ToString("R",ci)+s); }
    for(int sm=0;sm<d.subMeshCount;sm++){ var de=d.GetSubMesh(sm); int cnt=de.indexCount,st=de.indexStart; if(me.lodCount>1){var L=me.GetLod(sm,0); st=(int)L.indexStart; cnt=(int)L.indexCount;} 
     System.Func<int,int> I; if(d.indexFormat==UnityEngine.Rendering.IndexFormat.UInt16){var ia=d.GetIndexData<ushort>(); I=q=>ia[q];} else {var ia=d.GetIndexData<uint>(); I=q=>(int)ia[q];}
     for(int q=0;q+2<cnt;q+=3){int x=id[I(st+q)],y=id[I(st+q+1)],z=id[I(st+q+2)]; if(x>=0&&y>=0&&z>=0) sb.AppendLine("F "+x+" "+y+" "+z);} }
    vs.Dispose(); log+=n+(left?"L ":"R ")+r.name+" "+k+"; "; } }
  System.IO.File.WriteAllText("_work/grip/d/"+n+(left?"_L":"_R")+".txt",sb.ToString()); }
 UnityEngine.Object.DestroyImmediate(g);}
return log;
