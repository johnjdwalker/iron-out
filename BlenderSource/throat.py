"""The dummy's voice box and the top of his windpipe, open at the front so the two vocal cords show.
Run: blender -b --factory-startup --python throat.py      (makes Throat.fbx and throat.blend)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ironlib import *

ZC = .034                                   # the middle of the throat, front to back
CART, RED, PINK, CORD, DARK = (.78, .67, .53), (.40, .045, .035), (.60, .17, .15), (.95, .90, .80), (.05, .004, .005)
def smax(a, b, k):
    h = np.clip(.5 - .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h + k * h * (1 - h)

def throat(P):
    P = P + A(0, .010, 0); S = Sculpt(P); M = mirror(P);     # a little lower than drawn, clear of his muzzle
    x, y, z = P[..., 0], P[..., 1], P[..., 2]; f = z - ZC
    q = np.sqrt((x / 1.06) ** 2 + f ** 2); top = y - (1.049 - f * 1.05) - .0012 * wave(P, 260, 3)          # the rim is low in front
    # the windpipe: pale rings with red between them
    ring = np.cos((y - .952) / .0098 * 6.283); d = np.maximum(np.abs(q - .0128) - .0026 - .0011 * ring, np.abs(y - .968) - .034); S.add(d, CART, .002)
    S.paint(ring * .004 + .0006, RED, .003)
    # the voice box: gristle outside, wet and red inside
    r = .0205 + .0035 * np.clip((y - 1.0) / .05, 0, 1); wall = smax(np.abs(q - r) - .0030, top, .003); wall = np.maximum(wall, .994 - y); S.add(wall, CART, .004)
    S.add(smax(cap(P, (0, 1.018, ZC + .0225), (0, 1.002, ZC + .0210), .0052, .0040), .0012 - q + .019, .002), CART, .006)   # the Adam's apple
    S.add(np.maximum(np.sqrt((q - .0205) ** 2 + ((y - .998) * .8) ** 2) - .0046, 0 * y - 1), (.82, .72, .58), .003)        # the ring under it
    for a, b, ra in [((.0215, 1.058, ZC - .013), (.0250, 1.083, ZC - .019), .0031)]: S.add(cap(M, a, b, ra, .0022), CART, .004)
    S.paint(q - r + .0008, PINK, .0016)
    # the floor is dark, so the gap between the cords looks deep
    S.add(np.maximum(q - .021, np.abs(y - 1.006) - .002), DARK, .003)
    # the two cords: a pale V, joined in front and apart at the back, each on a pink fold
    yc = 1.032 - f * .78; gap = .0011 + np.clip((.020 - f) / .036, 0, 1) * .0068; ax = np.abs(x)
    fold = np.maximum(np.maximum(np.abs(y - yc + .0030) - .0024, gap + .0016 - ax), q - r); S.add(fold, PINK, .002)
    S.add(cap(M, (.0026, 1.032 - .0195 * .78, ZC + .0195), (.0098, 1.032 + .0150 * .78, ZC - .0150), .0026, .0031), CORD, .0012)
    S.add(ell(M, (.0112, 1.0475, ZC - .0165), (.0054, .0062, .0046)), (.72, .30, .26), .003)                  # the knobs that pull them
    S.paint(np.abs(wave(P, 240, 8)) * .01 + np.abs(q - r + .003) - .0035, (.34, .02, .02), .003)             # small blood vessels inside
    # torn straps of muscle down both sides, and a few loose threads
    for a, b, c, w in [((.0255, 1.046, ZC + .010), (.0275, 1.005, ZC + .008), (.0240, .945, ZC + .004), .0052), ((.0180, 1.030, ZC + .0215), (.0190, .995, ZC + .0200), (.0165, .945, ZC + .0130), .0038)]:
        S.add(path(M, [a, b, c], [w * .55, w, w * .8]) + .0009 * np.sin(M[..., 0] * 1100 + z * 800), RED, .0022)
    for s, a, b, c in [(1, (.024, 1.048, ZC + .006), (.030, 1.062, ZC + .012), (.029, 1.070, ZC + .020)), (-1, (.023, 1.044, ZC + .012), (.029, 1.056, ZC + .020), (.033, 1.055, ZC + .027)), (-1, (.012, 1.037, ZC + .022), (.015, 1.046, ZC + .030), (.013, 1.040, ZC + .036))]:
        S.add(path(P * A(s, 1, 1), [a, b, c], [.0016, .0012, .0008]), (.46, .05, .04), .002)
    S.paint(.30 - wave(P * A(1, .35, 1), 210, 21) + np.clip(.004 - (q - r), 0, .004) * 200, (.30, .012, .012), .35)          # blood running down the gristle
    S.c[..., :3] = np.clip(S.c[..., :3] * (1 + .10 * wave(P, 170, 5)[..., None]), 0, 1); return S

reset()
sculpt("Organ_Throat", lambda P: throat(P).res(), (-.042, .930, -.008), (.042, 1.094, .078), .00115, "Organ", .12, pivot=(0, 1.01, ZC), ao=.007)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "throat.blend")); export("Throat")
