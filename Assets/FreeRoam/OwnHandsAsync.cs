using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Time-sliced driver for the hold solver. The solver (RefineHold, SeedHold, FinishFingers, SolveSupport, RefineRightCached) is written as iterators that call Over() inside their loops and
// "yield return null" when the frame's budget is spent; nested iterators are yielded as sub-routines (yield return Sub()). SolveSlice() steps the root once per LateUpdate for at most
// SliceBudgetMs, so the Editor main thread keeps pumping messages (Responding stays true) and the game keeps its frame rate. The maths is untouched: the same code runs in the same order,
// so the result equals the old synchronous solve (RunSync runs the very same iterators to the end for tests).
// While a slice is not running the visible hands are posed by LateUpdate from the fallback holds (SarHold seeds or the last cached solve); the solver works on temporary hold copies and only
// commits them when the whole solve is done.
// Between slices the visible pass overwrites the two hands, so each slice starts by restoring the solver's own hand state (finger angles and palm/arm placement, snapshotted at the end of
// the last slice) and by re-caching the gun surfaces' matrices. The gun may move relative to the world between slices (sway, walking): world-space values that an iterator keeps across a
// yield are rebased with the rigid motion of the gun since they were computed (gunCum), the gun-space surfaces are unaffected. The solver only advances while the rifle is at rest.
public partial class OwnHands
{
    public static bool AsyncSolve = true;           // false: the old behaviour, the whole solve inside one LateUpdate (test / batch use)
    public static double SliceBudgetMs = 6.0;       // per frame; the largest single step of the solver is a few ms more
    public static double MaxSliceMs, SolveCpuMs; public static int SolveSlices;   // diagnostics of the last solve
    public static string SolveStage = "", MaxSliceStage = "";
    public static bool TestNoCache; public static string TestTag = "test";   // tests: ignore the cached holds and write the result to GripShots/fix/<tag>_*.json instead of Assets/Resources (the shared cache stays untouched)
    public static double PausedBudgetMs = 100.0;   // while the Editor is paused (scripted Step() loops) there is no user to keep responsive, so a bigger share is used
    public bool Solving { get { return solveStack != null; } }

    Stack<IEnumerator> solveStack;
    readonly System.Diagnostics.Stopwatch sliceSw = new System.Diagnostics.Stopwatch();
    bool inSlice, gunStartValid; Matrix4x4 gunStart; Quaternion gunStartQ;
    Matrix4x4 gunCum = Matrix4x4.identity; Quaternion gunCumQ = Quaternion.identity;   // motion of the gun (world) since the solve began
    HandSnap snapR, snapL; double lastBeat;

    class HandSnap { public float[] mcp, pip, dip, fy; public float t0, t1, t2, t3; public Vector3[] p = new Vector3[3]; public Quaternion[] q = new Quaternion[3]; public Matrix4x4 cum; public Quaternion cumQ; }

    // true once the frame's budget is spent (never in a synchronous run)
    bool Over() { return inSlice && sliceSw.Elapsed.TotalMilliseconds > curBudget; }
    double curBudget = 6.0;

    // --- world values kept across a yield -------------------------------------------------------------------------------------------------------------------------------------
    bool CumSame(Matrix4x4 at, Quaternion atQ) { return at == gunCum && atQ == gunCumQ; }
    Vector3 ToNow(Vector3 p, Matrix4x4 at, Quaternion atQ) { return CumSame(at, atQ) ? p : (gunCum * at.inverse).MultiplyPoint3x4(p); }
    Vector3 ToNowDir(Vector3 d, Matrix4x4 at, Quaternion atQ) { return CumSame(at, atQ) ? d : (gunCumQ * Quaternion.Inverse(atQ)) * d; }
    Quaternion ToNowQ(Quaternion q, Matrix4x4 at, Quaternion atQ) { return CumSame(at, atQ) ? q : (gunCumQ * Quaternion.Inverse(atQ)) * q; }

    // --- driver -------------------------------------------------------------------------------------------------------------------------------------------------------------------
    void StartSolve(IEnumerator root, string label)
    {
        AbortSolve(false);
        solveStack = new Stack<IEnumerator>(); solveStack.Push(root); SolveStage = label; gunStartValid = false; gunCum = Matrix4x4.identity; gunCumQ = Quaternion.identity; snapR = snapL = null;
        MaxSliceMs = 0; SolveCpuMs = 0; SolveSlices = 0; lastBeat = Time.realtimeSinceStartupAsDouble;
        Debug.Log("OwnHands: hold solve started (time-sliced, " + SliceBudgetMs.ToString("F0") + " ms per frame)");
    }

    // Stops a running solve (play mode exit, re-init, error): the iterators are disposed (their finally blocks restore the solver flags) and the visible holds stay as they were.
    void AbortSolve(bool log = true)
    {
        if (solveStack == null) return;
        while (solveStack.Count > 0) { try { (solveStack.Pop() as IDisposable)?.Dispose(); } catch (Exception) { } }
        solveStack = null; inSlice = false; TestNoCache = false; SearchGuide = false; obsOn = false; contactSurfs = null; curlM = curlP = curlD = null;
        if (log) Debug.Log("OwnHands: hold solve cancelled after " + SolveSlices + " slices (" + (SolveCpuMs / 1000.0).ToString("F1") + " s of work)");
    }
    void OnDestroy() { AbortSolve(); }

    void SolveSlice()
    {
        if (solveStack == null) return;
        if (av == null || !av.SarAtRest || (handling != null && handling())) return;   // the rifle is being drawn, fired out of rest or reloaded: its parts are not where the solve measured them
        if (!basePiv.gameObject.activeInHierarchy) return;
        Matrix4x4 cur = basePiv.localToWorldMatrix; Quaternion curQ = basePiv.rotation;
        if (!gunStartValid) { gunStart = cur; gunStartQ = curQ; gunStartValid = true; gunCum = Matrix4x4.identity; gunCumQ = Quaternion.identity; }
        else if (cur == gunStart && curQ == gunStartQ) { gunCum = Matrix4x4.identity; gunCumQ = Quaternion.identity; }
        else { gunCum = cur * gunStart.inverse; gunCumQ = curQ * Quaternion.Inverse(gunStartQ); }
        RestoreHand(hR, snapR); RestoreHand(hL, snapL);
        for (int i = 0; i < testSurfs.Count; i++) testSurfs[i].CacheMatrix(); if (handObs != null) handObs.CacheMatrix();
        curBudget = SliceBudgetMs;
#if UNITY_EDITOR
        if (UnityEditor.EditorApplication.isPaused) curBudget = Math.Max(curBudget, PausedBudgetMs);
#endif
        inSlice = true; sliceSw.Restart(); bool done = false; int turns = 0;
        try
        {
            do
            {
                if (++turns > 20000) break;   // hang guard: this many iterator steps without a budget stop means a loop is not calling Over(); hand the frame back
                var top = solveStack.Peek();
                if (!top.MoveNext()) { solveStack.Pop(); if (solveStack.Count == 0) { done = true; break; } continue; }
                var sub = top.Current as IEnumerator;
                if (sub != null) { solveStack.Push(sub); continue; }
                break;   // yield return null: this frame's share is spent
            } while (!Over());
        }
        catch (Exception e) { Debug.LogException(e); inSlice = false; AbortSolve(); return; }
        inSlice = false;
        double ms = sliceSw.Elapsed.TotalMilliseconds; SolveCpuMs += ms; SolveSlices++; if (ms > MaxSliceMs) { MaxSliceMs = ms; MaxSliceStage = SolveStage; }
        if (ms > curBudget + 12.0) Debug.Log("OwnHands: slice of " + ms.ToString("F1") + " ms in " + SolveStage + " (budget " + curBudget.ToString("F0") + ")");
        if (done) { solveStack = null; Debug.Log("OwnHands: hold solve finished: " + SolveSlices + " slices, " + (SolveCpuMs / 1000.0).ToString("F1") + " s of work, longest slice " + MaxSliceMs.ToString("F1") + " ms"); return; }
        snapR = CaptureHand(hR); snapL = CaptureHand(hL);
        double now = Time.realtimeSinceStartupAsDouble;
        if (now - lastBeat > 10.0) { Debug.Log("OwnHands: solving '" + SolveStage + "' - " + SolveSlices + " slices, " + (SolveCpuMs / 1000.0).ToString("F1") + " s of work so far, longest slice " + MaxSliceMs.ToString("F1") + " ms"); lastBeat = now; }
    }

    // the same iterators run to the end in one go (no budget): for tests and for AsyncSolve = false
    void RunSync(IEnumerator root)
    {
        var st = new Stack<IEnumerator>(); st.Push(root); bool was = inSlice; inSlice = false;
        while (st.Count > 0)
        {
            var top = st.Peek(); if (!top.MoveNext()) { st.Pop(); continue; }
            var sub = top.Current as IEnumerator; if (sub != null) st.Push(sub);
        }
        inSlice = was;
    }

    HandSnap CaptureHand(Hand h)
    {
        var s = new HandSnap { mcp = (float[])h.mcp.Clone(), pip = (float[])h.pip.Clone(), dip = (float[])h.dip.Clone(), fy = (float[])h.fy.Clone(), t0 = h.t0, t1 = h.t1, t2 = h.t2, t3 = h.t3, cum = gunCum, cumQ = gunCumQ };
        var tr = new[] { h.palm, h.uA, h.fA }; for (int i = 0; i < 3; i++) { s.p[i] = tr[i].position; s.q[i] = tr[i].rotation; }
        return s;
    }
    void RestoreHand(Hand h, HandSnap s)
    {
        if (s == null) return;
        var tr = new[] { h.palm, h.uA, h.fA }; for (int i = 0; i < 3; i++) tr[i].SetPositionAndRotation(ToNow(s.p[i], s.cum, s.cumQ), ToNowQ(s.q[i], s.cum, s.cumQ));
        Array.Copy(s.mcp, h.mcp, 4); Array.Copy(s.pip, h.pip, 4); Array.Copy(s.dip, h.dip, 4); Array.Copy(s.fy, h.fy, 4); h.t0 = s.t0; h.t1 = s.t1; h.t2 = s.t2; h.t3 = s.t3; h.Apply();
    }
}
