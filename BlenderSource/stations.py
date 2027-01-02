"""The workshop: room, benches, machines, tools, range, and the player's own gorilla body and hands.
blender -b --python stations.py -- [room|tools|player ...]     every object sits at its own origin; Unity places them."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from items import *

WALL, FLOOR, CYAN, YELLOW, GREEN, SCREEN, LIGHT, BRICK, EMBER, CARD, RED = "Wall Concrete Cyan Yellow Green Screen LightStrip Brick Ember Card Red".split()
def B(h, n, **k): return h.build(n, **k)
def stripes(h, x0, x1, y, z, w=.10, face="up"):
    """yellow and black hazard tape"""
    n = max(1, round((x1 - x0) / .16)); s = (x1 - x0) / n
    for k in range(n):
        for m, q in ((YELLOW, 0), (BLACK, .5)):
            a = x0 + s * (k + q); b = a + s * .5; o = w * .5
            P = [(a, y, z), (b, y, z), (min(b + o, x1), y, z + w), (min(a + o, x1), y, z + w)] if face == "up" else [(a, y, z), (b, y, z), (min(b + o, x1), y + w, z), (min(a + o, x1), y + w, z)]
            h.put(P, [[0, 3, 2, 1] if face == "up" else [0, 1, 2, 3], [0, 1, 2, 3] if face == "up" else [0, 3, 2, 1]], m)
def panel(name, w, t, seed):
    """One riveted white wall panel, 2 m wide and 3.2 m high, facing +z."""
    r = np.random.RandomState(seed); h = Hard(); h.box((0, 1.6, -.06), (w, 3.2, .10), DARK, 0)
    for y0, y1, n in ((.16, 1.06, 2), (1.10, 2.16, 1), (2.20, 3.02, 2)):
        for k in range(n):
            a = -w / 2 + w / n * k; c = .90 + .1 * r.rand(); h.box((a + w / n / 2, (y0 + y1) / 2, 0), (w / n - .03, y1 - y0, .045), WALL, .010, color=(c, c, c))
            for u in (-1, 1):
                for v in (-1, 0, 1): bolt(h, (a + w / n / 2 + u * (w / n / 2 - .06), (y0 + y1) / 2 + v * ((y1 - y0) / 2 - .05), .021), "z", .012, STEEL, .008)
    h.box((0, .08, .012), (w, .15, .05), DARK, .006); h.box((0, 1.08, .016), (w, .022, .018), CYAN, .004); h.box((0, 3.10, .02), (w, .12, .07), DARK, .010); return B(h, name)
def room():
    panel("WallA", 2, .1, 1); panel("WallB", 2, .1, 2)
    h = Hard(); h.box((0, -.05, 0), (2, .10, 2), FLOOR, 0, color=(.92, .92, .92)); [h.box((x, .0005, z), (.012 if x else 2, .002, 2 if x else .012), BLACK, 0) for x, z in ((.994, 0), (0, .994))]; B(h, "Floor")
    h = Hard(); h.box((0, .05, 0), (2, .08, 2), BLACK, 0); [h.box((x, -.04, 0), (.10, .14, 2), DARK, .01) for x in (-.95, .95)]; h.box((0, -.015, 0), (.30, .05, 1.7), DARK, .012); h.box((0, -.045, 0), (.20, .02, 1.55), LIGHT, .006); B(h, "Ceiling")
    h = Hard(); h.box((0, 1.6, 0), (.22, 3.2, .22), DARK, .02); [h.box((s * .112, 1.6, 0), (.008, 2.7, .035), CYAN, .002) for s in (1, -1)]; [h.box((0, 1.6, s * .112), (.035, 2.7, .008), CYAN, .002) for s in (1, -1)]; B(h, "Pillar")
    h = Hard(); stripes(h, -1, 1, .003, -.05, .10); B(h, "Tape")
    # round build platform with glowing rings
    h = Hard(); h.lathe([(0, .0), (.86, .0), (.86, .05), (.82, .07), (.80, .07), (.80, .085), (.0, .085)], DARK, 56); ring(h, .74, .775, .078, .014, CYAN, "y", 56, .004); ring(h, .42, .44, .080, .009, CYAN, "y", 48, .003); ring(h, .80, .862, .046, .012, STEEL, "y", 56, .003)
    for k in range(8): a = k * math.pi / 4; h.box((.60 * math.cos(a), .087, .60 * math.sin(a)), (.24, .006, .035), STEEL, .002, (0, -math.degrees(a), 0))
    for k in range(6): a = k * math.pi / 3 + .3; h.rod((.30 * math.cos(a), .084, .30 * math.sin(a)), (.30 * math.cos(a), .095, .30 * math.sin(a)), .028, CYAN, seg=18)
    B(h, "Platform")
    h = Hard(); h.box((0, .03, 0), (.42, .06, .30), DARK, .012); h.box((0, .36, .02), (.16, .62, .12), DARK, .015); h.box((0, .70, 0), (.80, .07, .34), DARK, .014, (22, 0, 0)); h.box((0, .738, -.006), (.76, .012, .30), STEEL, .004, (22, 0, 0)); h.box((0, .655, -.17), (.72, .018, .012), CYAN, .003, (22, 0, 0)); B(h, "Console")
    for n, m in (("ButtonYellow", YELLOW), ("ButtonRed", RED), ("ButtonGreen", GREEN), ("ButtonCyan", CYAN)):
        h = Hard(); h.lathe([(0, 0), (.050, 0), (.050, .012), (.044, .018), (0, .018)], DARK, 28); B(h, n + "Base") if n == "ButtonYellow" else None
        h = Hard(); h.lathe([(0, .012), (.038, .012), (.038, .030), (.032, .038), (0, .040)], m, 28); B(h, n)
    h = Hard(); h.box((0, .0, 0), (1.20, .76, .05), DARK, .012); h.box((0, 0, .024), (1.12, .68, .012), SCREEN, .003); [h.box((0, s * .365, .027), (1.14, .010, .010), CYAN, .002) for s in (1, -1)]; [bolt(h, (x * .575, y * .355, .025), "z", .010) for x in (1, -1) for y in (1, -1)]; B(h, "Board")
    h = Hard(); [h.rod((x, 0, 0), (x, 1.9, 0), .022, DARK) for x in (-.45, .45)]; [h.box((x, .015, 0), (.10, .03, .46), DARK, .008) for x in (-.45, .45)]; B(h, "BoardStand")
    # shelf: four levels, a strip for the names under every space
    h = Hard()
    for x in (-1.08, 1.08):
        for z in (.02, .40): h.box((x, .85, z), (.05, 1.70, .05), DARK, .006); [h.box((x, .15 + k * .12, z + (.026 if z > .2 else -.026)), (.016, .03, .004), BLACK, .001) for k in range(12)]
        h.box((x, .85, .21), (.014, 1.5, .33), DARK, .004)
    for y in (.30, .78, 1.26): h.box((0, y, .21), (2.14, .035, .42), WOOD, .006); h.box((0, y - .005, .425), (2.14, .075, .016), DARK, .004)
    h.box((0, 1.68, .21), (2.20, .03, .44), DARK, .006); h.box((0, 1.655, .36), (1.9, .012, .03), LIGHT, .003); h.box((0, .95, .0), (2.14, 1.45, .012), STEEL, .002, color=(.6, .62, .65)); B(h, "Shelf")
    # anvil on a stump
    h = Hard(); rs = np.random.RandomState(5); h.lathe([(0, 0), (.235, 0), (.24, .05), (.215, .20), (.21, .36), (.20, .385), (0, .39)], WOOD, 26); [ring(h, .214 + .004 * (y < .2), .232 + .004 * (y < .2), y, .035, DARK, "y", 30, .003) for y in (.06, .29)]
    prof = [(-.15, .39), (.15, .39), (.145, .425), (.085, .455), (.070, .50), (.085, .535), (.16, .555), (.17, .575), (.17, .635), (-.17, .635), (-.17, .575), (-.085, .535), (-.07, .50), (-.085, .455), (-.145, .425)]
    prism(h, prof, -.065, .065, DARK); h.box((.0, .640, 0), (.345, .012, .134), STEEL, .004); h.rod((-.165, .607, 0), (-.36, .622, 0), .046, STEEL, r2=.006, seg=20); h.rod((.135, .638, .03), (.135, .648, .03), .012, "Void", seg=12); B(h, "Anvil", bevel=.004)
    # a small stump beside the anvil: the smith's hammer stands on it, head down
    h = Hard(); h.lathe([(0, 0), (.125, 0), (.128, .04), (.112, .20), (.110, .47), (.104, .485), (0, .49)], WOOD, 22); [ring(h, .111, .125, y, .028, DARK, "y", 26, .002) for y in (.07, .40)]; h.box((0, .492, 0), (.16, .010, .16), DARK, .003); B(h, "HammerStump")
    # forge
    h = Hard(); brick = lambda c, s, q: h.box(c, s, BRICK, .006, color=(.75 + .3 * q, .7 + .25 * q, .7 + .25 * q))
    for y in range(7):
        for k in range(4):
            x = -.36 + .24 * k + (.06 if y % 2 else -.0)
            brick((min(x, .40), .045 + y * .088, .30), (.232, .080, .11), rs.rand()); brick((min(x, .40), .045 + y * .088, -.30), (.232, .080, .11), rs.rand())
        for k in range(2): [brick((s * .44, .045 + y * .088, -.13 + .26 * k), (.10, .080, .25), rs.rand()) for s in (1, -1)]
    h.box((0, .57, 0), (.80, .05, .52), DARK, .004); stones = [(rs.uniform(-.34, .34), rs.uniform(-.2, .2)) for _ in range(70)]
    for x, z in stones: s = rs.uniform(.03, .07); h.box((x, .60 + rs.rand() * .02, z), (s, s * .8, s), EMBER if rs.rand() < .6 else BLACK, .010, tuple(rs.uniform(0, 90, 3)))
    h.box((0, 1.52, -.05), (.94, .07, .62), DARK, .01); prism(h, [(-.46, 1.55), (.46, 1.55), (.17, 2.0), (-.17, 2.0)], -.34, .24, DARK); h.rod((0, 1.98, -.05), (0, 3.2, -.05), .15, DARK, seg=20); [h.box((x, 1.07, -.31), (.05, .90, .05), DARK, .006) for x in (-.43, .43)]; B(h, "Forge", bevel=0)
    # grinder
    h = Hard(); h.box((0, .03, 0), (.42, .06, .36), DARK, .01); h.rod((0, .05, 0), (0, .62, 0), .055, DARK, r2=.045); h.rod((-.13, .72, 0), (.13, .72, 0), .085, GREEN, seg=26, bevel=.02); h.box((0, .635, 0), (.18, .05, .15), GREEN, .012); h.rod((-.25, .72, 0), (.25, .72, 0), .014, STEEL)
    for s in (1, -1): h.lathe([(.125, -.032), (.142, -.032), (.142, .032), (.125, .032)], GREEN, 20, "x", (s * .20, .72, 0), arc=(70, 290), closed=True); h.box((s * .20, .69, .155), (.085, .012, .07), STEEL, .003)
    button(h, (0, .66, .075)); h.box((0, .80, .06), (.10, .02, .05), YELLOW, .003); B(h, "Grinder")
    h = Hard(); [h.rod((s * .2 - .024, 0, 0), (s * .2 + .024, 0, 0), .120, "Stone", seg=40, bevel=.004) for s in (1, -1)]; [h.rod((s * .2 - .029, 0, 0), (s * .2 + .029, 0, 0), .034, STEEL, seg=18) for s in (1, -1)]; B(h, "GrinderWheel")
    # work table
    h = Hard(); h.box((0, .60, 0), (1.30, .05, .55), WOOD, .008); [h.box((x, .29, z), (.06, .58, .06), DARK, .006) for x in (-.58, .58) for z in (-.21, .21)]; h.box((0, .20, 0), (1.14, .025, .42), DARK, .004); h.box((0, .565, .255), (1.22, .03, .02), DARK, .004); stripes(h, -.64, .64, .6255, .195, .05); B(h, "Table")
    # range counter, target, rail
    h = Hard(); h.box((0, .60, 0), (2.0, .06, .42), WOOD, .008); h.box((0, .29, -.10), (2.0, .56, .06), WOOD, .006, color=(.8, .8, .8)); [h.box((x, .29, .02), (.06, .56, .30), DARK, .005) for x in (-.95, 0, .95)]; stripes(h, -1, 1, .15, .0 - .135, .10, "front"); B(h, "Counter")
    h = Hard()
    for r0, r1, m, z in ((0, .055, YELLOW, .010), (.055, .12, RED, .008), (.12, .19, CARD, .006), (.19, .26, RED, .004), (.26, .33, CARD, .002)): h.lathe([(r0, -.012), (r0, z), (r1, z), (r1, -.012)], m, 40, "z", closed=True)
    ring(h, .325, .345, -.014, .022, DARK, "z", 40, .003); B(h, "Target")
    h = Hard(); h.rod((0, -.34, 0), (0, -1.3, 0), .022, DARK); h.box((0, -1.285, 0), (.36, .03, .30), DARK, .006); B(h, "TargetPost")
    h = Hard(); h.box((0, .50, 0), (2.0, .05, .18), WOOD, .008); [h.box((x, .24, 0), (.08, .48, .12), WOOD, .008, color=(.7, .7, .7)) for x in (-.85, .85)]; B(h, "BottleRail")
    for n, m, k in (("BottleA", "GlassGreen", 1), ("BottleB", "GlassBrown", .94)): h = Hard(); h.lathe([(0, .0), (.033, .0), (.036, .006), (.036, .125 * k), (.030, .155 * k), (.0145, .185 * k), (.0135, .232), (.0165, .234), (.0165, .246), (0, .246)], m, 18); ring(h, .0355, .0366, .035, .070, CARD, "y", 18, .0005); B(h, n, smooth=50)
    rs = np.random.RandomState(9)
    for k in range(3): h = Hard(); s = .022 + .008 * k; prism(h, [(-s, -s * .6), (s * rs.uniform(.6, 1.1), -s * .8), (s * .4, s * rs.uniform(.7, 1.2)), (-s * .5, s * .6)], -.0016, .0016, "GlassGreen"); B(h, f"Shard{k}")
    # dummy stand: a dark disc and a sign
    h = Hard(); h.lathe([(0, 0), (.62, 0), (.62, .020), (.58, .035), (0, .035)], DARK, 48); ring(h, .54, .565, .030, .010, RED, "y", 48, .003); h.lathe([(0, .03), (.13, .03), (.12, .06), (.06, .075), (.04, .09), (0, .09)], STEEL, 28); h.rod((0, .07, 0), (0, .36, 0), .030, DARK); h.lathe([(.05, .33), (.10, .36), (.11, .375), (.0, .365)], RUBBER, 24); B(h, "DummyStand")
    h = Hard(); h.rod((0, 0, 0), (0, 1.0, 0), .02, DARK); h.box((0, .015, 0), (.28, .03, .22), DARK, .006); h.box((0, 1.16, 0), (.56, .36, .035), DARK, .01); h.box((0, 1.16, .016), (.52, .32, .008), SCREEN, .002); B(h, "DummySign")
    # the pressing machine: bed in front, column behind, so long blades stick out at the sides
    h = Hard(); h.box((0, .27, -.02), (.50, .54, .34), DARK, .014); h.box((0, .570, .02), (.66, .06, .38), STEEL, .008); h.box((0, .02, -.04), (.66, .04, .52), DARK, .008); h.box((0, .74, -.27), (.36, 1.44, .15), YELLOW, .014); h.box((0, 1.29, -.04), (.42, .26, .44), YELLOW, .018); h.box((0, 1.29, .182), (.34, .13, .008), SCREEN, .003)
    h.lathe([(0, 1.06), (.075, 1.06), (.082, 1.07), (.082, 1.18), (0, 1.18)], STEEL, 28); h.lathe([(0, 1.42), (.10, 1.42), (.10, 1.54), (.085, 1.56), (0, 1.56)], STEEL, 28, t=(0, 0, -.04)); [h.rod((x * .13, .62, -.19), (x * .13, 1.17, -.19), .018, STEEL) for x in (1, -1)]
    h.tube([(.09, 1.50, -.04), (.22, 1.52, -.10), (.245, 1.30, -.27), (.235, .60, -.29), (.255, .30, -.10)], .014, RUBBER); [h.box((x, .05, .185), (.05, .06, .012), YELLOW if k % 2 else DARK, .002) for k, x in enumerate((-.22, -.165, -.11, -.055, 0, .055, .11, .165, .22))]
    h.box((-.43, .655, .10), (.15, .09, .13), DARK, .010, rot=(40, 0, 0)); h.rod((-.43, .64, .08), (-.28, .50, .02), .018, DARK); [bolt(h, (x * .17, y, .18), "z", .012) for x in (1, -1) for y in (1.19, 1.39)]; B(h, "Press")
    h = Hard(); h.box((0, .020, .02), (.60, .040, .30), STEEL, .006); h.box((0, .052, .02), (.34, .026, .20), DARK, .006); h.rod((0, .05, 0), (0, .50, 0), .050, STEEL); B(h, "PressRam")
    h = Hard(); h.box((0, 0, 0), (.48, .155, .034), DARK, .010); [h.box((0, s * .066, .0165), (.45, .006, .004), CYAN, .001) for s in (1, -1)]; [bolt(h, (x * .225, 0, .017), "z", .008) for x in (1, -1)]; B(h, "ButtonBar")
    h = Hard(); h.box((0, 0, -.004), (.90, 1.70, .05), BLACK, .004); [h.box((s * .485, 0, .008), (.07, 1.84, .075), STEEL, .014) for s in (1, -1)]; [h.box((0, s * .885, .008), (1.04, .07, .075), STEEL, .014) for s in (1, -1)]; [h.box((s * .456, 0, .040), (.010, 1.70, .016), CYAN, .003) for s in (1, -1)]; [bolt(h, (x * .485, y * .885, .046), "z", .016) for x in (1, -1) for y in (1, -1)]; B(h, "MirrorFrame")
    h = Hard(); h.box((0, 0, 0), (.66, .64, .030), DARK, .016); h.box((0, 0, .0145), (.62, .60, .008), SCREEN, .003); [h.box((0, s * .302, .018), (.60, .006, .004), CYAN, .001) for s in (1, -1)]; [h.box((0, .096 - k * .098, .0185), (.56, .002, .002), CYAN, 0) for k in range(4)]; [bolt(h, (x * .315, y * .305, .015), "z", .010) for x in (1, -1) for y in (1, -1)]; B(h, "MenuPanel")
    # the part maker's panel, and a bin for metal you don't like
    h = Hard(); h.box((0, .030, 0), (.62, .060, .42), DARK, .014); h.box((0, .40, -.05), (.30, .72, .14), YELLOW, .022); h.box((0, 1.17, -.03), (.84, .98, .075), DARK, .026); h.box((0, 1.19, .008), (.79, .88, .010), SCREEN, .004); [h.box((0, y, .0145), (.76, .003, .003), CYAN, 0) for y in (1.455, 1.345, 1.225, 1.105, .985)]; [h.box((s * .405, 1.19, .012), (.006, .86, .006), CYAN, .001) for s in (1, -1)]
    [bolt(h, (x * .395, y, .009), "z", .011) for x in (1, -1) for y in (.715, 1.625)]; h.box((0, 1.685, -.03), (.50, .060, .060), YELLOW, .014); [h.rod((s * .20, 1.68, -.03), (s * .20, 1.735, -.03), .022, RED, seg=20) for s in (1, -1)]; h.tube([(.13, .30, .03), (.26, .20, .06), (.38, .10, .02), (.48, .03, -.05)], .016, RUBBER); h.box((0, .735, .020), (.80, .135, .050), DARK, .014); B(h, "Maker")
    h = Hard(); n = 28; h.lathe([(0, .012), (.20, .012), (.205, 0), (.215, 0), (.265, .50), (.275, .505), (.275, .525), (.250, .525), (.245, .50), (.198, .030), (0, .030)], YELLOW, n); [ring(h, r, r + .012, y, .020, DARK, "y", n, .004) for r, y in ((.222, .10), (.240, .27), (.256, .43))]
    rs = np.random.RandomState(4); [h.box((rs.uniform(-.12, .12), .06 + .035 * k, rs.uniform(-.12, .12)), (rs.uniform(.06, .16), .012, rs.uniform(.05, .12)), STEEL, .002, tuple(rs.uniform(-50, 50, 3))) for k in range(8)]; B(h, "ScrapBin")
    # weapon wall and paint desk
    h = Hard(); h.box((0, 0, 0), (2.0, 1.1, .03), WOOD, .006); [h.rod((x, y, .012), (x, y, .018), .006, BLACK, seg=6, bevel=0) for x in np.linspace(-.92, .92, 12) for y in np.linspace(-.48, .48, 7)]; [h.box((0, s * .55, .005), (2.04, .03, .05), DARK, .006) for s in (1, -1)]; B(h, "RackWall")
    h = Hard(); [h.rod((s * .05, 0, .0), (s * .05, 0, .10), .006, STEEL) for s in (1, -1)]; [h.rod((s * .05, 0, .10), (s * .05, .025, .11), .006, STEEL) for s in (1, -1)]; B(h, "RackHook")
    h = Hard(); h.box((0, .30, 0), (.90, .60, .40), DARK, .015); h.box((0, .615, 0), (.94, .04, .44), STEEL, .008); h.box((0, .90, -.16), (.90, .50, .05), DARK, .012, (-8, 0, 0)); h.box((0, .565, .20), (.86, .012, .012), CYAN, .003)
    for k, m in enumerate((RED, YELLOW, GREEN, CYAN)): h.rod((-.33 + k * .22, .10, .20), (-.33 + k * .22, .42, .20), .07, STEEL, seg=20); ring(h, .066, .073, .20, .10, m, "y", 20, .002, (-.33 + k * .22, 0, .20))
    B(h, "PaintDesk"); h = Hard(); h.box((0, 0, 0), (.16, .16, .02), PAINT, .01); B(h, "Swatch")
    h = Hard(); h.box((0, .25, 0), (.5, .5, .5), WOOD, .01); [h.box((x, .25, z), (.05, .52, .05), WOOD, .006, color=(.7, .7, .7)) for x in (-.235, .235) for z in (-.235, .235)]; [h.box((0, y, z), (.52, .05, .03), WOOD, .006, color=(.75, .75, .75)) for y in (.03, .47) for z in (-.25, .25)]; B(h, "Crate")
    export("Workshop")
def tools():
    # all held at the origin, pointing along +z
    h = Hard(); h.rod((0, 0, -.13), (0, 0, .17), .0145, WOOD, r2=.012, seg=14); h.box((0, 0, .185), (.052, .125, .052), DARK, .008); [h.rod((0, s * .060, .185), (0, s * .078, .185), .030, STEEL, seg=18) for s in (1, -1)]; h.rod((0, 0, -.14), (0, 0, -.06), .0165, RUBBER, seg=14); B(h, "SmithHammer")
    h = Hard(); h.rod((0, -.02, -.05), (0, -.02, .05), .018, RUBBER, seg=16); h.rod((0, -.02, .05), (0, -.005, .14), .011, GOLD); h.rod((0, -.005, .14), (0, -.03, .215), .0075, COPPER, r2=.005); [ring(h, .012, .019, z, .010, GOLD, "z", 14, .002, (0, -.018, 0)) for z in (.055, .075)]; h.rod((.018, -.02, .06), (.036, -.02, .06), .008, RED, seg=10); h.rod((-.018, -.02, .06), (-.036, -.02, .06), .008, "Blue", seg=10); h.tube([(0, -.02, -.05), (0, -.03, -.10), (.01, -.06, -.14)], .008, RUBBER); B(h, "Torch")
    h = Hard(); grip_(h, 0, .0, .030, .095, 12); h.box((0, .018, .03), (.036, .044, .13), YELLOW, .008); h.rod((0, .018, .09), (0, .018, .165), .009, STEEL, r2=.004); h.rod((-.024, .055, -.005), (.024, .055, -.005), .036, DARK, seg=24); h.rod((-.016, .055, -.005), (.016, .055, -.005), .0385, COPPER, seg=24); guard(h, .015, .07, -.004, .03); B(h, "WireGun")
    h = Hard(); grip_(h, 0, .0, .030, .095, 12); h.box((0, .018, .025), (.034, .040, .11), STEEL, .010); h.rod((0, .020, .08), (0, .020, .115), .013, GOLD, r2=.008); h.rod((0, .038, .01), (0, .055, .01), .010, DARK); h.lathe([(0, .052), (.030, .056), (.036, .070), (.036, .115), (.030, .122), (0, .124)], PAINT, 22, "y", (0, 0, .01)); guard(h, .015, .07, -.004, .03); B(h, "Sprayer")
    h = Hard(); [h.rod((s * .010, 0, -.10), (s * .006, 0, .02), .007, RUBBER, seg=10) for s in (1, -1)]; [h.box((s * .012, 0, .09), (.010, .026, .15), DARK, .003) for s in (1, -1)]; B(h, "Tongs")
    export("Tools")
def player():
    dark, skin_, pale = (.045, .047, .055, 1), (.10, .085, .08, .5), (.16, .13, .12, .5)
    def handfn(fist):
        def f(P):
            S = Sculpt(P); S.add(ell(P, (0, .006, -.01), (.052, .026, .058)), dark, .01); S.add(cap(P, (0, .006, -.05), (0, .012, -.115), .034, .044), dark, .03); S.add(ell(P, (0, -.010, .0), (.044, .016, .050)), skin_, .01)
            for k, (x, l) in enumerate(((-.036, .066), (-.012, .076), (.013, .072), (.037, .056))):
                a = A(x, .006, .036)
                if fist: p = [tuple(a), (x, .010, .036 + l * .42), (x, -.024, .040 + l * .52), (x, -.040, .030)]
                else: p = [tuple(a), (x * 1.12, .009, .036 + l * .5), (x * 1.20, .002, .036 + l)]
                S.add(path(P, p, [.0145, .0140, .0125, .0115][:len(p)]), skin_ if k >= 0 else dark, .006)
                S.add(ell(P, (x, .018, .034), (.013, .010, .016)), dark, .008)
            t = [(-.040, -.004, -.020), (-.066, -.012, .010), (-.050, -.034, .034)] if fist else [(-.040, -.004, -.020), (-.074, -.008, .010), (-.084, -.010, .042)]
            S.add(path(P, t, [.018, .0155, .0125]), skin_, .01); S.d = S.d + .0008 * wave(P, 260, 3) * (S.c[..., 3] > .8); return S.res()
        return f
    for n, fi in (("Open", False), ("Fist", True)): sculpt("Hand_" + n, handfn(fi), (-.11, -.07, -.17), (.075, .06, .13), .0042, "Fur", .30, ao=.012)
    # body hangs under the head, no legs; origin between the eyes
    def body(P):
        Q = mirror(P); S = Sculpt(P); S.add(ell(Q, (0, -.36, -.06), (.17, .17, .125)), dark, .05); S.add(ell(Q, (.11, -.25, -.06), (.10, .075, .085)), dark, .05); S.add(ell(Q, (0, -.56, -.05), (.145, .13, .115)), dark, .06); S.add(ell(Q, (.065, -.325, .035), (.072, .055, .035)), skin_, .03); S.add(ell(Q, (0, -.66, -.05), (.10, .05, .08)), dark, .05); S.d = S.d + .0025 * wave(P, 90, 1); return S.res()
    sculpt("Body", body, (-.28, -.80, -.26), (.28, -.10, .14), .010, "Fur", .35, ao=.03)
    export("Player")
def ammo():
    """What hangs on your belt. Rounds point along +z, like the guns do; magazines are the guns' own."""
    def round_(h, c, r, l, axis="z", shell=False):
        d = A(0, 0, 1) if axis == "z" else A(0, 1, 0); c = A(*c); p = lambda t: tuple(c + d * t)
        if shell: h.rod(p(-l / 2), p(-l / 2 + l * .24), r * 1.04, GOLD, seg=20); h.rod(p(-l / 2 + l * .24), p(l / 2), r, RED, seg=20); h.rod(p(l / 2 - .001), p(l / 2 + .0015), r * .72, BLACK, seg=16)
        else: h.rod(p(-l / 2), p(l * .12), r, GOLD, seg=16); h.rod(p(-l / 2 - .0006), p(-l / 2 + .0016), r * 1.12, GOLD, seg=16); h.rod(p(l * .12), p(l * .30), r * .92, COPPER, r2=r * .80, seg=16); h.rod(p(l * .30), p(l / 2), r * .80, COPPER, r2=r * .22, seg=16)
    h = Hard(); round_(h, (0, 0, 0), .0095, .062, shell=True); B(h, "Shell")
    h = Hard(); [round_(h, (x, 0, 0), .0095, .062, shell=True) for x in (-.0115, .0115)]; B(h, "ShellPair")
    h = Hard(); round_(h, (0, 0, 0), .0062, .060); B(h, "Round")
    h = Hard(); h.rod((0, 0, -.026), (0, 0, .018), .0185, STEEL, seg=26); h.rod((0, 0, .018), (0, 0, .026), .0140, RED, seg=24); h.lathe([(0, .026), (.014, .026), (.012, .038), (.007, .046), (0, .049)], RED, 24, "z"); ring(h, .0180, .0198, -.004, .005, GOLD, "z", 26, .001); ring(h, .0180, .0200, -.025, .004, DARK, "z", 26, .001); B(h, "Grenade")
    h = Hard(); [round_(h, (.0125 * math.cos(k * math.pi / 3), .0125 * math.sin(k * math.pi / 3), .006), .0052, .034) for k in range(6)]; h.rod((0, 0, -.018), (0, 0, -.008), .0195, BLACK, seg=28); h.rod((0, 0, -.034), (0, 0, -.018), .0085, STEEL, seg=18); [h.box((.0085 * math.cos(a), .0085 * math.sin(a), -.026), (.003, .003, .013), DARK, .0006, (0, 0, math.degrees(a))) for a in [k * math.pi / 4 for k in range(8)]]; B(h, "Speedloader")
    h = Hard(); [round_(h, (0, (k - 2) * .0118, .004), .0053, .048) for k in range(5)]; h.box((0, 0, -.021), (.0135, .066, .004), STEEL, .001); [h.box((s * .0068, 0, -.017), (.0012, .066, .010), STEEL, .0004) for s in (1, -1)]; B(h, "Clip")
    # a charging handle for the guns that have no slide: it sticks out on the right
    h = Hard(); h.box((-.001, 0, 0), (.007, .011, .034), DARK, .0015); h.rod((.001, 0, .004), (.020, 0, .002), .0042, STEEL, seg=14); h.lathe([(0, .0), (.0052, .001), (.0074, .006), (.0074, .012), (.0055, .017), (0, .018)], STEEL, 18, "x", (.017, 0, .002)); B(h, "ChargeHandle")
    # the belt goes round your waist; origin in the middle of it
    h = Hard(); a, b, n = .189, .147, 56; P = lambda t, o=0: ((a + o) * math.sin(t), (b + o) * math.cos(t))
    for k in range(n):
        t = 2 * math.pi * (k + .5) / n; x, z = P(t); x0, z0 = P(t - math.pi / n); x1, z1 = P(t + math.pi / n); l = math.hypot(x1 - x0, z1 - z0); deg = -math.degrees(math.atan2(z1 - z0, x1 - x0))
        h.box((x, 0, z), (l * 1.10, .040, .007), LEATHER, .0015, (0, deg, 0)); [h.box((x * 1.021, y, z * 1.025), (l * .45, .0022, .0022), CLOTH, .0004, (0, deg, 0)) for y in (.0155, -.0155)]
    h.box((0, 0, b + .007), (.052, .050, .007), GOLD, .0025); h.box((0, 0, b + .0095), (.034, .032, .007), DARK, .0015); h.box((.004, 0, b + .013), (.030, .005, .005), GOLD, .0012)
    for s in (1, -1):
        for t in (30, 56, 82):
            t = math.radians(t) * s; x0, z0 = P(t - .05); x1, z1 = P(t + .05); deg = -math.degrees(math.atan2(z1 - z0, x1 - x0)); x, z = P(t, .018)
            h.box((x, -.020, z), (.050, .062, .026), LEATHER, .005, (0, deg, 0)); x, z = P(t, .0325); h.box((x, -.004, z), (.018, .030, .003), DARK, .001, (0, deg, 0)); bolt(h, (x * 1.008, -.012, z * 1.01), "z", .0035, GOLD, .002)
    B(h, "Belt"); export("Ammo")
if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for f in (room, tools, player, ammo):
        if want and f.__name__ not in want: continue
        reset(); f(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, f.__name__ + ".blend"))
        # lay everything out in a grid for a look
        x = y = 0
        for o in [o for o in bpy.data.objects if o.type == "MESH"]:
            s = max(o.dimensions); k = .9 / s; o.scale = (k, k, k); c = sum(((o.matrix_world @ v.co) for v in o.data.vertices), __import__("mathutils").Vector()) / len(o.data.vertices); o.location = __import__("mathutils").Vector((x, 0, y)) - c * k; x += 1.1
            if x > 7.5: x = 0; y -= 1.1
        preview(f.__name__, (.25, .35, 1), size=(1400, 1000))
