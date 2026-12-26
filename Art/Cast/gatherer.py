# The Gatherer: it takes what you sounded like and keeps it in its chest, behind ribs that open like two shutters.
# Arms longer than its legs, so it runs on all four. What it has picked up over the years rides on its back.
import numpy as np
from figure import Figure, capsule, egg, V, fbm

def build():
    g = Figure()
    g.bone('hips', None, (0, -.02, .74)); g.bone('spine', 'hips', (0, -.01, .93)); g.bone('chest', 'spine', (0, .06, 1.13))
    g.bone('neck', 'chest', (0, .15, 1.37)); g.bone('head', 'neck', (0, .29, 1.41)); g.bone('heart', 'chest', (0, .14, 1.17))
    for s, side in ((-1, 'L'), (1, 'R')):
        g.bone('rib' + side, 'chest', (s * .17, .16, 1.17))
        g.bone('shoulder' + side, 'chest', (s * .23, .08, 1.30))
        g.bone('elbow' + side, 'shoulder' + side, (s * .36, -.06, .78))
        g.bone('wrist' + side, 'elbow' + side, (s * .40, .08, .25))
        g.bone('fingers' + side, 'wrist' + side, (s * .41, .12, .14))
        g.bone('thigh' + side, 'hips', (s * .12, -.03, .71))
        g.bone('knee' + side, 'thigh' + side, (s * .17, .17, .43))
        g.bone('ankle' + side, 'knee' + side, (s * .17, -.09, .15))
        g.bone('toe' + side, 'ankle' + side, (s * .17, .07, .035))
    at = g.at

    body = [('hips', egg((0, -.02, .76), (.15, .12, .12))), ('spine', capsule((0, -.03, .80), (0, -.02, 1.05), .10, .09)),
            ('chest', egg((0, -.01, 1.22), (.24, .17, .23))), ('chest', egg((0, -.09, 1.36), (.19, .15, .15))),
            ('neck', capsule((0, .08, 1.33), (0, .24, 1.40), .075, .055))]
    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el, wr = at('shoulder' + side), at('elbow' + side), at('wrist' + side)
        body += [('shoulder' + side, egg(sh, (.10, .10, .10))), ('shoulder' + side, capsule(sh, el, .075, .038)),
                 ('elbow' + side, capsule(el, wr, .036, .052)), ('elbow' + side, egg(el, (.05, .055, .05)))]
        th, kn, an, toe = at('thigh' + side), at('knee' + side), at('ankle' + side), at('toe' + side)
        body += [('thigh' + side, capsule(th, kn, .10, .055)), ('knee' + side, capsule(kn, an, .058, .036)),
                 ('ankle' + side, capsule(an, toe, .036, .044)), ('toe' + side, capsule(toe, toe + V(s * .02, .09, -.01), .038, .018))]
    hollow = [egg((0, .14, 1.18), (.155, .15, .175))]

    def hide(p, n):
        dark = V(.11, .09, .10); ash = V(.34, .29, .27)
        t = np.clip((n[:, 2] * .5 + .5) * .8 + .35 * fbm(p * 6, 3), 0, 1)[:, None]
        return dark + (ash - dark) * t
    g.skin('hide', .019, body, k=.06, rough=.007, tone=hide, cuts=hollow, keep=.112)

    bone_tone = lambda p, n: V(.74, .66, .52) * np.clip(.8 + .3 * fbm(p * 22, 9), .55, 1.05)[:, None]
    for s, side in ((-1, 'L'), (1, 'R')):
        ribs = []
        for i, z in enumerate((1.05, 1.12, 1.19, 1.26, 1.33)):
            wide = .17 - .012 * abs(i - 2)
            a, b, c = (s * wide, .11, z), (s * wide * .62, .21, z - .012), (s * .008, .232, z - .026)
            ribs += [('rib' + side, capsule(a, b, .017, .015)), ('rib' + side, capsule(b, c, .015, .009))]
        g.skin('bone', .0085, ribs, k=.012, tone=bone_tone, keep=.063)

    head = [('head', egg((0, .32, 1.43), (.10, .10, .085))), ('head', capsule((0, .34, 1.40), (0, .47, 1.33), .062, .020)),
            ('head', egg((0, .31, 1.49), (.13, .085, .035)))]
    for s in (-1, 1):
        head.append(('head', capsule((s * .07, .29, 1.49), (s * .22, .17, 1.66), .034, .005)))
    sockets = [egg((s * .047, .405, 1.425), (.030, .036, .026)) for s in (-1, 1)]
    g.skin('bone', .0095, head, k=.025, tone=bone_tone, cuts=sockets, keep=.098)
    eyes = [('head', egg((s * .043, .385, 1.425), (.012, .012, .012))) for s in (-1, 1)]
    g.skin('glow', .0045, eyes, k=.004, keep=.105)

    for s, side in ((-1, 'L'), (1, 'R')):
        wr, fi = at('wrist' + side), at('fingers' + side)
        palm = [('wrist' + side, capsule(wr, fi, .050, .046))]
        for k in range(4):
            x = (k - 1.5) * .034
            a = fi + V(x, .01, 0); b = fi + V(x * 1.5, .10, -.035); c = fi + V(x * 1.75, .15, -.125)
            palm += [('fingers' + side, capsule(a, b, .021, .015)), ('fingers' + side, capsule(b, c, .015, .004))]
        palm += [('wrist' + side, capsule(wr + V(-s * .03, .02, -.04), wr + V(-s * .10, .08, -.14), .022, .006))]
        g.skin('hide', .0085, palm, k=.018, tone=lambda p, n: V(.09, .075, .085) + (0 * p), keep=.098)

    heart = [('heart', egg((0, .135, 1.19), (.066, .060, .080))), ('heart', egg((.030, .13, 1.235), (.045, .045, .045))),
             ('heart', capsule((0, .13, 1.25), (-.05, .05, 1.34), .018, .010)), ('heart', capsule((.01, .12, 1.12), (.02, .03, 1.05), .016, .008))]
    g.skin('heart', .0085, heart, k=.02, keep=.126)

    # the hoard: a bell, a single boot, a coil of rope and a kettle, tied to its shoulders
    g.skin('brass', .009, [('chest', capsule((-.13, -.23, 1.43), (-.15, -.27, 1.30), .030, .072))], k=.01,
           cuts=[egg((-.155, -.28, 1.27), (.055, .055, .045))], keep=.084)
    g.skin('leather', .009, [('chest', capsule((.13, -.22, 1.50), (.15, -.25, 1.34), .050, .056)),
                             ('chest', capsule((.15, -.25, 1.33), (.19, -.36, 1.32), .056, .044))], k=.02)
    coil = []
    for loop, lift in enumerate((0, .035, .07)):
        ring = [(np.cos(a) * (.12 - .008 * loop), -.21 - lift, 1.14 + np.sin(a) * (.12 - .008 * loop)) for a in np.linspace(0, 6.2832, 15)]
        coil += [('spine', capsule(a, b, .017, .017)) for a, b in zip(ring, ring[1:])]
    g.skin('rope', .0085, coil, k=.006, keep=.105)
    g.skin('iron', .009, [('chest', egg((.01, -.27, 1.58), (.085, .085, .065))), ('chest', capsule((.07, -.29, 1.59), (.15, -.31, 1.65), .022, .012))], k=.015)

    # rags: what is left of an apron and two strips that swing from the elbows
    rags = [('hips', capsule((x, .09 - abs(x) * .4, .78), (x * 1.3, .11 - abs(x) * .4, .52 + .05 * (i % 2)), .034, .012)) for i, x in enumerate((-.09, -.03, .03, .09))]
    for s, side in ((-1, 'L'), (1, 'R')):
        el = at('elbow' + side)
        rags.append(('elbow' + side, capsule(el + V(0, -.03, 0), el + V(s * .03, -.10, -.24), .035, .008)))
    g.skin('cloth', .0085, rags, k=.02, rough=.006, tone=lambda p, n: V(.28, .20, .17) * np.clip(.85 + .3 * fbm(p * 30, 2), .6, 1.1)[:, None], keep=.098)
    return g

if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Client', 'Assets', 'Gorge', 'Cast', 'Resources', 'Cast')
    os.makedirs(out, exist_ok=True)
    g = build(); g.save(os.path.join(out, 'gatherer.bytes'))
    print(len(g.names), 'bones', g.triangles(), 'triangles,', ', '.join(f'{p[0]} {len(p[6])}' for p in g.parts))
