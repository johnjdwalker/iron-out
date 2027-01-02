using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class PartDef
{
    public string name, label; public float[] center, weld, terminal; public bool hot, gadget, attach; [SerializeField] bool @base; public bool Base => @base;
    public Vector3 Center => V(center, 0); public Vector3 Terminal => V(terminal, 0); public int Welds => weld == null ? 0 : weld.Length / 3; public Vector3 Weld(int i) => V(weld, i * 3);
    public static Vector3 V(float[] f, int i) => f == null || f.Length < i + 3 ? Vector3.zero : new Vector3(f[i], f[i + 1], f[i + 2]);
}
/// <summary>One thing you can build. Blender writes these next to the models.</summary>
[Serializable] public class ItemDef
{
    public string name, title, kind, power, action, edgeKind, fire; public PartDef[] parts; public string[] wires, colors; public float mass = 1, damage = 20, rpm = 300, spread, travel, radius; public float[] grip, muzzle, support, edgeAt, tip, eject, recoil; public bool edge, spikes, auto, pump, bolt, heavy; public float full = 1; public string[] marks; public float[] markAt; public bool Vehicle => kind == "vehicle"; public int rounds, pellets = 1;
    public Vector3 Grip => PartDef.V(grip, 0); public Vector3 Support => PartDef.V(support, 0); public Vector3 Muzzle => PartDef.V(muzzle, 0); public Vector3 EdgeAt => PartDef.V(edgeAt, 0); public bool Gun => kind == "gun"; public bool Suit => kind == "suit"; public bool Thrown => kind == "shield" || kind == "hammer" || kind == "axe" || kind == "spear" || name == "Dagger"; public bool Straight => kind == "spear" || name == "Dagger";
    static ItemDef[] all; static readonly string[] Order = { "Shield", "Hammer", "Axe", "Supercar", "Helicopter", "Jet", "Suit", "Tyrant", "NightClaw", "RedMender", "BadgerClaw", "WebBlaster", "Gauntlet", "Bow", "Claws", "Spear", "Scepter", "StarBlaster", "TitanSword", "ShockBaton", "OrbBomb",
        "Pistol", "Revolver", "HandCannon", "MachinePistol", "PocketPistol", "LongSlide", "TargetPistol", "Derringer", "SnubRevolver", "RayPistol", "Broomhandle", "TacPistol", "SMG", "NightSMG", "PDW", "DrumGun", "Rifle", "Carbine", "AK", "Bullpup", "BattleRifle", "LMG", "Minigun", "Marksman", "Sniper", "ScoutRifle", "RailGun", "Lever", "Shotgun", "Double", "SawedOff", "PumpShorty", "DrumShotgun", "GrenadeLauncher", "NailGun", "Knife", "Dagger", "Machete", "Cleaver", "Katana", "TwinFang", "Bat", "Mace", "Sledge", "Crowbar", "Pickaxe", "Wrench", "Halberd" };
    /// <summary>The first hero weapon, the first gun and the first blade, for skipping through the list.</summary>
    public static readonly string[] Kinds = { "Shield", "Supercar", "Suit", "WebBlaster", "Pistol", "SMG", "Shotgun", "Knife" }; public static int Find(string n) => Array.FindIndex(All, d => d.name == n);
    public static ItemDef[] All { get { if (all == null) { var l = new List<ItemDef>(); foreach (var n in Order) l.Add(JsonUtility.FromJson<ItemDef>(Resources.Load<TextAsset>("Items/" + n).text)); all = l.ToArray(); } return all; } }
    public static readonly (string, Color)[] Colors = { ("PURPLE", new Color(.20f, .03f, .42f)), ("ORANGE", new Color(.85f, .26f, .02f)), ("BLUE", new Color(.02f, .10f, .50f)), ("RED", new Color(.48f, .015f, .015f)), ("GOLD", new Color(.72f, .45f, .12f)), ("GREEN", new Color(.025f, .16f, .05f)), ("BLACK", new Color(.022f, .022f, .025f)), ("SILVER", new Color(.5f, .51f, .53f)), ("WHITE", new Color(.8f, .8f, .8f)), ("PINK", new Color(.8f, .10f, .35f)), ("TEAL", new Color(.01f, .32f, .35f)), ("YELLOW", new Color(.75f, .50f, .03f)), ("BROWN", new Color(.22f, .095f, .04f)) };
    public static Color Named(string n) { foreach (var (k, c) in Colors) if (k.Equals(n, StringComparison.OrdinalIgnoreCase)) return c; return Color.gray; }
}
