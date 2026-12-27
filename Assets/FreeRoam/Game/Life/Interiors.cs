using UnityEngine;

// The insides of buildings. A building's rooms are built in their real place when the player comes to the door, and taken away when he has gone.
public static class Interiors
{
    public static Place Inside { get; private set; }   // the building the player is in; null = outdoors
    public static int Floor { get; private set; }      // storey, 0 = ground, below zero = basement
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Inside = null; Floor = 0; }
    public static bool CanEnter(Place p) => false;
    public static void Enter(Place p, int floor = 0) { }
    public static void Leave() { }
    public static void Tick(Player p) { }
}
