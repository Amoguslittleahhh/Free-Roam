#!/bin/bash
# shared helpers for the grip-fix work (source this)
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
ev() { unity --json command eval --timeout ${T:-120} "$1" 2>&1 | python -c "
import sys,json
t=sys.stdin.read()
try:
    d=json.loads(t); r=d['data']['result']; print(r.get('result') if r.get('success') else ('ERR '+str(r.get('diagnostics'))))
except Exception as e: print('RAW',t[:500])
"; }
step() { python -c "import time;time.sleep(max(0.4,$1*0.02))"; }   # (2026-11-13) real time instead of EditorApplication.Step() loops: many Steps inside one editor tick flooded the console with "allocation older than its permitted lifetime" warnings; the game runs unpaused during tests
hideu() { :; }   # no hiding any more (2026-11-12): the user keeps the Editor on its own virtual desktop and a hidden window looks like a closed Editor. Never activate or hide the window.
startplay() {
  unity command editor.playmode stop >/dev/null 2>&1; sleep 2
  unity command eval 'if (UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity") UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity"); return 1;' >/dev/null 2>&1   # (2026-12-27) a batch-mode editor starts with an EMPTY scene: no colour grading, no first-person rig
  unity command eval 'UnityEditor.PlayModeWindow.SetPlayModeFocused(false); return 1;' >/dev/null 2>&1   # (2026-11-16) play starts without the Game view taking focus: a focused start activated the Editor and switched the user's virtual desktop to it
  unity command editor.playmode start >/dev/null 2>&1; sleep 4
  unity command eval 'UnityEditor.EditorApplication.isPaused=false; return 1;' >/dev/null 2>&1; sleep ${1:-6}
}
selsar() { ev 'var a=UnityEngine.Object.FindFirstObjectByType<WeaponAim>(); typeof(WeaponAim).GetMethod("Select",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(a,new object[]{6}); return "ok";'; }
recomp() { unity recompile --json 2>&1 | python -c "
import sys,json
d=json.loads(sys.stdin.read()); e=(d.get('data') or {}).get('errors',[]); print('COMPILE', 'FAILED' if e or (d.get('data') or {}).get('failed') or not d.get('success') else 'ok', '' if d.get('success') else str(d.get('errors'))[:200]); [print(x.get('raw')) for x in e]"; }   # prints every compile error (a plain grep for the error count missed one on 2026-11-12)
