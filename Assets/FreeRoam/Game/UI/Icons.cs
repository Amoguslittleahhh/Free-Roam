using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

// All icons, drawn on one grid of 24 x 24 with one line of 2, round ends and round corners; solid only where the thing itself is a sign (heart, star, cross, bolt, arrow).
// Each one is a short text: M x y (start), L x y .. (lines), C x1 y1 x2 y2 x y (curve), Z (close), O x y r (circle), R x y w h r (rounded box); s draws the line, f fills what came before it.
// (New ones are added at the end: other files store nothing but the names.)
public enum Ico { None, Heart, Shield, Run, Star, StarEmpty, Hospital, Police, Gun, Pin, Car, Cash, Info, Sun, Moon, Rain, Cloud, Wrench, Arrow, Siren, Check, Food, Cup, Shirt, Shoe, Bag, Pill, Ammo, Helmet, Vest, Legs, Paper, Bed, Eye, EyeOff, Phone, Home, Work, Fuel, Bus, Train, Key, Book, School, Flame, Tree, Fish, Camera, Box, Mail,
    Bolt, Bike, Search, Sliders, Clock, Play, Plus, Exit, Walk, Wind, Storm, Chat, Map, Person, Lock, Ticket, Spark, Filter, Left, Right, Up, Down, Close, TurnLeft, TurnRight, Straight, Around, Battery, Flag, Sound, Screen, Mouse, Target, Can, Trophy, Hand, Photo, Skull, Minus, Tools, Single, Burst, Auto, Lift, Scooter, Drop, Palette }

public static class Icons
{
    const string CLOUD = "M7 14.8 C4.6 14.8 2.8 13.1 2.8 10.9 C2.8 8.8 4.4 7.2 6.5 7 C7 4.3 9.3 2.5 12 2.5 C14.9 2.5 17.2 4.4 17.7 7.2 C19.7 7.4 21.2 9 21.2 11 C21.2 13.2 19.5 14.8 17.2 14.8 Z s";
    const string EYE = "M2 12 C5 7.2 8.4 5.2 12 5.2 C15.6 5.2 19 7.2 22 12 C19 16.8 15.6 18.8 12 18.8 C8.4 18.8 5 16.8 2 12 Z s O 12 12 3 s", CASE = "M8.4 7 L8.4 4.6 C8.4 4 8.8 3.6 9.4 3.6 L14.6 3.6 C15.2 3.6 15.6 4 15.6 4.6 L15.6 7 s";
    const string SHIELD = "M12 2.6 L20 5.5 L20 11.6 C20 16.4 16.5 19.7 12 21.5 C7.5 19.7 4 16.4 4 11.6 L4 5.5 Z", BULLET1 = "M9.2 20.4 L9.2 9.4 C9.2 6.8 10.4 4.8 12 3.2 C13.6 4.8 14.8 6.8 14.8 9.4 L14.8 20.4 Z";
    static string Src(Ico k) => k switch
    {
        Ico.Heart => "M12 20.6 C4.4 15.2 2.2 11.8 2.2 8.5 C2.2 5.4 4.6 3.2 7.4 3.2 C9.4 3.2 11.1 4.3 12 6.1 C12.9 4.3 14.6 3.2 16.6 3.2 C19.4 3.2 21.8 5.4 21.8 8.5 C21.8 11.8 19.6 15.2 12 20.6 Z f",
        Ico.Shield => SHIELD + " f", Ico.Police => SHIELD + " s M12 7.4 L13.3 10.3 L16.4 10.6 L14 12.7 L14.7 15.8 L12 14.2 L9.3 15.8 L10 12.7 L7.6 10.6 L10.7 10.3 Z f",
        Ico.Run => "O 15.4 4 2.1 f M5.6 9.6 L9.4 7 L13.4 9 L10.8 14 L14.6 16.6 L13.6 21.6 s M10.8 14 L8.4 17.8 L3.8 17.8 s M13.4 9 L15.6 11.8 L19.4 11.2 s",
        Ico.Walk => "O 13 3.8 2.1 f M12.4 8.4 L10.6 14 L14 17 L15 21.8 M10.6 14 L9.6 17.6 L6.8 21.6 M12.4 8.4 L8.4 10.4 L7.4 13.8 M12.4 8.4 L15 11.6 L18.2 12.6 s",
        Ico.Star => "M12 2 L15 8.6 L22 9.4 L16.8 14.2 L18.2 21.2 L12 17.7 L5.8 21.2 L7.2 14.2 L2 9.4 L9 8.6 Z f", Ico.StarEmpty => "M12 2.6 L14.8 8.9 L21.4 9.6 L16.4 14.1 L17.8 20.7 L12 17.3 L6.2 20.7 L7.6 14.1 L2.6 9.6 L9.2 8.9 Z s",
        Ico.Hospital => "M9 3 L15 3 L15 9 L21 9 L21 15 L15 15 L15 21 L9 21 L9 15 L3 15 L3 9 L9 9 Z f",
        Ico.Gun => "M2.4 6 L20.2 6 L21.6 7.4 L21.6 11 L13.8 11 L12.6 14.8 L9 14.8 L7.6 20 L3.6 20 L5.4 11 L2.4 11 Z s",
        Ico.Pin => "M12 21.8 C7 16.2 4.4 13 4.4 9.8 C4.4 5.6 7.8 2.4 12 2.4 C16.2 2.4 19.6 5.6 19.6 9.8 C19.6 13 17 16.2 12 21.8 Z s O 12 9.8 2.6 f",
        Ico.Car => "M5.4 10.8 L7.2 5.6 L16.8 5.6 L18.6 10.8 M3.2 17.4 L3.2 12.8 C3.2 11.6 4.2 10.8 5.4 10.8 L18.6 10.8 C19.8 10.8 20.8 11.6 20.8 12.8 L20.8 17.4 Z M5.8 17.6 L5.8 19.8 M18.2 17.6 L18.2 19.8 s O 7.3 14.1 1.3 f O 16.7 14.1 1.3 f",
        Ico.Cash => "R 2.4 5.8 19.2 12.4 2.2 s O 12 12 2.8 s O 6 12 1 f O 18 12 1 f", Ico.Info => "O 12 12 9.4 s M12 11.2 L12 16.6 s O 12 7.6 1.4 f",
        Ico.Sun => "O 12 12 4.2 s M12 1.8 L12 3.8 M12 20.2 L12 22.2 M1.8 12 L3.8 12 M20.2 12 L22.2 12 M4.8 4.8 L6.2 6.2 M17.8 17.8 L19.2 19.2 M4.8 19.2 L6.2 17.8 M17.8 6.2 L19.2 4.8 s",
        Ico.Moon => "M20.6 14.4 C19.3 15.1 17.8 15.4 16.2 15.4 C11.6 15.4 8 11.8 8 7.3 C8 5.7 8.4 4.2 9.2 2.9 C5.4 4.1 2.6 7.7 2.6 11.9 C2.6 17.1 6.8 21.4 12.1 21.4 C16 21.4 19.4 18.5 20.6 14.4 Z s",
        Ico.Cloud => "M7 18.8 C4.4 18.8 2.4 16.8 2.4 14.4 C2.4 12.1 4.1 10.3 6.4 10 C7 7.1 9.4 5 12.3 5 C15.5 5 18 7.2 18.5 10.3 C20.4 10.6 21.7 12.3 21.7 14.4 C21.7 16.9 19.7 18.8 17.2 18.8 Z s",
        Ico.Rain => CLOUD + " M8 18 L6.8 21.4 M12.6 18 L11.4 21.4 M17.2 18 L16 21.4 s", Ico.Storm => CLOUD + " M13.2 13.4 L10 17.8 L13.6 17.8 L10.8 22.2 s", Ico.Wind => "M2.6 9 L14 9 C16 9 17.4 7.8 17.4 6.2 C17.4 4.6 16.2 3.6 14.8 3.6 C13.6 3.6 12.8 4.2 12.4 5 M2.6 13 L18.6 13 C20.4 13 21.6 14 21.6 15.6 C21.6 17.2 20.4 18.2 19 18.2 C17.8 18.2 17 17.6 16.6 16.8 M2.6 17 L10.4 17 C11.8 17 12.8 17.8 12.8 19.2 s",
        Ico.Drop => "M12 2.6 C15.4 7 18.8 10.8 18.8 14.6 C18.8 18.4 15.8 21.4 12 21.4 C8.2 21.4 5.2 18.4 5.2 14.6 C5.2 10.8 8.6 7 12 2.6 Z s",
        Ico.Wrench or Ico.Tools => "M20.8 7 L16.9 10.6 L13.4 7.1 L17 3.2 C14.4 2.2 11.6 3 10.1 5.2 C9 6.8 8.8 8.8 9.5 10.4 L3.4 16.5 C2.4 17.5 2.4 19.4 3.5 20.5 C4.6 21.6 6.2 21.4 7.2 20.4 L13.4 14.3 C15.1 15 17 14.8 18.6 13.7 C20.8 12.2 21.8 9.6 20.8 7 Z s",
        Ico.Arrow => "M12 2 L20.4 21.4 L12 17 L3.6 21.4 Z f", Ico.Siren => "M5.4 16.8 L5.4 12.6 C5.4 8.9 8.4 6.4 12 6.4 C15.6 6.4 18.6 8.9 18.6 12.6 L18.6 16.8 s R 3 16.8 18 4.4 1.4 s M12 1.8 L12 3.2 M3.4 4.8 L4.8 6.2 M20.6 4.8 L19.2 6.2 M12 11 L12 16.6 s",
        Ico.Check => "M4 12.8 L9.6 18.4 L20.2 6.4 s", Ico.Food => "M2.6 11.6 L21.4 11.6 C21.4 16 18.8 19.2 15.6 20 L8.4 20 C5.2 19.2 2.6 16 2.6 11.6 Z M8.8 8.4 L15.8 2.4 M13.6 8.4 L19.8 3.4 s",
        Ico.Cup => "M4.4 9 L16.6 9 L15.7 18 C15.5 19.7 14.4 20.8 12.8 20.8 L8.2 20.8 C6.6 20.8 5.5 19.7 5.3 18 Z M16.5 11 C19.1 10.6 20.8 12 20.6 14 C20.4 16 18.5 16.9 15.9 16.5 M8.4 2.8 L8.4 5.8 M12.6 2.8 L12.6 5.8 s",
        Ico.Can => "M7.4 5.6 L16.6 5.6 L17.8 8.2 L17.8 18.4 L16.6 21 L7.4 21 L6.2 18.4 L6.2 8.2 Z M9 2.8 L15 2.8 s M12.9 9 L9.8 13.8 L11.8 13.8 L11 17.6 L14.2 12.8 L12.2 12.8 Z f",
        Ico.Shirt => "M8.6 3 C9.4 4.9 10.6 5.7 12 5.7 C13.4 5.7 14.6 4.9 15.4 3 L21.8 6.4 L19.7 11.1 L17 10 L17 20.8 L7 20.8 L7 10 L4.3 11.1 L2.2 6.4 Z s", Ico.Shoe => "M2.8 6 L2.8 16.6 L21.2 16.6 C21.4 13.8 20 12.5 17 11.9 C14 11.3 12 9.5 11 6.4 L8.4 7.8 C6.8 8.6 4.4 8 2.8 6 Z M2.8 20.2 L21.2 20.2 s",
        Ico.Bag => "M4 8.4 L20 8.4 L19 21 L5 21 Z M8.4 11.4 L8.4 6.8 C8.4 4.5 10 2.9 12 2.9 C14 2.9 15.6 4.5 15.6 6.8 L15.6 11.4 s", Ico.Pill => "R 2.6 7 18.8 13.6 2.4 s " + CASE + " M12 10.2 L12 17.4 M8.4 13.8 L15.6 13.8 s",
        Ico.Ammo => "M4 20.6 L4 10 C4 7 5 4.8 6.6 3.2 C8.2 4.8 9.2 7 9.2 10 L9.2 20.6 Z M4 16.4 L9.2 16.4 M14.8 20.6 L14.8 10 C14.8 7 15.8 4.8 17.4 3.2 C19 4.8 20 7 20 10 L20 20.6 Z M14.8 16.4 L20 16.4 s",
        Ico.Single => BULLET1 + " f", Ico.Burst => "M2.6 20.4 L2.6 10.6 C2.6 8.4 3.5 6.8 4.9 5.4 C6.3 6.8 7.2 8.4 7.2 10.6 L7.2 20.4 Z f M9.7 20.4 L9.7 10.6 C9.7 8.4 10.6 6.8 12 5.4 C13.4 6.8 14.3 8.4 14.3 10.6 L14.3 20.4 Z f M16.8 20.4 L16.8 10.6 C16.8 8.4 17.7 6.8 19.1 5.4 C20.5 6.8 21.4 8.4 21.4 10.6 L21.4 20.4 Z f",
        Ico.Auto => "M12 12 C9.8 8.6 8.2 7.4 6.4 7.4 C3.9 7.4 2.2 9.4 2.2 12 C2.2 14.6 3.9 16.6 6.4 16.6 C8.2 16.6 9.8 15.4 12 12 C14.2 8.6 15.8 7.4 17.6 7.4 C20.1 7.4 21.8 9.4 21.8 12 C21.8 14.6 20.1 16.6 17.6 16.6 C15.8 16.6 14.2 15.4 12 12 s",
        Ico.Helmet => "M2.8 14.4 C2.8 8.4 6.8 4 12 4 C17.2 4 21.2 8.4 21.2 14.4 L21.2 17.6 L16.8 17.6 L15 13.2 L2.8 13.2 M2.8 14 L2.8 17 L8 19.8 s", Ico.Vest => "M7.2 2.8 L9 2.8 C9 6.6 10.2 8.2 12 8.2 C13.8 8.2 15 6.6 15 2.8 L16.8 2.8 L17.8 9 L20.2 11 L20.2 21 L3.8 21 L3.8 11 L6.2 9 Z M7.4 13.6 L10.4 13.6 L10.4 17.2 L7.4 17.2 Z M13.6 13.6 L16.6 13.6 L16.6 17.2 L13.6 17.2 Z s",
        Ico.Legs => "M5.6 2.8 L18.4 2.8 L20.2 21.2 L14.8 21.2 L12 9.4 L9.2 21.2 L3.8 21.2 Z s", Ico.Paper => "M4.8 2.6 L14.6 2.6 L19.6 7.6 L19.6 21.4 L4.8 21.4 Z M14.4 2.8 L14.4 7.8 L19.4 7.8 M8.4 12.4 L16 12.4 M8.4 16.6 L13.4 16.6 s",
        Ico.Bed => "M2.4 4.8 L2.4 19.6 M2.4 15.8 L21.6 15.8 M21.6 19.6 L21.6 12.8 C21.6 10.6 20.2 9.2 18 9.2 L10.4 9.2 L10.4 15.6 s O 6.4 11.4 1.9 s", Ico.Eye => EYE, Ico.EyeOff => EYE + " M4 20.6 L20 3.4 s",
        Ico.Phone => "R 5.8 2 12.4 20 2.8 s M10.4 18.4 L13.6 18.4 s", Ico.Home => "M2.6 11.8 L12 3.2 L21.4 11.8 M5.2 9.8 L5.2 20.8 L18.8 20.8 L18.8 9.8 M9.8 20.6 L9.8 14.2 L14.2 14.2 L14.2 20.6 s", Ico.Work => "R 2.6 7 18.8 13.4 2.2 s " + CASE + " M2.6 13 L21.4 13 s",
        Ico.Fuel => "M4 21 L4 4.6 C4 3.6 4.7 2.9 5.7 2.9 L12.3 2.9 C13.3 2.9 14 3.6 14 4.6 L14 21 M2.4 21 L15.6 21 M4 10.4 L14 10.4 M14 13 L16.4 13 L16.4 17.4 C16.4 18.7 17.2 19.5 18.3 19.5 C19.4 19.5 20.2 18.7 20.2 17.4 L20.2 9 L16.8 5.2 s",
        Ico.Bus => "R 3.8 2.8 16.4 15.8 2.8 s M3.8 11.8 L20.2 11.8 M6.8 18.8 L6.8 21.4 M17.2 18.8 L17.2 21.4 s O 7.8 15.2 1.2 f O 16.2 15.2 1.2 f", Ico.Train => "R 4.4 2.4 15.2 15.6 4.4 s M4.4 11 L19.6 11 M8.6 18.2 L5.6 21.8 M15.4 18.2 L18.4 21.8 s O 8.4 14.5 1.2 f O 15.6 14.5 1.2 f",
        Ico.Key => "O 7.4 15 4.6 s M10.8 11.6 L19.8 2.6 M16 6.4 L19.4 9.8 M13 9.4 L15.6 12 s", Ico.Book => "M12 6.4 C9.6 4.6 6.4 4.2 2.6 4.4 L2.6 18.2 C6.4 18 9.6 18.6 12 20.4 C14.4 18.6 17.6 18 21.4 18.2 L21.4 4.4 C17.6 4.2 14.4 4.6 12 6.4 Z M12 6.4 L12 20 s",
        Ico.School => "M1.8 9 L12 3.8 L22.2 9 L12 14.2 Z M6 11.4 L6 16.6 C9.6 19.6 14.4 19.6 18 16.6 L18 11.4 M22 9.2 L22 15.2 s", Ico.Flame => "M12.4 2.2 C13 6.2 19 8.6 19 14.4 C19 18.6 15.9 21.6 12 21.6 C8.1 21.6 5 18.6 5 14.4 C5 11.6 6.8 9.8 8 8 C8.6 10 9.4 10.8 10.4 11 C10.6 8 10.6 4.8 12.4 2.2 Z s",
        Ico.Tree => "M12 2.4 C15 2.4 16.9 4.4 16.9 6.7 C19.4 7.1 20.8 9 20.8 11.2 C20.8 13.8 18.7 15.7 16 15.7 L8 15.7 C5.3 15.7 3.2 13.8 3.2 11.2 C3.2 9 4.6 7.1 7.1 6.7 C7.1 4.4 9 2.4 12 2.4 Z M12 9.6 L12 21.6 M12 13.6 L15 11 s", Ico.Fish => "M2.2 12 C5.2 7.2 8.8 5.4 12.6 5.4 C15.6 5.4 17.6 7.4 19 9.6 L21.8 6.8 L21.8 17.2 L19 14.4 C17.6 16.6 15.6 18.6 12.6 18.6 C8.8 18.6 5.2 16.8 2.2 12 Z s O 8 10.6 1.3 f",
        Ico.Camera or Ico.Photo => "M2.8 8.4 C2.8 7.3 3.6 6.6 4.6 6.6 L7.4 6.6 L9 3.8 L15 3.8 L16.6 6.6 L19.4 6.6 C20.4 6.6 21.2 7.3 21.2 8.4 L21.2 18.2 C21.2 19.2 20.4 20 19.4 20 L4.6 20 C3.6 20 2.8 19.2 2.8 18.2 Z s O 12 12.9 3.9 s", Ico.Box => "M12 2.4 L20.8 7 L20.8 17 L12 21.6 L3.2 17 L3.2 7 Z M3.4 7.2 L12 11.6 L20.6 7.2 M12 11.6 L12 21.4 M7.6 4.8 L16.2 9.4 s",
        Ico.Mail => "R 2.4 4.6 19.2 14.8 2.4 s M3.2 6.6 L12 13.2 L20.8 6.6 s", Ico.Bolt => "M13.8 1.8 L4.2 13.8 L10.8 13.8 L9.8 22.2 L19.8 9.8 L13 9.8 Z f",
        Ico.Bike => "O 5.4 16 3.9 s O 18.6 16 3.9 s M5.4 16 L9 9.2 L16 9.2 L18.6 16 M9 9.2 L12.2 16 L5.4 16 M12.2 16 L16 9.2 L15 6 L17.8 6 M7.4 6.8 L10.2 6.8 M8.2 6.8 L9 9.2 s", Ico.Scooter => "O 5.4 18 2.7 s O 18.8 18 2.7 s M8.2 18 L14.4 18 L17.4 14.8 L14.6 4 L11.4 4 s",
        Ico.Search => "O 10.4 10.4 6.9 s M15.6 15.6 L21.4 21.4 s", Ico.Sliders => "M3.4 7 L12.8 7 M17.8 7 L20.6 7 M3.4 17 L6.2 17 M11.2 17 L20.6 17 s O 15.3 7 2.5 s O 8.7 17 2.5 s", Ico.Clock => "O 12 12 9.4 s M12 6.6 L12 12.2 L15.8 14.4 s", Ico.Play => "M7 3.6 L20 12 L7 20.4 Z f",
        Ico.Plus => "M12 4.4 L12 19.6 M4.4 12 L19.6 12 s", Ico.Minus => "M4.4 12 L19.6 12 s", Ico.Exit => "M10 3.2 L5.4 3.2 C4.3 3.2 3.4 4.1 3.4 5.2 L3.4 18.8 C3.4 19.9 4.3 20.8 5.4 20.8 L10 20.8 M9.2 12 L21 12 M16.4 7.2 L21.2 12 L16.4 16.8 s",
        Ico.Chat => "M4.6 3.8 L19.4 3.8 C20.6 3.8 21.6 4.8 21.6 6 L21.6 14.8 C21.6 16 20.6 17 19.4 17 L11 17 L6.4 21 L6.4 17 L4.6 17 C3.4 17 2.4 16 2.4 14.8 L2.4 6 C2.4 4.8 3.4 3.8 4.6 3.8 Z M7.4 8.6 L16.6 8.6 M7.4 12.4 L13 12.4 s", Ico.Map => "M2.8 6 L9 3.2 L15 6 L21.2 3.2 L21.2 18 L15 20.8 L9 18 L2.8 20.8 Z M9 3.4 L9 17.8 M15 6.2 L15 20.6 s",
        Ico.Person => "O 12 7.4 4.2 s M3.8 21 C4.2 16.8 7.4 14.6 12 14.6 C16.6 14.6 19.8 16.8 20.2 21 s", Ico.Lock => "R 4.2 10.4 15.6 11 2.4 s M7.8 10.2 L7.8 7.4 C7.8 4.7 9.6 2.8 12 2.8 C14.4 2.8 16.2 4.7 16.2 7.4 L16.2 10.2 s O 12 15.8 1.5 f", Ico.Ticket => "M2.8 6.2 L21.2 6.2 L21.2 10 C20 10.2 19.2 11 19.2 12 C19.2 13 20 13.8 21.2 14 L21.2 17.8 L2.8 17.8 L2.8 14 C4 13.8 4.8 13 4.8 12 C4.8 11 4 10.2 2.8 10 Z M14 9.4 L14 14.6 s",
        Ico.Spark => "M10.6 3 C11.4 8.8 13.4 10.6 19 11.4 C13.4 12.2 11.4 14 10.6 19.8 C9.8 14 7.8 12.2 2.2 11.4 C7.8 10.6 9.8 8.8 10.6 3 Z f M19 15.8 L19 21.4 M16.2 18.6 L21.8 18.6 M19.4 2.6 L19.4 6.2 M17.6 4.4 L21.2 4.4 s", Ico.Filter => "M2.8 4.8 L21.2 4.8 L14.2 13 L14.2 20.4 L9.8 18 L9.8 13 Z s",
        Ico.Left => "M15.4 4.6 L8 12 L15.4 19.4 s", Ico.Right => "M8.6 4.6 L16 12 L8.6 19.4 s", Ico.Up => "M4.6 15.4 L12 8 L19.4 15.4 s", Ico.Down => "M4.6 8.6 L12 16 L19.4 8.6 s", Ico.Close => "M5.2 5.2 L18.8 18.8 M18.8 5.2 L5.2 18.8 s",
        Ico.TurnLeft => "M19.6 21 L19.6 12.8 C19.6 10.6 18 9 15.8 9 L4 9 M9.4 3.4 L3.8 9 L9.4 14.6 s", Ico.TurnRight => "M4.4 21 L4.4 12.8 C4.4 10.6 6 9 8.2 9 L20 9 M14.6 3.4 L20.2 9 L14.6 14.6 s", Ico.Straight => "M12 21.4 L12 3.2 M6 9.2 L12 3.2 L18 9.2 s", Ico.Around => "M17.8 21 L17.8 9.2 C17.8 5.8 15.6 3.4 12.4 3.4 C9.2 3.4 7 5.8 7 9.2 L7 17.6 M2.6 13.2 L7 17.6 L11.4 13.2 s",
        Ico.Battery => "R 2.4 7.2 16.4 9.6 2.2 s M21.8 10.6 L21.8 13.4 s", Ico.Flag => "M5 21.6 L5 3.4 L19.4 3.4 L16.2 8.2 L19.4 13 L5 13 s", Ico.Sound => "M3.2 9 L7.2 9 L12.2 4.6 L12.2 19.4 L7.2 15 L3.2 15 Z M15.8 8.8 C17.6 10.6 17.6 13.4 15.8 15.2 M18.6 5.8 C22 9.2 22 14.8 18.6 18.2 s", Ico.Screen => "R 2.4 3.8 19.2 13 2.2 s M8.2 20.8 L15.8 20.8 M12 17 L12 20.6 s",
        Ico.Mouse => "R 6.2 2.4 11.6 19.2 5.8 s M12 6.4 L12 10.2 s", Ico.Target => "O 12 12 7.2 s O 12 12 1.4 f M12 1.8 L12 6.6 M12 17.4 L12 22.2 M1.8 12 L6.6 12 M17.4 12 L22.2 12 s", Ico.Trophy => "M7 3.2 L17 3.2 L17 9.4 C17 12.6 14.8 14.8 12 14.8 C9.2 14.8 7 12.6 7 9.4 Z M7 5.2 L3.2 5.2 C3.2 8.8 4.6 10.8 7.4 11 M17 5.2 L20.8 5.2 C20.8 8.8 19.4 10.8 16.6 11 M12 14.8 L12 18.4 M7.6 21 L16.4 21 M9.4 18.4 L14.6 18.4 s",
        Ico.Hand => "M7.4 12.6 L7.4 6 C7.4 4.2 10 4.2 10 6 L10 11 M10 11 L10 4.2 C10 2.4 12.6 2.4 12.6 4.2 L12.6 11 M12.6 11 L12.6 5.2 C12.6 3.6 15.2 3.6 15.2 5.2 L15.2 12 M15.2 12 L15.2 8 C15.2 6.4 17.8 6.4 17.8 8 L17.8 15 C17.8 19 15.4 21.6 12 21.6 C9 21.6 7.4 20 6 17.4 L3.8 13.4 C3 11.8 5 10.6 6 12 L7.4 14 s",
        Ico.Skull => "M12 2.6 C6.8 2.6 3.2 6.2 3.2 11 C3.2 14 4.6 16.2 7 17.6 L7 21 L17 21 L17 17.6 C19.4 16.2 20.8 14 20.8 11 C20.8 6.2 17.2 2.6 12 2.6 Z s O 8.6 11.4 1.9 f O 15.4 11.4 1.9 f M10.6 21 L10.6 18.6 M13.4 21 L13.4 18.6 s", Ico.Lift => "R 3.4 2.6 17.2 18.8 2 s M12 2.8 L12 21.2 M6 10.6 L7.8 8.4 L9.4 10.6 M14.6 13.4 L16.2 15.6 L18 13.4 s",
        Ico.Palette => "M12 2.6 C6.6 2.6 2.4 6.8 2.4 12 C2.4 17.2 6.6 21.4 12 21.4 C13.6 21.4 14.4 20.4 14.2 19 C13.8 16.8 15 15.6 17 15.6 L18.4 15.6 C20.4 15.6 21.6 14.2 21.6 12 C21.6 6.8 17.4 2.6 12 2.6 Z s O 7.4 11.6 1.4 f O 10.6 7.2 1.4 f O 15.6 7.8 1.4 f",
        _ => ""
    };

    struct Step { public char op; public float a, b, c, d, e, f; }
    static readonly Dictionary<Ico, Step[]> read = new Dictionary<Ico, Step[]>();   // (only numbers: nothing of the last Play is kept in it)
    static Step[] Read(Ico k)
    {
        if (read.TryGetValue(k, out var s)) return s; var o = new List<Step>(); var t = Src(k); int i = 0; float N() { while (i < t.Length && t[i] == ' ') i++; int j = i; while (j < t.Length && (char.IsDigit(t[j]) || t[j] == '.' || t[j] == '-')) j++; float v = float.Parse(t.Substring(i, j - i), CultureInfo.InvariantCulture); i = j; return v; }
        while (i < t.Length) { char c = t[i++]; if (c == ' ') continue; var q = new Step { op = c }; int n = c == 'M' || c == 'L' ? 2 : c == 'C' ? 6 : c == 'O' ? 3 : c == 'R' ? 5 : 0; if (n > 0) q.a = N(); if (n > 1) q.b = N(); if (n > 2) q.c = N(); if (n > 3) q.d = N(); if (n > 4) q.e = N(); if (n > 5) q.f = N(); o.Add(q); }
        return read[k] = o.ToArray();
    }
    // inside the square at o with side s; line: thickness on the grid
    public static void Paint(Painter2D p, Ico k, Vector2 o, float s, Color c, float line = 2f)
    {
        float u = s / 24f; Vector2 V(float x, float y) => new Vector2(o.x + x * u, o.y + y * u); p.fillColor = c; p.strokeColor = c; p.lineWidth = line * u; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; bool open = false;
        foreach (var q in Read(k))
        {
            if (!open && q.op != 's' && q.op != 'f') { p.BeginPath(); open = true; }
            switch (q.op)
            {
                case 'M': p.MoveTo(V(q.a, q.b)); break; case 'L': p.LineTo(V(q.a, q.b)); break; case 'C': p.BezierCurveTo(V(q.a, q.b), V(q.c, q.d), V(q.e, q.f)); break; case 'Z': p.ClosePath(); break;
                case 'O': p.MoveTo(V(q.a + q.c, q.b)); p.Arc(V(q.a, q.b), q.c * u, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); break;
                case 'R': Draw.RoundTo(p, o.x + q.a * u, o.y + q.b * u, q.c * u, q.d * u, q.e * u); break;
                case 's': p.Stroke(); open = false; break; case 'f': p.Fill(); open = false; break;
            }
        }
    }
}
