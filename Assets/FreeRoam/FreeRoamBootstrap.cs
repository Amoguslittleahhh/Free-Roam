using UnityEngine;

// Builds the whole game when Play starts, so the scene needs no hand editing (see Game/Game.cs).
public static class FreeRoamBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Game.Boot();
}
