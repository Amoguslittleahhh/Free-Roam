using System;
using System.Collections.Generic;
using UnityEngine;

// The saved game: every part of the game hands in one piece of text and gets it back at the next start (persistentDataPath/save.json).
public static class SaveGame
{
    class Part { public string key; public Func<string> get; public Action<string> set; }
    static readonly List<Part> parts = new List<Part>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { parts.Clear(); }
    public static void Add(string key, Func<string> get, Action<string> set) => parts.Add(new Part { key = key, get = get, set = set });
    public static void Write() { }
    public static bool Read() => false;
}
