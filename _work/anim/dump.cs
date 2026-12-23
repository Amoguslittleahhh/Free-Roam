var pf=Resources.Load<GameObject>("People/Lewis"); var go=UnityEngine.Object.Instantiate(pf, new Vector3(0,-500,0), Quaternion.identity);
var an=go.GetComponent<Animator>(); an.enabled=false; var ctrl=Resources.Load<RuntimeAnimatorController>("People/People");
HumanBodyBones[] bb={HumanBodyBones.Hips,HumanBodyBones.Spine,HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head,HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,HumanBodyBones.RightToes,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand};
var sb=new System.Text.StringBuilder("{"); int ci=0;
foreach(var clip in ctrl.animationClips){ sb.Append("\""+(ci++)+"\":{\"len\":"+clip.length+",\"f\":[");
 for(int i=0;i<24;i++){ clip.SampleAnimation(go, clip.length*i/24f); sb.Append("["); foreach(var b in bb){ var t=an.GetBoneTransform(b); var p=t?go.transform.InverseTransformPoint(t.position):Vector3.zero; sb.Append("["+p.x.ToString("F3")+","+p.y.ToString("F3")+","+p.z.ToString("F3")+"],"); } sb.Length--; sb.Append("],"); }
 sb.Length--; sb.Append("]},"); }
sb.Length--; sb.Append("}"); System.IO.File.WriteAllText("_work/anim/bones.json", sb.ToString()); UnityEngine.Object.Destroy(go); return "ok";
