cd "/c/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"; source GripShots/fx.sh
place() { ev 'Human best=null; foreach(var h in UnityEngine.Object.FindObjectsByType<Human>()){ if(h.IsPlayer||h.Seated||h.Dead) continue; if(h.Velocity.magnitude>1f){best=h;break;} } var p=Player.I; var cc=p.GetComponent<CharacterController>(); cc.enabled=false; p.transform.position=best.transform.position+Vector3.up*0.1f; cc.enabled=true; var f=typeof(Player).GetField("yaw",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance); float y=Mathf.Atan2(best.Velocity.x,best.Velocity.z)*Mathf.Rad2Deg; f.SetValue(p,y); p.transform.rotation=Quaternion.Euler(0,y,0); return "placed";' >/dev/null; }
run() { place; ev "Player.DbgMove = new Vector3($1); return \"m\";" >/dev/null; python -c "import time;time.sleep(1.8)"; ev 'FootSlipProbe.Trace(Player.I.body); return "t";' >/dev/null; python -c "import time;time.sleep(2.5)"; ev 'System.IO.File.WriteAllText("_work/anim/trace.txt", FootSlipProbe.trace.ToString()); FootSlipProbe.traceH=null; Player.DbgMove=new Vector3(0,0,0); return "s";' >/dev/null; python -I _work/anim/an.py "$2"; python -c "import time;time.sleep(1)"; }
#
#
#
run "1,0,3" AIM_STRAFE_R
run "-1,0,3" AIM_STRAFE_L
run "1,0,3" AIM_STRAFE_R2
run "-1,0,3" AIM_STRAFE_L2
#
#
#
#
ev 'Player.DbgMove=null; return "done";'
