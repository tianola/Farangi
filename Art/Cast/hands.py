# The Hands: forearms that lost their bodies at the mixing desk. Five of them walk on their fingertips around a knot
# of cable, and the sixth is held up over the knot, open, feeling for a fader. They never close on a rope.
import numpy as np
from figure import Figure, capsule, egg, V, fbm

LEGS = (-40, 40, -108, 108, 180)  # where each walking arm points, degrees from forward

def build():
    g = Figure()
    g.bone('core', None, (0, 0, .56))
    ways = [V(np.sin(np.radians(a)), np.cos(np.radians(a)), 0) for a in LEGS]
    chains = [(w * .09 + V(0, 0, .56), w * .36 + V(0, 0, .80), w * .60 + V(0, 0, .24), w) for w in ways]
    # the sixth: straight up and a little back, then over, so that the palm looks ahead
    chains.append((V(0, -.02, .64), V(0, -.13, 1.04), V(0, .02, 1.38), V(0, .45, .89)))

    for i, (root, mid, wrist, out) in enumerate(chains):
        out = out / np.linalg.norm(out); side = np.cross(out, V(0, 0, 1)); side = side / max(np.linalg.norm(side), 1e-6)
        if i == 5: side = V(1, 0, 0)
        down = V(0, 0, -1) if i < 5 else V(0, .5, .87)
        g.bone(f'arm{i}', 'core', root); g.bone(f'mid{i}', f'arm{i}', mid); g.bone(f'wrist{i}', f'mid{i}', wrist)
        palm = wrist + (out * .085 + V(0, 0, -.05) if i < 5 else V(0, .03, .09))
        for k, letter in enumerate('abcd'):
            g.bone(f'{letter}{i}', f'wrist{i}', palm + side * ((k - 1.5) * .034))

        def skin(p, n, far=wrist, near=root):
            pale = V(.62, .53, .47); bruise = V(.30, .22, .26)
            t = np.clip(np.linalg.norm(p - near, axis=1) / np.linalg.norm(far - near) + .25 * fbm(p * 9, 4) - .1, 0, 1)[:, None]
            return bruise + (pale - bruise) * t
        arm = [(f'arm{i}', capsule(root, mid, .062, .044)), (f'arm{i}', egg(mid, (.052, .052, .052))),
               (f'mid{i}', capsule(mid, wrist, .050, .030)), (f'wrist{i}', capsule(wrist, palm, .032, .046))]
        for k, letter in enumerate('abcd'):
            a = palm + side * ((k - 1.5) * .034); spread = side * ((k - 1.5) * .026)
            if i < 5:
                b = a + out * .085 + spread + V(0, 0, -.005); c = V(b[0] + out[0] * .045, b[1] + out[1] * .045, .016)
            else:
                long = .085 + .012 * (1 - abs(k - 1.5) / 1.5)
                b = a + V(0, .012, long) + spread; c = b + V(0, .050, long * .62) + spread * .5
            arm += [(f'{letter}{i}', capsule(a, b, .020, .017)), (f'{letter}{i}', capsule(b, c, .016, .009))]
        thumb = wrist + side * (.075 if i % 2 == 0 else -.075) + (out * .05 + V(0, 0, -.08) if i < 5 else V(0, .07, .06))
        arm += [(f'wrist{i}', capsule(wrist + (palm - wrist) * .4, thumb, .024, .012))]
        g.skin('hide', .0085, arm, k=.016, rough=.003, tone=skin, soft=.022, keep=.060)

        # a sleeve that stayed behind, and the desk's cable tied round the wrist
        cuff = [(f'arm{i}', capsule(root + (mid - root) * .12, root + (mid - root) * .55, .070, .058))]
        g.skin('cloth', .0085, cuff, k=.01, rough=.008, tone=lambda p, n: V(.17, .13, .16) * np.clip(.85 + .35 * fbm(p * 28, 7), .6, 1.15)[:, None], keep=.070)
        along = wrist - mid; along = along / np.linalg.norm(along)
        u = np.cross(along, V(0, 0, 1) if abs(along[2]) < .9 else V(1, 0, 0)); u = u / np.linalg.norm(u); w = np.cross(along, u)
        at = wrist - along * .05
        ring = [at + (u * np.cos(a) + w * np.sin(a)) * .040 for a in np.linspace(0, 6.2832, 11)]
        g.skin('brass', .006, [(f'mid{i}', capsule(a, b, .010, .010)) for a, b in zip(ring, ring[1:])], k=.004, keep=.075)

    # the knot: loops of cable that hold the arms together, and one small lamp deep inside
    dice = np.random.default_rng(5); knot = [('core', egg((0, 0, .56), (.075, .075, .065)))]
    for loop in range(9):
        a, b = dice.normal(size=3), dice.normal(size=3); a /= np.linalg.norm(a); b -= a * (a @ b); b /= np.linalg.norm(b)
        r = .115 + .045 * dice.random(); c = V(0, 0, .56) + dice.normal(size=3) * .022
        ring = [c + (a * np.cos(t) + b * np.sin(t)) * r * V(1, 1, .8) for t in np.linspace(0, 6.2832, 17)]
        knot += [('core', capsule(p, q, .014, .014)) for p, q in zip(ring, ring[1:])]
    tail = [V(0, -.10, .52), V(.05, -.22, .42), V(-.02, -.30, .36), V(.06, -.39, .34)]
    knot += [('core', capsule(p, q, .016, .014)) for p, q in zip(tail, tail[1:])]
    g.skin('rope', .008, knot, k=.008, tone=lambda p, n: V(.12, .11, .13) * np.clip(.9 + .3 * fbm(p * 40, 1), .7, 1.2)[:, None], keep=.075)
    g.skin('glow', .0045, [('core', egg((0, .16, .57), (.022, .016, .022)))], k=.004, keep=.12)
    return g

if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Client', 'Assets', 'Gorge', 'Cast', 'Resources', 'Cast')
    os.makedirs(out, exist_ok=True)
    g = build(); g.save(os.path.join(out, 'hands.bytes'))
    print(len(g.names), 'bones', g.triangles(), 'triangles,', ', '.join(f'{m} {sum(len(q[6]) for q in g.parts if q[0] == m)}' for m in sorted({q[0] for q in g.parts})))
