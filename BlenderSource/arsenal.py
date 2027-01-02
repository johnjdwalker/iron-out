"""The second batch: fifteen more guns and ten hero weapons, all our own designs.
blender -b --python arsenal.py -- Revolver Bow ...      (no names = all)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from items import *
from ironlib import np, math, bpy, A
import items

VOID = "Void"
def drop(it, *names):
    it.d["parts"] = [p for p in it.d["parts"] if p["name"] not in names]
    for n in names: bpy.data.objects.remove(bpy.data.objects[n])
def gun(name, title, **kw): return Item(name, title, kind="gun", **{**dict(pellets=1, spread=1., auto=False), **kw})
def bore(h, y, z, r, x=0): h.rod((x, y, z), (x, y, z + .0006), r, VOID, bevel=0)
def barrel(h, y, z0, z1, r, tip=None, hole=.005, x=0):
    h.rod((x, y, z0), (x, y, z1), r, STEEL, seg=18)
    if tip: h.rod((x, y, z1 - tip), (x, y, z1), r * 1.45, BLACK, seg=16)
    bore(h, y, z1, hole, x)
def vents(h, y, z0, n, step, x, size=(.003, .010, .018)): [h.box((s * x, y, z0 + k * step), size, VOID, .001) for s in (1, -1) for k in range(n)]
def serr(h, y, z0, n, x, step=.0055, hh=.02): [h.box((s * x, y, z0 + k * step), (.0015, hh, .0022), BLACK, .0004) for s in (1, -1) for k in range(n)]
def mag(h, y, z, n, w=.021, d=.056, curve=.0012, lean=2.2, mat=DARK):
    bend(h, [(y + .015 - k * .026, z + curve * k * k) for k in range(n + 1)], w, d, mat)
    k = n - .45; h.box((0, y - k * .026, z + curve * k * k), (w + .004, .010, d + .006), BLACK, .002, (-k * lean, 0, 0))
def drum(h, y, z, r, w):
    h.lathe([(0, -w / 2), (r * .9, -w / 2), (r, -w / 2 + .006), (r, w / 2 - .006), (r * .9, w / 2), (0, w / 2)], DARK, 36, "z", (0, y, z)); [ring(h, r * .45, r * .55, s, .003, STEEL, "z", 30, .001, (0, y, z)) for s in (w / 2, -w / 2 - .003)]
    for k in range(8): a = k * math.pi / 4; h.box((r * .75 * math.cos(a), y + r * .75 * math.sin(a), z), (.012, .005, w + .004), BLACK, .001, (0, 0, math.degrees(a)))
def woodstock(h, z, y=.030, l=.27): prism(h, [(z, y), (z, y - .044), (z - .045, y - .078), (z - .080, y - .086), (z - .100, y - .060), (z - l + .012, y - .122), (z - l, y - .116), (z - l, y - .020), (z - .13, y - .022), (z - .06, y - .010)], -.0165, .0165, PAINT2, "zy"); h.box((0, y - .068, z - l - .005), (.035, .106, .012), RUBBER, .004)
def polystock(h, z, y=.034, l=.17): prism(h, [(z, y - .002), (z - l + .015, y), (z - l, y - .010), (z - l, y - .130), (z - l + .020, y - .134), (z - l + .065, y - .060), (z, y - .038)], -.015, .015, PAINT2, "zy"); h.box((0, y - .070, z - l - .003), (.033, .126, .011), RUBBER, .004)
def scope(h, y, z, l=.24, r=.0125):
    h.rod((0, y, z - l / 2), (0, y, z + l / 2), r, BLACK, seg=22)
    for s, k, q in ((1, 1.75, .07), (-1, 1.5, .05)): h.rod((0, y, z + s * (l / 2 - q)), (0, y, z + s * l / 2), r * k, BLACK, seg=24); h.rod((0, y, z + s * l / 2), (0, y, z + s * (l / 2 + .0008)), r * k * .86, GLASS, seg=24, bevel=0)
    h.rod((0, y, z), (0, y + .024, z), .008, DARK, seg=14); h.rod((0, y, z), (.024, y, z), .008, DARK, seg=14); [h.box((0, y - .014, z + s * .045), (.020, .024, .016), DARK, .003) for s in (1, -1)]
def gem(h, c, r, mat): c = A(*c); h.rod(c, c + A(0, r * .75, 0), r, mat, r2=r * .45, seg=10, bevel=.0005)

# ---------------------------------------------------------------- handguns
def Revolver():
    it = gun("Revolver", "HEAVY REVOLVER", mass=1.2, damage=48, recoil=[5, 12], rpm=170, rounds=6, spread=.5, colors=["Silver", "Brown"])
    h = Hard(); prism(h, [(-.030, .044), (.074, .044), (.074, .036), (-.006, .036), (-.006, -.006), (.074, -.006), (.074, -.018), (-.020, -.018), (-.036, .010)], -.010, .010, PAINT, "zy"); grip_(h, -.018, -.012, .028, .100, 20, PAINT2); guard(h, -.006, .056, -.018, .030); h.box((0, .046, -.034), (.007, .022, .012), STEEL, .002, (-25, 0, 0)); it.part(h, "Frame", "REVOLVER FRAME", base=True, bevel=.002)
    h = Hard(); h.rod((0, .015, -.002), (0, .015, .046 + .022), .0195, STEEL, seg=30)
    for k in range(6): a = k * math.pi / 3; c = (.0125 * math.cos(a), .015 + .0125 * math.sin(a)); h.rod((c[0], c[1], .068), (c[0], c[1], .0686), .0052, VOID, bevel=0, seg=12); h.rod((c[0], c[1], -.0026), (c[0], c[1], -.002), .0055, VOID, bevel=0, seg=16); a += math.pi / 6; h.rod((.0205 * math.cos(a), .015 + .0205 * math.sin(a), .022), (.0205 * math.cos(a), .015 + .0205 * math.sin(a), .066), .0036, DARK, seg=8)
    it.part(h, "Cylinder", "CYLINDER", gadget=True)
    h = Hard(); barrel(h, .027, .074, .215, .0105, hole=.0062); h.box((0, .010, .125), (.013, .022, .100), STEEL, .004); h.box((0, .041, .144), (.008, .006, .138), DARK, .001); h.box((0, .050, .204), (.004, .012, .014), BLACK, .001); it.part(h, "Barrel", "HEAVY BARREL", [(0, .042, .077), (0, -.004, .077)])
    it.d.update(grip=[0, -.050, -.030], muzzle=[0, .027, .218], support=[0, -.05, -.01], action="Cylinder", travel=0); it.done()
def HandCannon():
    it = gun("HandCannon", "HAND CANNON", mass=1.9, damage=44, recoil=[5.4, 13], rpm=230, rounds=8, spread=.5, colors=["Gold", "Black"])
    h = Hard(); h.box((0, -.002, .060), (.032, .024, .205), PAINT, .004); grip_(h, .0, -.012, .034, .108, 14); guard(h, .012, .076, -.012, .034); it.part(h, "Frame", "CANNON FRAME", base=True)
    h = Hard(); prism(h, [(-.020, .0), (.020, .0), (.020, .020), (.011, .040), (-.011, .040), (-.020, .020)], -.050, .100, PAINT, "xy"); serr(h, .018, -.042, 8, .0195, .006, .022); h.box((0, .043, -.040), (.018, .006, .008), BLACK, .001); h.box((.019, .022, .045), (.004, .014, .034), STEEL, .001); it.part(h, "Slide", "HEAVY SLIDE", [(0, .008, -.03)], bevel=.002)
    h = Hard(); prism(h, [(-.017, .010), (.017, .010), (.017, .024), (.009, .038), (-.009, .038), (-.017, .024)], .100, .205, STEEL, "xy"); bore(h, .024, .205, .0066); [h.box((0, .0385, .118 + k * .012), (.012, .004, .006), DARK, .001) for k in range(6)]; h.box((0, .043, .196), (.004, .008, .010), BLACK, .001); it.part(h, "Barrel", "SQUARE BARREL", [(.014, .012, .103), (-.014, .012, .103)], bevel=.002)
    h = Hard(); r = math.radians(14); h.box((0, -.010 - .056 * math.cos(r), -.056 * math.sin(r)), (.023, .104, .036), DARK, .003, (14, 0, 0)); h.box((0, -.010 - .114 * math.cos(r), -.114 * math.sin(r)), (.034, .010, .050), BLACK, .003, (14, 0, 0)); it.part(h, "Magazine", "BIG PISTOL MAG", gadget=True)
    extras(it, (.024, .206), (.044, .0), None, .0165, .13); it.d.update(grip=[0, -.050, -.012], muzzle=[0, .024, .208], support=[0, -.055, 0], action="Slide", travel=.040, eject=[.02, .034, .05]); it.done()
def MachinePistol():
    it = gun("MachinePistol", "MACHINE PISTOL", mass=1.5, damage=11, recoil=[1.2, 2.9], rpm=1150, auto=True, rounds=32, spread=2.2, colors=["Black", "Silver"])
    h = Hard(); h.box((0, .020, .045), (.036, .052, .19), PAINT, .004); grip_(h, .036, -.006, .034, .098, 0); guard(h, .062, .116, -.006, .030); h.rod((0, .046, .02), (0, .060, .02), .007, STEEL, seg=12); serr(h, .022, -.040, 6, .0180, .006, .03); rail(h, .045, .125, .049); it.part(h, "Body", "SQUARE BODY", base=True)
    h = Hard(); barrel(h, .024, .140, .205, .0085, .02); ring(h, .010, .0165, .140, .012, PAINT2, "z", 20, .001, (0, .024, 0)); it.part(h, "Barrel", "STUBBY BARREL", [(0, .040, .141)])
    h = Hard(); [h.rod((s * .012, .028, -.050), (s * .012, .028, -.190), .004, DARK, seg=8) for s in (1, -1)]; h.box((0, .010, -.194), (.034, .070, .010), PAINT2, .004); it.part(h, "Stock", "FOLDING STOCK", [(.012, .028, -.052), (-.012, .028, -.052)])
    h = Hard(); h.box((0, -.115, .036), (.022, .090, .034), DARK, .003); h.box((0, -.163, .036), (.027, .010, .040), BLACK, .002); h.box((0, -.06, .036), (.020, .06, .030), DARK, .002); it.part(h, "Magazine", "LONG MAG", gadget=True)
    extras(it, (.024, .206), (.056, .085), None, .0165, .14); it.d.update(grip=[0, -.050, .036], muzzle=[0, .024, .208], support=[0, .0, .13], action="", travel=0, eject=[.02, .030, .06]); it.done()
def SawedOff():
    it = gun("SawedOff", "SAWED-OFF SHOTGUN", mass=1.9, damage=13, recoil=[13, 24], rpm=190, rounds=2, pellets=12, spread=8, colors=["Black", "Brown"])
    h = Hard(); prism(h, [(-.060, .030), (-.050, .046), (.060, .046), (.060, -.012), (-.020, -.022), (-.060, -.014)], -.022, .022, PAINT, "zy"); guard(h, -.050, .026, -.016, .032); [h.box((s * .010, .050, -.050), (.007, .020, .012), STEEL, .002, (-25, 0, 0)) for s in (1, -1)]; it.part(h, "Body", "SAWED-OFF BODY", base=True, bevel=.002)
    h = Hard()
    for s in (1, -1): h.rod((s * .0130, .028, .058), (s * .0130, .028, .255), .0130, STEEL, seg=20); bore(h, .028, .255, .0100, s * .0130)
    h.box((0, .006, .125), (.044, .024, .105), PAINT2, .009); h.box((0, .041, .155), (.008, .005, .19), DARK, .001); it.part(h, "Barrel", "SHORT TWIN BARRELS", [(.013, .041, .064), (-.013, .041, .064)])
    h = Hard(); prism(h, [(-.058, .030), (-.058, -.014), (-.090, -.055), (-.120, -.105), (-.150, -.098), (-.135, -.040), (-.105, .010)], -.016, .016, PAINT2, "zy"); [h.box((s * .0164, -.045 - k * .010, -.100 - k * .004), (.002, .003, .028), BLACK, .0005) for s in (1, -1) for k in range(5)]; it.part(h, "Stock", "PISTOL GRIP", [(0, .031, -.060)], bevel=.006)
    it.d.update(grip=[0, -.045, -.102], muzzle=[0, .028, .258], support=[0, 0, .12], action="", travel=0, eject=[0, .05, -.04]); it.done()

# ---------------------------------------------------------------- automatics
def PDW():
    it = gun("PDW", "COMPACT PDW", mass=2.6, damage=14, recoil=[1.0, 2.1], rpm=900, auto=True, rounds=50, spread=1.1, colors=["Black", "Green"])
    h = Hard(); prism(h, [(-.215, .050), (.150, .050), (.165, .030), (.140, -.005), (.100, -.055), (.070, -.060), (.055, -.020), (.030, -.020), (.010, -.070), (-.030, -.075), (-.050, -.030), (-.110, -.040), (-.150, -.085), (-.215, -.080)], -.024, .024, PAINT, "zy"); h.box((0, -.016, -.221), (.046, .130, .012), RUBBER, .004); guard(h, .000, .066, -.022, .026); rail(h, .02, .14, .087); [h.box((s * .012, .066, .135), (.006, .040, .014), DARK, .002) for s in (1, -1)]; it.part(h, "Body", "PDW BODY", base=True, bevel=.006)
    h = Hard(); barrel(h, .026, .150, .245, .0085, .03); ring(h, .009, .018, .152, .014, PAINT2, "z", 20, .002, (0, .026, 0)); it.part(h, "Barrel", "PDW BARREL", [(0, .046, .158)])
    h = Hard(); h.box((0, .064, -.045), (.040, .022, .290), DARK, .006); [h.rod((-.012, .0757, -.16 + k * .018), (.012, .0757, -.16 + k * .018), .0036, GOLD, seg=8) for k in range(13)]; h.box((0, .066, -.196), (.044, .026, .014), BLACK, .003); it.part(h, "Magazine", "TOP MAG", gadget=True)
    extras(it, (.026, .246), (.095, .08), None, .0165, .13); it.d.update(grip=[0, -.045, -.012], muzzle=[0, .026, .248], support=[0, -.035, .085], action="", travel=0, eject=[0, -.05, -.10]); it.done()
def DrumGun():
    it = gun("DrumGun", "DRUM GUN", mass=4.2, damage=17, recoil=[1.5, 3.0], rpm=780, auto=True, rounds=50, spread=1.5, colors=["Black", "Brown"])
    h = Hard(); h.box((0, .024, .030), (.034, .044, .230), PAINT, .005); grip_(h, -.030, .002, .028, .096, 18, WOOD); guard(h, -.008, .050, .002, .030); h.rod((0, .046, .03), (0, .058, .03), .007, STEEL, seg=12); h.box((0, .052, -.072), (.022, .014, .006), BLACK, .001); it.part(h, "Body", "DRUM GUN BODY", base=True)
    h = Hard(); barrel(h, .028, .145, .440, .0090, .045); [ring(h, .009, .0155, .165 + k * .011, .0045, DARK, "z", 18, .001, (0, .028, 0)) for k in range(14)]; h.box((0, -.002, .250), (.026, .020, .110), PAINT2, .007); grip_(h, .255, -.008, .027, .080, 8, WOOD); h.box((0, .046, .425), (.004, .018, .008), BLACK, .001); it.part(h, "Barrel", "RIBBED BARREL", [(.012, .030, .148), (-.012, .030, .148)])
    h = Hard(); woodstock(h, -.086, .036, .25); it.part(h, "Stock", "WOOD STOCK", [(0, .036, -.090)], bevel=.006)
    h = Hard(); drum(h, -.058, .085, .060, .040); it.part(h, "Magazine", "ROUND DRUM", gadget=True)
    it.d.update(grip=[0, -.045, -.044], muzzle=[0, .028, .443], support=[0, -.045, .25], action="", travel=0, eject=[.02, .034, .04]); it.done()
def Carbine():
    it = gun("Carbine", "SHORT CARBINE", mass=2.7, damage=23, recoil=[1.7, 4.2], rpm=800, auto=True, rounds=30, spread=.9, colors=["Brown", "Black"])
    h = Hard(); h.box((0, -.004, .045), (.032, .040, .180), PAINT, .006); h.box((0, -.020, .100), (.030, .060, .064), PAINT, .005); h.box((0, .036, .045), (.034, .040, .190), PAINT, .007); grip_(h, -.012, -.022, .029, .100, 20); guard(h, .004, .068, -.022, .034); rail(h, -.045, .135, .0595); h.box((.017, .036, .060), (.004, .016, .050), STEEL, .001); it.part(h, "Body", "CARBINE BODY", base=True)
    h = Hard(); barrel(h, .036, .140, .330, .0085, .035); h.box((0, .036, .212), (.040, .044, .135), PAINT2, .009); vents(h, .036, .165, 4, .030, .0202); rail(h, .150, .275, .0595, PAINT2); it.part(h, "Barrel", "SHORT BARREL", [(.02, .036, .146), (-.02, .036, .146)])
    h = Hard(); h.rod((0, .020, -.045), (0, .020, -.150), .0125, DARK, seg=16); prism(h, [(-.100, .038), (-.205, .038), (-.212, .030), (-.212, -.080), (-.196, -.082), (-.165, -.020), (-.100, -.004)], -.015, .015, PAINT2, "zy"); it.part(h, "Stock", "SLIDING STOCK", [(0, .033, -.047)], bevel=.004)
    h = Hard(); mag(h, -.060, .100, 5); it.part(h, "Magazine", "CARBINE MAG", gadget=True)
    extras(it, (.036, .331), (.0675, .03), (.012, .215), .0185, .15); it.d.update(grip=[0, -.07, -.03], muzzle=[0, .036, .334], support=[0, .012, .215], action="", travel=0, eject=[.022, .036, .06]); it.done()
def Bullpup():
    it = gun("Bullpup", "BULLPUP RIFLE", mass=3.4, damage=27, recoil=[1.7, 3.8], rpm=680, auto=True, rounds=30, spread=.6, colors=["Green", "Black"])
    h = Hard(); prism(h, [(-.290, .052), (.160, .052), (.175, .030), (.160, -.010), (.060, -.014), (-.040, -.014), (-.090, -.026), (-.200, -.026), (-.240, -.082), (-.290, -.082)], -.021, .021, PAINT, "zy"); h.box((0, -.014, -.296), (.038, .132, .012), RUBBER, .004); grip_(h, .010, -.012, .029, .098, 18); guard(h, .026, .088, -.012, .032); rail(h, -.04, .14, .058); h.box((.0212, .026, -.140), (.003, .018, .060), STEEL, .001); it.part(h, "Body", "BULLPUP BODY", base=True, bevel=.005)
    h = Hard(); barrel(h, .030, .165, .360, .0090, .045); h.lathe([(.012, .165), (.021, .168), (.019, .250), (.012, .253)], PAINT2, 8, "z", (0, .030, 0), closed=True, twist=22.5); it.part(h, "Barrel", "BULLPUP BARREL", [(0, .050, .168), (0, .008, .168)])
    h = Hard(); mag(h, -.040, -.145, 5); it.part(h, "Magazine", "REAR MAG", gadget=True)
    extras(it, (.030, .361), (.066, .05), (-.016, .125), .0185, .16); it.d.update(grip=[0, -.058, -.006], muzzle=[0, .030, .364], support=[0, -.005, .125], action="", travel=0, eject=[.024, .026, -.14]); it.done()
def LMG():
    it = gun("LMG", "BELT MACHINE GUN", mass=6.5, damage=28, recoil=[1.6, 3.2], rpm=720, auto=True, rounds=100, spread=1.6, colors=["Black", "Green"])
    h = Hard(); h.box((0, .014, .050), (.048, .064, .260), PAINT, .006); h.box((0, .052, .040), (.046, .014, .170), DARK, .004); grip_(h, -.050, -.016, .030, .100, 18); guard(h, -.032, .034, -.016, .034); rail(h, -.03, .11, .062); h.rod((.024, .020, .02), (.046, .020, .02), .006, STEEL, seg=10); it.part(h, "Body", "MACHINE GUN BODY", base=True)
    h = Hard(); barrel(h, .028, .180, .580, .0110, .05, .0055); h.lathe([(.014, .185), (.022, .188), (.022, .360), (.014, .363)], PAINT2, 20, "z", (0, .028, 0), closed=True); vents(h, .028, .205, 6, .026, .0215); h.rod((0, .028, .30), (0, .078, .285), .004, DARK, seg=8); h.box((0, .080, .262), (.016, .012, .075), RUBBER, .004)
    [h.rod((s * .010, .010, .47), (s * .060, -.150, .490), .0055, DARK, seg=10) for s in (1, -1)]; [h.rod((s * .060, -.150, .490), (s * .064, -.160, .492), .009, RUBBER, seg=10) for s in (1, -1)]; it.part(h, "Barrel", "BARREL AND LEGS", [(.02, .030, .184), (-.02, .030, .184)])
    h = Hard(); polystock(h, -.082, .044, .21); it.part(h, "Stock", "HEAVY STOCK", [(0, .044, -.084)], bevel=.004)
    h = Hard(); h.box((-.066, -.050, .070), (.070, .096, .110), PAINT2, .006); h.box((-.066, .001, .070), (.074, .010, .114), DARK, .003)
    for k in range(7): a = k / 6; c = (-.052 + .034 * a, .006 + .040 * math.sin(a * 1.5), .070); h.rod((c[0], c[1], c[2] - .024), (c[0], c[1], c[2] + .020), .0045, GOLD, seg=8); h.rod((c[0], c[1], c[2] + .020), (c[0], c[1], c[2] + .032), .003, COPPER, r2=.001, seg=8)
    it.part(h, "Magazine", "AMMO BOX", gadget=True); it.d.update(grip=[0, -.065, -.066], muzzle=[0, .028, .583], support=[0, .0, .25], action="", travel=0, eject=[.03, .01, .06]); it.done()
def Minigun():
    it = gun("Minigun", "MINIGUN", mass=9, damage=14, recoil=[.9, 1.3], rpm=2000, auto=True, rounds=300, spread=2.4, heavy=True, colors=["Silver", "Yellow"])
    h = Hard(); h.lathe([(0, -.150), (.045, -.150), (.056, -.138), (.056, .080), (.066, .086), (.066, .120), (.030, .126), (0, .126)], PAINT, 30, "z"); [ring(h, .055, .059, -.11 + k * .05, .008, DARK, "z", 30, .001) for k in range(4)]; h.box((0, .075, -.02), (.026, .040, .140), DARK, .005); h.rod((0, .108, -.085), (0, .108, .045), .014, RUBBER, seg=16); [h.box((0, .088, z), (.016, .040, .014), DARK, .003) for z in (-.08, .04)]; grip_(h, -.135, -.040, .032, .110, 12); guard(h, -.118, -.060, -.052, .028); it.part(h, "Body", "MOTOR BODY", base=True)
    h = Hard(); [h.rod((.030 * math.cos(k * 1.0472), .030 * math.sin(k * 1.0472), .128), (.030 * math.cos(k * 1.0472), .030 * math.sin(k * 1.0472), .560), .0100, STEEL, seg=14) for k in range(6)]; [bore(h, .030 * math.sin(k * 1.0472), .560, .0062, .030 * math.cos(k * 1.0472)) for k in range(6)]; h.rod((0, 0, .128), (0, 0, .530), .012, DARK, seg=12); [ring(h, .012, .046, z, .014, DARK, "z", 30, .002) for z in (.20, .36, .51)]; it.part(h, "Barrel", "SIX BARRELS", [(.046, 0, .130), (-.046, 0, .130)])
    h = Hard(); h.box((-.115, -.060, .010), (.085, .130, .150), "Yellow", .006); h.box((-.115, .010, .010), (.090, .012, .156), DARK, .003); [h.box((-.076 + .004 * k, .012 + .008 * math.sin(k * .5), .010), (.007, .014, .050), GOLD, .002, (0, 0, k * 9)) for k in range(8)]; it.part(h, "Magazine", "AMMO DRUM BOX", gadget=True)
    it.d.update(grip=[0, -.095, -.146], muzzle=[0, .030, .563], support=[0, .108, -.01], action="Barrel", travel=0, eject=[.06, -.03, .05]); it.done()

# ---------------------------------------------------------------- long guns and launchers
def Marksman():
    it = gun("Marksman", "MARKSMAN RIFLE", mass=4.3, damage=52, recoil=[3.4, 7.5], rpm=260, rounds=15, spread=.15, colors=["Brown", "Black"])
    h = Hard(); h.box((0, .016, .050), (.036, .060, .220), PAINT, .006); grip_(h, -.030, -.012, .029, .100, 18); guard(h, -.012, .054, -.012, .034); rail(h, -.05, .15, .049); h.box((.0185, .026, .05), (.003, .016, .06), STEEL, .001); it.part(h, "Body", "MARKSMAN BODY", base=True)
    h = Hard(); barrel(h, .028, .158, .610, .0092, .060, .0052); h.lathe([(.012, .160), (.0215, .163), (.0205, .400), (.012, .403)], PAINT2, 8, "z", (0, .028, 0), closed=True, twist=22.5); vents(h, .028, .185, 7, .030, .0200); it.part(h, "Barrel", "PRECISION BARREL", [(.018, .028, .163), (-.018, .028, .163)])
    h = Hard(); polystock(h, -.060, .038, .235); h.box((0, .046, -.190), (.028, .016, .100), RUBBER, .005); it.part(h, "Stock", "CHEEK STOCK", [(0, .038, -.062)], bevel=.004)
    h = Hard(); mag(h, -.030, .100, 4, d=.062); it.part(h, "Magazine", "MARKSMAN MAG", gadget=True); h = Hard(); scope(h, .086, .045); it.part(h, "Scope", "LONG SCOPE", gadget=True)
    it.d.update(grip=[0, -.060, -.045], muzzle=[0, .028, .613], support=[0, .008, .28], action="", travel=0, eject=[.022, .028, .05]); it.done()
def Sniper():
    it = gun("Sniper", "BOLT SNIPER", mass=5.6, damage=98, recoil=[8, 15], rpm=60, rounds=5, spread=.05, pump=True, bolt=True, colors=["Green", "Black"])
    h = Hard(); prism(h, [(-.060, .026), (.300, .020), (.305, .004), (.120, -.012), (.050, -.022), (-.060, -.022)], -.020, .020, PAINT, "zy"); h.rod((0, .034, -.060), (0, .034, .170), .0165, DARK, seg=20); grip_(h, -.040, -.018, .029, .098, 18, PAINT2); guard(h, -.022, .044, -.022, .032); rail(h, .0, .14, .0535); h.box((0, -.032, .085), (.026, .030, .070), DARK, .003); it.part(h, "Body", "SNIPER BODY", base=True, bevel=.004)
    h = Hard(); barrel(h, .034, .170, .760, .0100, None, .0056); h.box((0, .034, .778), (.034, .026, .050), BLACK, .005); vents(h, .034, .766, 2, .022, .0168, (.003, .014, .010)); bore(h, .034, .803, .0058); it.part(h, "Barrel", "SNIPER BARREL", [(0, .046, .174)])
    h = Hard(); polystock(h, -.062, .032, .25); h.box((0, .044, -.190), (.030, .020, .110), RUBBER, .006); it.part(h, "Stock", "SNIPER STOCK", [(0, .032, -.064)], bevel=.004)
    h = Hard(); h.rod((0, .036, -.100), (0, .036, -.058), .0095, STEEL, seg=14); h.rod((.010, .036, -.080), (.052, .018, -.084), .0048, STEEL, seg=10); h.rod((.052, .018, -.084), (.062, .014, -.085), .0095, BLACK, seg=14); it.part(h, "Bolt", "BOLT HANDLE", gadget=True); h = Hard(); scope(h, .094, .070, .30, .0145); it.part(h, "Scope", "BIG SCOPE", gadget=True)
    it.d.update(grip=[0, -.062, -.054], muzzle=[0, .034, .806], support=[0, .0, .24], action="Bolt", travel=.060, eject=[.024, .036, .05]); it.done()
def Lever():
    it = gun("Lever", "LEVER RIFLE", mass=3.2, damage=50, recoil=[4.5, 9], rpm=120, rounds=8, spread=.4, pump=True, bolt=True, colors=["Gold", "Brown"])
    h = Hard(); h.box((0, .012, .035), (.030, .066, .190), PAINT, .005); h.box((.0155, .026, .050), (.003, .022, .050), DARK, .001); h.box((0, .050, -.052), (.007, .022, .012), STEEL, .002, (-25, 0, 0)); [h.tube([(s * .0158, .004 + .010 * math.sin(t), .03 + .006 * t) for t in np.linspace(-8, 8, 30)], .0011, STEEL, seg=4) for s in (1, -1)]; h.rod((0, -.022, .02), (0, -.040, .026), .0025, STEEL, seg=8); it.part(h, "Body", "LEVER BODY", base=True)
    h = Hard(); h.rod((0, .030, .130), (0, .030, .600), .0098, STEEL, seg=8); bore(h, .030, .600, .0058); h.rod((0, .006, .130), (0, .006, .560), .0085, DARK, seg=14); h.box((0, .010, .215), (.036, .034, .170), PAINT2, .009); [h.box((0, .020, z), (.026, .044, .012), PAINT, .004) for z in (.305, .545)]; h.box((0, .045, .588), (.004, .012, .010), GOLD, .001); it.part(h, "Barrel", "LONG BARREL", [(.014, .030, .134), (-.014, .030, .134)])
    h = Hard(); woodstock(h, -.060, .036, .30); it.part(h, "Stock", "WOOD STOCK", [(0, .036, -.064)], bevel=.007)
    h = Hard(); h.tube([(0, -.020, .050), (0, -.050, .044), (0, -.056, .016), (0, -.030, -.004), (0, -.034, -.016), (0, -.070, -.046), (0, -.098, -.096), (0, -.088, -.116), (0, -.062, -.104), (0, -.030, -.040)], .0042, STEEL, seg=8, flat=1.8); it.part(h, "Loop", "LEVER LOOP", gadget=True)
    it.d.update(grip=[0, -.030, -.105], muzzle=[0, .030, .603], support=[0, .0, .21], action="Loop", travel=.030, eject=[.02, .046, .05]); it.done()
def DrumShotgun():
    it = gun("DrumShotgun", "DRUM SHOTGUN", mass=4.8, damage=11, recoil=[6, 10], rpm=300, auto=True, rounds=20, pellets=8, spread=4.4, colors=["Black", "Red"])
    h = Hard(); h.box((0, .018, .040), (.046, .066, .250), PAINT, .007); grip_(h, -.046, -.014, .031, .102, 18); guard(h, -.028, .038, -.014, .034); rail(h, -.06, .15, .054); h.box((.0235, .026, .05), (.003, .024, .07), STEEL, .001); it.part(h, "Body", "DRUM SHOTGUN BODY", base=True)
    h = Hard(); barrel(h, .030, .164, .470, .0135, .050, .0100); h.box((0, .020, .245), (.048, .056, .150), PAINT2, .010); vents(h, .030, .195, 4, .032, .0242, (.003, .014, .018)); it.part(h, "Barrel", "WIDE BARREL", [(.022, .030, .170), (-.022, .030, .170)])
    h = Hard(); polystock(h, -.084, .044, .20); it.part(h, "Stock", "SHOTGUN STOCK", [(0, .044, -.086)], bevel=.004); h = Hard(); drum(h, -.086, .100, .068, .062); h.box((0, -.022, .100), (.028, .030, .050), DARK, .003); it.part(h, "Magazine", "SHELL DRUM", gadget=True)
    it.d.update(grip=[0, -.062, -.060], muzzle=[0, .030, .473], support=[0, -.008, .25], action="", travel=0, eject=[.03, .030, .05]); it.done()
def GrenadeLauncher():
    it = gun("GrenadeLauncher", "GRENADE LAUNCHER", mass=4.4, damage=70, recoil=[6, 11], rpm=110, rounds=6, spread=.4, fire="grenade", colors=["Green", "Black"])
    h = Hard(); h.box((0, .050, .060), (.020, .018, .240), PAINT, .004); h.box((0, .010, -.045), (.040, .090, .030), PAINT, .006); grip_(h, -.052, -.030, .031, .100, 16); guard(h, -.034, .026, -.034, .030); rail(h, -.04, .15, .061); it.part(h, "Body", "LAUNCHER BODY", base=True)
    h = Hard(); h.rod((0, .004, -.026), (0, .004, .100), .050, DARK, seg=36)
    for k in range(6): a = k * math.pi / 3; c = (.031 * math.cos(a), .004 + .031 * math.sin(a)); h.rod((c[0], c[1], .100), (c[0], c[1], .1006), .0135, VOID, bevel=0); h.rod((c[0], c[1], .1006), (c[0], c[1], .104), .0110, GOLD, r2=.006, seg=14)
    it.part(h, "Cylinder", "SIX SHOT DRUM", gadget=True)
    h = Hard(); h.rod((0, .035, .108), (0, .035, .330), .0215, STEEL, seg=26); ring(h, .0200, .0260, .305, .025, BLACK, "z", 26, .002, (0, .035, 0)); bore(h, .035, .3305, .0180); h.box((0, .004, .135), (.034, .050, .040), PAINT, .006); grip_(h, .190, .016, .028, .085, 4); it.part(h, "Barrel", "FAT BARREL", [(0, .052, .112), (.018, .020, .116)])
    h = Hard(); polystock(h, -.060, .044, .20); it.part(h, "Stock", "LAUNCHER STOCK", [(0, .044, -.062)], bevel=.004); it.d.update(grip=[0, -.078, -.066], muzzle=[0, .035, .335], support=[0, -.025, .188], action="Cylinder", travel=0); it.done()

# ---------------------------------------------------------------- hero weapons: our own designs
W3 = lambda *n: [[n[k], n[k + 1]] for k in range(len(n) - 1)]
def WebBlaster():
    it = gun("WebBlaster", "WEB BLASTER", mass=.8, damage=6, recoil=[.6, 1.2], rpm=200, rounds=99, spread=0, fire="web", colors=["Red", "Blue"])
    h = Hard(); h.box((0, .014, .030), (.036, .030, .150), PAINT, .010); grip_(h, .0, -.002, .028, .095, 15, PAINT2); guard(h, .014, .068, -.002, .028); [h.tube([(s * .0185, .014 + .011 * math.sin(t), .03 + .009 * t) for t in np.linspace(-6, 6, 24)], .0012, STEEL, seg=4) for s in (1, -1)]; it.part(h, "Body", "WEB BODY", base=True)
    h = Hard(); h.lathe([(.006, .104), (.018, .106), (.020, .130), (.011, .165), (.006, .165)], STEEL, 20, "z", (0, .014, 0), closed=True); [h.rod((.017 * math.cos(a), .014 + .017 * math.sin(a), .125), (.024 * math.cos(a), .014 + .024 * math.sin(a), .172), .0026, DARK, r2=.001, seg=8) for a in np.linspace(0, 6.283, 7)[:-1]]; it.part(h, "Nozzle", "WEB NOZZLE", [(0, .032, .108)])
    h = Hard(); [h.rod((s * .010, .038, -.020), (s * .010, .038, .060), .0085, GLASS, seg=16) for s in (1, -1)]; [h.rod((s * .010, .038, -.014), (s * .010, .038, .054), .0060, "Card", seg=12) for s in (1, -1)]; h.box((0, .036, .020), (.040, .008, .012), DARK, .002); it.part(h, "Tanks", "WEB FLUID", gadget=True, terminal=(0, .048, .02)); it.part(button(Hard(), (0, .029, -.030), "y"), "Button", "BUTTON", gadget=True, terminal=(0, .042, -.030))
    it.d.update(wires=[["Button", "Tanks"]], grip=[0, -.045, -.010], muzzle=[0, .014, .175], support=[0, -.045, 0], action="", travel=0); it.done()
def Claws():
    """Worn on the fist: y points out of the knuckles, z runs along the bar you hold, and the plate lies on the back of the hand (-x)."""
    it = Item("Claws", "STEEL CLAWS", kind="blade", mass=.9, damage=52, edge=True, colors=["Yellow", "Blue"]); items.COL["Yellow"] = (.75, .50, .03)
    h = Hard(); h.rod((0, 0, -.052), (0, 0, .052), .0105, RUBBER, seg=16); [h.tube([(0, 0, s * .050), (-.014, .004, s * .056), (-.040, -.004, s * .054), (-.056, -.014, s * .040)], .0065, DARK, seg=10) for s in (1, -1)]; h.box((-.0585, -.030, 0), (.008, .078, .084), PAINT, .004); h.box((-.0635, -.030, 0), (.004, .050, .056), DARK, .0015); it.part(h, "Grip", "KNUCKLE GRIP", base=True)
    h = Hard()
    for z in (-.0235, 0, .0235):
        k = len(h.v); blade(h, [(-.012, -.049, -.066), (.060, -.047, -.067), (.14, -.040, -.062), (.21, -.030, -.050), (.265, -.018, -.033), (.300, -.008, -.014), (.314, -.0035, -.0045)], .0052)
        for i in range(k, len(h.v)): h.v[i] = (h.v[i][0], h.v[i][1], h.v[i][2] + z)
    it.part(h, "Blade", "THREE BLADES", [(-.058, .010, .0235), (-.058, .010, 0), (-.058, .010, -.0235)], hot=True, smooth=25)
    h = Hard(); [h.box((-.0575, .002, z), (.0245, .030, .0115), PAINT2, .003) for z in (-.0235, 0, .0235)]; h.box((-.0665, -.006, 0), (.005, .014, .076), STEEL, .0015); [bolt(h, (-.0690, -.006, z), "x") for z in (-.030, -.012, .012, .030)]; it.part(h, "Guard", "CLAW PLATE", [(-.068, -.002, .034)]); it.d.update(grip=[0, 0, 0], edgeAt=[-.040, .14, 0], tip=[-.004, .314, 0]); it.done()
def Spear():
    it = Item("Spear", "JUNGLE SPEAR", kind="spear", mass=2.0, damage=64, edge=True, colors=["Purple", "Black"])
    h = Hard(); h.rod((0, -.60, 0), (0, .52, 0), .0125, BLACK, seg=14); [ring(h, .012, .0155, y, .016, PAINT, "y", 16, .001) for y in (-.55, -.30, -.10, .12, .34, .48)]; [h.tube([(.0135 * math.cos(t), -.09 + .2 * t / 50, .0135 * math.sin(t)) for t in np.linspace(0, 50, 140)], .0022, LEATHER, seg=4)]; it.part(h, "Handle", "LONG SHAFT", base=True)
    h = Hard(); o = [(.0, .84), (.022, .74), (.030, .65), (.018, .575), (.034, .545), (.012, .535), (-.012, .535), (-.034, .545), (-.018, .575), (-.030, .65), (-.022, .74)]; n = len(o); V = [(x, y, 0) for x, y in o] + [(0, .66, .008), (0, .66, -.008)]; h.put(V, [[i, n, (i + 1) % n] for i in range(n)] + [[(i + 1) % n, n + 1, i] for i in range(n)], STEEL); h.rod((0, .50, 0), (0, .60, 0), .0155, STEEL, r2=.008, seg=14); it.part(h, "Blade", "SPEAR POINT", [(.014, .515, 0), (-.014, .515, 0)], hot=True, smooth=20)
    h = Hard(); h.rod((0, -.60, 0), (0, -.72, 0), .0145, STEEL, r2=.002, seg=12); ring(h, .0125, .020, -.615, .030, PAINT, "y", 18, .002); it.part(h, "Spike", "END SPIKE", [(.016, -.59, 0)]); h = Hard(); ring(h, .0125, .019, .445, .024, DARK, "y", 18, .002); [h.rod((.019 * math.cos(a), .457, .019 * math.sin(a)), (.023 * math.cos(a), .457, .023 * math.sin(a)), .006, "GemPurple", seg=10) for a in np.linspace(0, 6.283, 7)[:-1]]; it.part(h, "Collar", "ENERGY RING", gadget=True)
    it.d.update(grip=[0, -.02, 0], edgeAt=[.026, .66, 0], tip=[0, .84, 0], muzzle=[0, .84, 0]); it.done()
def Bow():
    it = Item("Bow", "HERO BOW", kind="bow", mass=1.3, damage=46, rounds=99, rpm=80, colors=["Black", "Purple"])
    h = Hard(); h.box((0, 0, 0), (.028, .130, .034), RUBBER, .010); h.box((0, .092, .006), (.026, .070, .040), PAINT, .008); h.box((0, -.092, .006), (.026, .070, .040), PAINT, .008); h.box((.016, .068, .004), (.018, .008, .020), DARK, .002); it.part(h, "Handle", "BOW GRIP", base=True)
    for s, nm in ((1, "LimbTop"), (-1, "LimbLow")):
        h = Hard(); P = [(0, s * (.115 + .45 * t), .012 + .050 * math.sin(t * 2.6) - .175 * t ** 2) for t in np.linspace(0, 1, 16)]; h.tube(P, [.0125 - .0065 * t for t in np.linspace(0, 1, 16)], PAINT2, seg=10, flat=1.5); h.rod((-.012, s * .552, -.150), (.012, s * .552, -.150), .011, STEEL, seg=16); h.box((0, s * .130, .014), (.030, .034, .034), DARK, .004); bolt(h, (0, s * .130, .031), "z", .007); it.part(h, nm, "TOP LIMB" if s > 0 else "BOTTOM LIMB", [(.013, s * .118, .01), (-.013, s * .118, .01)])
    h = Hard(); h.box((.030, .0, .010), (.010, .150, .028), DARK, .004); [h.rod((.037, -.055 + k * .022, -.045), (.037, -.055 + k * .022, .085), .0026, STEEL, seg=6) for k in range(6)]; [h.rod((.037, -.055 + k * .022, .085), (.037, -.055 + k * .022, .104), .0050, GLOW, r2=.0008, seg=8) for k in range(6)]; it.part(h, "Quiver", "ARROW RACK", gadget=True)
    it.d.update(grip=[0, 0, 0], muzzle=[0, .075, .02], support=[0, .075, -.150], tip=[0, .552, -.150]); it.done()
def Gauntlet():
    it = gun("Gauntlet", "GEM GAUNTLET", mass=2.6, damage=40, recoil=[5, 8], rpm=70, rounds=99, spread=0, fire="shock", colors=["Gold", "Gold"])
    h = Hard(); h.rod((0, -.050, 0), (0, .030, 0), .0120, DARK, seg=12); h.lathe([(.050, -.190), (.060, -.185), (.048, -.070), (.042, -.070), (.053, -.182)], PAINT, 30, "z", (0, 0, 0), closed=True); [ring(h, .047, .063 - k * .004, -.180 + k * .040, .010, PAINT, "z", 30, .002) for k in range(3)]; h.box((0, .050, -.020), (.096, .016, .110), PAINT, .007); [h.box((s * .050, .020, -.030), (.012, .060, .100), PAINT, .005) for s in (1, -1)]; it.part(h, "Cuff", "GAUNTLET CUFF", base=True)
    h = Hard()
    for k in range(4):
        x = -.036 + k * .024; h.box((x, .052, .050), (.021, .018, .034), PAINT2, .005); h.box((x, .036, .078), (.020, .030, .022), PAINT2, .005, (28, 0, 0)); h.box((x, .004, .086), (.019, .034, .016), PAINT2, .004)
    h.box((0, .050, .030), (.102, .020, .010), PAINT2, .003); it.part(h, "Knuckles", "FINGER PLATES", [(.03, .060, .034), (-.03, .060, .034)])
    h = Hard(); [gem(h, (-.036 + k * .024, .060, .050), .0085, m) for k, m in enumerate(("GemPurple", "GemBlue", "GemRed", "GemOrange"))]; gem(h, (.052, .050, .0), .0085, "GemGreen"); it.part(h, "Stones", "FIVE POWER STONES", gadget=True, terminal=(0, .066, .05)); h = Hard(); ring(h, .012, .022, .0, .006, DARK, "y", 24, .002, (0, .056, -.022)); gem(h, (0, .058, -.022), .0150, "GemGold"); it.part(h, "Heart", "BIG STONE", gadget=True, terminal=(0, .068, -.022))
    it.d.update(wires=[["Heart", "Stones"]], grip=[0, -.010, 0], muzzle=[0, .020, .11], support=[0, 0, -.12], action="", travel=0); it.done()
def Scepter():
    it = gun("Scepter", "STAR SCEPTER", mass=2.2, damage=36, recoil=[2, 4], rpm=190, rounds=99, spread=.2, fire="energy", colors=["Gold", "Silver"])
    h = Hard(); h.rod((0, 0, -.340), (0, 0, .300), .0130, PAINT, seg=14); h.rod((0, 0, -.060), (0, 0, .060), .0155, LEATHER, seg=14); [ring(h, .012, .0185, z, .012, PAINT, "z", 18, .002) for z in (-.33, -.20, -.075, .065, .18, .28)]; h.rod((0, 0, -.340), (0, 0, -.400), .016, PAINT2, r2=.002, seg=12); it.part(h, "Rod", "GOLD ROD", base=True)
    h = Hard()
    for s, r in ((1, .070), (-1, .040)): h.tube([(0, s * (.012 + r * math.sin(t)), .300 + .190 * (t / 2.6) * (1 if s > 0 else .72)) for t in np.linspace(0, 2.6, 18)], [.0095 * (1 - .85 * t) for t in np.linspace(0, 1, 18)], PAINT2, seg=8, flat=1.6)
    h.rod((0, 0, .296), (0, 0, .330), .021, PAINT, r2=.014, seg=16); it.part(h, "Blade", "CURVED HEAD", [(.014, 0, .300), (-.014, 0, .300)], hot=True)
    h = Hard(); h.lathe([(0, -.028), (.015, -.018), (.021, 0), (.015, .018), (0, .028)], "GemBlue", 14, "z", (0, .018, .372)); it.part(h, "Orb", "POWER ORB", gadget=True, terminal=(0, .040, .372)); it.part(battery(Hard(), (0, .018, .120), (0, 0, 1)), "Battery", "BATTERY", gadget=True, terminal=(0, .030, .140))
    it.d.update(wires=[["Battery", "Orb"]], grip=[0, 0, 0], muzzle=[0, .020, .42], support=[0, 0, -.22], action="", travel=0); it.done()
def StarBlaster():
    it = gun("StarBlaster", "STAR BLASTER", mass=1.1, damage=24, recoil=[1.6, 3.4], rpm=330, rounds=99, spread=.6, fire="energy", colors=["Silver", "Red"])
    h = Hard(); prism(h, [(-.055, .040), (.090, .046), (.110, .020), (.090, -.010), (-.010, -.014), (-.055, .010)], -.018, .018, PAINT, "zy"); grip_(h, .0, -.008, .030, .100, 20, LEATHER); guard(h, .014, .070, -.010, .030); [h.box((0, .050, -.04 + k * .018), (.010, .018, .008), PAINT2, .002, (-20, 0, 0)) for k in range(5)]; it.part(h, "Body", "BLASTER BODY", base=True, bevel=.005)
    h = Hard()
    for y in (.030, .006): h.rod((0, y, .098), (0, y, .215), .0085, STEEL, seg=16); ring(h, .0080, .0130, .200, .016, PAINT2, "z", 18, .002, (0, y, 0)); h.rod((0, y, .216), (0, y, .2166), .0060, GLOW, bevel=0)
    h.box((0, .018, .150), (.012, .036, .018), DARK, .003); it.part(h, "Barrel", "DOUBLE BARREL", [(0, .040, .106), (0, -.004, .106)])
    h = Hard(); h.rod((-.021, .020, .030), (.021, .020, .030), .014, GLOW, seg=20); [ring(h, .012, .018, s * .019 - .002, .004, DARK, "x", 20, .001, (0, .020, .030)) for s in (1, -1)]; it.part(h, "Cell", "ENERGY CELL", gadget=True, terminal=(.022, .020, .030)); it.part(button(Hard(), (0, .046, .066), "y"), "Button", "BUTTON", gadget=True, terminal=(0, .058, .066))
    it.d.update(wires=[["Cell", "Button"]], grip=[0, -.050, -.018], muzzle=[0, .018, .22], support=[0, -.05, 0], action="", travel=0); it.done()
def TitanSword():
    it = Item("TitanSword", "TITAN SWORD", kind="blade", mass=4.2, damage=92, edge=True, colors=["Gold", "Black"])
    h = Hard(); h.rod((0, -.17, 0), (0, .17, 0), .0165, LEATHER, seg=16); [ring(h, .015, .0200, y, .012, PAINT, "y", 18, .002) for y in (-.165, -.06, .05, .155)]; it.part(h, "Grip", "CENTER GRIP", base=True)
    for s, nm in ((1, "Blade"), (-1, "BladeLow")):
        h = Hard(); P = [(.170, .030, -.026), (.24, .050, -.030), (.34, .046, -.022), (.44, .052, -.020), (.56, .040, -.014), (.64, .016, -.004), (.665, .002, .0)]; P = P if s > 0 else [(-y, e, b) for y, e, b in P][::-1]; blade(h, P, .0095); h.box((.008, s * .34, 0), (.014, .22, .0125), PAINT2, .003); it.part(h, nm, "UPPER BLADE" if s > 0 else "LOWER BLADE", [(.014, s * .172, .005), (-.014, s * .172, -.005)], hot=True, smooth=25)
    h = Hard(); [h.box((0, s * .165, 0), (.100, .022, .034), PAINT, .006) for s in (1, -1)]; [h.rod((.046, s * .165, 0), (.066, s * .178, 0), .010, PAINT, r2=.002, seg=10) for s in (1, -1)]; it.part(h, "Guard", "TWIN GUARDS", [(.03, .152, .012), (.03, -.152, .012)]); it.d.update(grip=[0, 0, 0], edgeAt=[.048, .42, 0], tip=[0, .665, 0]); it.done()
def ShockBaton():
    it = Item("ShockBaton", "SHOCK BATON", kind="club", mass=.9, damage=36, power="shock", colors=["Black", "Blue"])
    h = Hard(); h.rod((0, -.14, 0), (0, .03, 0), .0165, RUBBER, seg=16); [ring(h, .016, .0185, -.12 + k * .016, .006, BLACK, "y", 16, .001) for k in range(8)]; h.rod((0, -.155, 0), (0, -.14, 0), .019, PAINT2, seg=16); it.part(h, "Grip", "BATON GRIP", base=True)
    h = Hard(); h.rod((0, .03, 0), (0, .36, 0), .0120, PAINT, seg=16); [h.tube([(.0135 * math.cos(t + q), .06 + .27 * t / 30, .0135 * math.sin(t + q)) for t in np.linspace(0, 30, 120)], .0018, GLOW, seg=4) for q in (0, 3.1416)]; h.lathe([(0, 0), (.015, 0), (.018, .010), (.012, .026), (0, .030)], STEEL, 18, "y", (0, .355, 0)); it.part(h, "Shaft", "SHOCK ROD", [(.014, .034, 0), (-.014, .034, 0)])
    it.part(battery(Hard(), (0, -.060, .024), (0, 1, 0)), "Battery", "BATTERY", gadget=True, terminal=(0, -.03, .03)); it.part(coil(Hard(), (0, .295, .020), (0, 1, 0), .012, .030), "Coil", "SHOCK COIL", gadget=True, terminal=(0, .298, .032)); it.d.update(wires=[["Battery", "Coil"]], grip=[0, -.055, 0], muzzle=[0, .385, 0]); it.done()
def OrbBomb():
    it = Item("OrbBomb", "GOBLIN ORB BOMB", kind="bomb", mass=.6, damage=90, colors=["Orange", "Black"])
    h = Hard(); n = 10
    h.lathe([(0, -.046), (.030, -.040), (.046, -.022), (.052, 0), (.046, .022), (.030, .040), (0, .046)], DARK, 30); h.rod((0, .040, 0), (0, .050, 0), .018, STEEL, seg=18); it.part(h, "Core", "BOMB CORE", base=True, smooth=60)
    for s, nm in ((1, "ShellR"), (-1, "ShellL")):
        h = Hard(); [h.tube([(1.0 * .0555 * math.cos(u) * math.cos(a), .0520 * math.sin(u), .0555 * math.cos(u) * math.sin(a)) for u in np.linspace(-1.1, 1.1, 14)], [.0035 + .0085 * math.cos(u) for u in np.linspace(-1.1, 1.1, 14)], PAINT, seg=8) for a in [(-.5 + k) * .36 + (0 if s > 0 else math.pi) for k in range(-3, 5)]]; it.part(h, nm, "RIGHT SHELL" if s > 0 else "LEFT SHELL", [(s * .030, .048, 0)], smooth=60)
    h = button(Hard(), (0, .050, 0), "y"); h.rod((0, .054, 0), (.018, .076, 0), .004, DARK, seg=8); h.rod((.018, .076, 0), (.022, .082, 0), .006, "GemRed", seg=10); it.part(h, "Fuse", "FUSE BUTTON", gadget=True); it.d.update(grip=[0, 0, 0], muzzle=[0, .08, 0], radius=1.6); it.done()

ALL2 = [Revolver, HandCannon, MachinePistol, SawedOff, PDW, DrumGun, Carbine, Bullpup, LMG, Minigun, Marksman, Sniper, Lever, DrumShotgun, GrenadeLauncher, WebBlaster, Claws, Spear, Bow, Gauntlet, Scepter, StarBlaster, TitanSword, ShockBaton, OrbBomb]
items.COL["Yellow"] = (.75, .50, .03)
LOOK.update({"Yellow": (.75, .5, .03, 0, .5), "Card": (.75, .73, .68, 0, .7), "GemRed": (1, .03, .02, 0, .1), "GemOrange": (1, .3, .02, 0, .1), "GemGold": (1, .7, .05, 0, .1), "GemGreen": (.05, .9, .1, 0, .1), "GemBlue": (.05, .3, 1, 0, .1), "GemPurple": (.45, .05, 1, 0, .1)})
def shot(name, kind, colors):
    """One quick picture with the plain renderer, so all of them can be checked at once."""
    from mathutils import Vector
    look(colors); sc = bpy.context.scene; obs = [o for o in bpy.data.objects if o.type == "MESH"]; side = kind in ("gun",); P = np.concatenate([np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices]) for o in obs]); c = (P.min(0) + P.max(0)) / 2; r = np.linalg.norm(P - c, axis=1).max()
    d = Vector(conv(A(*((-2.2, .7, .9) if side else (1.2, .4, 1.9))))).normalized(); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); cam.data.type = "ORTHO"; cam.data.ortho_scale = r * 2.02; cam.location = Vector(c) + d * r * 5; cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler(); sc.camera = cam
    for v, e, s in (((2, 2.5, 2.5), 32, 1.2), ((-2.5, 1, 1.5), 22, 1.5), ((0, 2, -3), 30, 1)):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA")); l.data.energy = e * r * r * 9; l.data.size = s * r * 2; sc.collection.objects.link(l); l.location = Vector(c) + Vector(conv(A(*v))) * r * 1.3; l.rotation_euler = (Vector(c) - l.location).to_track_quat("-Z", "Y").to_euler()
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.10, .11, .13, 1); sc.world = w; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("IRON_SAMPLES", "6")); sc.cycles.max_bounces = 2; sc.cycles.use_denoising = True
    k = int(os.environ.get("IRON_PX", "360")); sc.render.resolution_x = sc.render.resolution_y = k; sc.render.filepath = os.path.normpath(os.path.join(HERE, "..", "Shots", "item_" + name + ".png")); bpy.ops.render.render(write_still=True)
if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; bad = []
    for f in ALL2:
        if want and f.__name__ not in want: continue
        try:
            reset(); items.gunmode(f.__name__, globals()); f(); it = json.load(open(os.path.join(INFO, f.__name__ + ".json"))); print("MADE", f.__name__, len(it["parts"]), sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"))
            if not os.environ.get("IRON_NOPIC"): shot(f.__name__, it["kind"], it["colors"])
        except Exception as e: import traceback; traceback.print_exc(); bad.append(f.__name__)
    print("BROKEN", bad)
