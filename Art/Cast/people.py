# The six who come back and Argyro, who never left. One body plan; what tells them apart is the outline:
# a pole, a great scarf, a ladle, a satchel, a tape round the neck, a coil of rope, a basket and a lamp.
import numpy as np
from figure import Figure, capsule, egg, V, fbm

def paint(r, g, b, vary=.18):
    return lambda p, n: V(r, g, b) * np.clip(1 - vary * .5 + vary * fbm(p * 24, 4), .7, 1.15)[:, None]

def ring(centre, radius, thick, bone, tilt=0.):
    a = np.linspace(0, 6.2832, 17)
    pts = [V(centre[0] + np.cos(t) * radius, centre[1] + np.sin(t) * radius * np.cos(tilt), centre[2] + np.sin(t) * radius * np.sin(tilt)) for t in a]
    return [(bone, capsule(p, q, thick, thick)) for p, q in zip(pts, pts[1:])]

def body(tall=1.70, wide=1.0, belly=0., arm=1.0, leg=1.0, coat=(.20, .22, .30), legs=(.16, .14, .13), skin=(.66, .47, .36),
         hair=(.12, .09, .08), hem=.88, stoop=0.):
    """A person standing with the arms a little out. tall in metres, wide scales the trunk, hem is how low the coat falls."""
    g = Figure(); k = tall / 1.70; w = wide
    hip = .90 * k
    g.bone('hips', None, (0, 0, hip)); g.bone('spine', 'hips', (0, 0, hip + .14 * k)); g.bone('chest', 'spine', (0, stoop * .5, hip + .32 * k))
    g.bone('neck', 'chest', (0, stoop, hip + .55 * k)); g.bone('head', 'neck', (0, stoop + .02, hip + .64 * k))
    for s, side in ((-1, 'L'), (1, 'R')):
        sx = s * .19 * w * k
        g.bone('shoulder' + side, 'chest', (sx, stoop * .6, hip + .48 * k))
        g.bone('elbow' + side, 'shoulder' + side, (sx + s * .09 * k, stoop * .6 - .02, hip + (.48 - .29 * arm) * k))
        g.bone('wrist' + side, 'elbow' + side, (sx + s * .13 * k, stoop * .6 + .03, hip + (.48 - .55 * arm) * k))
        g.bone('fingers' + side, 'wrist' + side, (sx + s * .14 * k, stoop * .6 + .05, hip + (.48 - .63 * arm) * k))
        g.bone('thigh' + side, 'hips', (s * .10 * k, 0, hip - .04 * k))
        g.bone('knee' + side, 'thigh' + side, (s * .11 * k, .015, hip - .04 * k - .42 * k * leg))
        g.bone('ankle' + side, 'knee' + side, (s * .12 * k, -.01, .09))
        g.bone('toe' + side, 'ankle' + side, (s * .12 * k, .12, .035))
    at = g.at; top = at('head')

    trunk = [('hips', egg((0, 0, hip), (.15 * w * k, .11 * w * k, .11 * k))),
             ('spine', capsule((0, 0, hip + .03 * k), (0, stoop * .4, hip + .22 * k), .125 * w * k, .130 * w * k)),
             ('chest', egg((0, stoop * .5, hip + .38 * k), (.19 * w * k, .13 * w * k, .18 * k)))]
    if belly: trunk.append(('spine', egg((0, .07 * w, hip + .11 * k), (.16 * w * k, belly, .15 * k))))
    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el, wr = at('shoulder' + side), at('elbow' + side), at('wrist' + side)
        trunk += [('shoulder' + side, capsule(sh, el, .048 * w * k, .045 * k)), ('elbow' + side, capsule(el, wr, .047 * k, .036 * k))]
    if hem < hip:  # the skirt of a long coat: one bell, wider at the hem
        trunk.append(('hips', capsule((0, 0, hip), (0, 0, hem + .12), .125 * w * k, .185 * w * k)))
    g.skin('coat', .011, trunk, k=.035, rough=.003, tone=paint(*coat), keep=.14)

    lower = []
    for s, side in ((-1, 'L'), (1, 'R')):
        th, kn, an, toe = at('thigh' + side), at('knee' + side), at('ankle' + side), at('toe' + side)
        lower += [('thigh' + side, capsule(th, kn, .082 * k, .055 * k)), ('knee' + side, capsule(kn, an, .054 * k, .040 * k))]
    g.skin('legs', .011, lower, k=.02, tone=paint(*legs), keep=.14)
    shoes = []
    for s, side in ((-1, 'L'), (1, 'R')):
        an, toe = at('ankle' + side), at('toe' + side)
        shoes += [('ankle' + side, egg(an + V(0, .02, -.02), (.052, .075, .055))), ('toe' + side, capsule(an + V(0, .05, -.045), toe, .045, .042))]
    g.skin('shoes', .009, shoes, k=.02, tone=paint(.09, .07, .06), keep=.12)

    head = [('head', egg(top + V(0, 0, .035 * k), (.088 * k, .095 * k, .108 * k))), ('neck', capsule(at('neck'), top, .045 * k, .042 * k)),
            ('head', capsule(top + V(0, .09 * k, .035 * k), top + V(0, .118 * k, 0), .014, .020))]
    for s in (-1, 1): head.append(('head', egg(top + V(s * .09 * k, 0, .02 * k), (.014, .022, .032))))
    for s, side in ((-1, 'L'), (1, 'R')):
        wr, fi = at('wrist' + side), at('fingers' + side)
        head.append(('wrist' + side, capsule(wr, fi, .032 * k, .030 * k)))
        for j in range(3):
            a = fi + V((j - 1) * .022, .008, 0); head.append(('fingers' + side, capsule(a, a + V((j - 1) * .006, .02, -.055), .013, .009)))
        head.append(('wrist' + side, capsule(wr + V(-s * .01, .02, -.02), wr + V(-s * .03, .055, -.06), .014, .010)))
    g.skin('skin', .0075, head, k=.012, tone=paint(*skin, .08), keep=.14)
    eyes = [('head', egg(top + V(s * .031 * k, .088 * k, .048 * k), (.011, .009, .007))) for s in (-1, 1)]
    g.skin('dark', .004, eyes, k=.002, tone=paint(.05, .04, .04, 0.), keep=.12)
    crown = [('head', egg(top + V(0, -.022 * k, .075 * k), (.097 * k, .098 * k, .082 * k)))]
    g.skin('hair', .009, crown, k=.02, rough=.008, tone=paint(*hair, .3), cuts=[egg(top + V(0, .085 * k, .02 * k), (.10, .075, .085))], keep=.12)
    return g

def lamper():
    g = body(tall=1.82, wide=.86, leg=1.04, coat=(.19, .24, .22), legs=(.12, .11, .12), hem=.82)
    top = g.at('head'); wr = g.at('wristR')
    g.skin('cloth', .008, [('head', egg(top + V(0, 0, .135), (.12, .125, .045))), ('head', capsule(top + V(0, .08, .12), top + V(0, .17, .105), .045, .02))], k=.02, tone=paint(.30, .22, .16), keep=.1)
    pole = wr + V(0, .02, -.03)
    g.skin('wood', .008, [('wristR', capsule((pole[0], pole[1], .12), (pole[0], pole[1], 2.35), .018, .016))], k=.01, tone=paint(.38, .25, .14), keep=.1)
    g.skin('brass', .007, [('wristR', capsule((pole[0], pole[1], 2.35), (pole[0], pole[1] + .10, 2.44), .014, .012)), ('wristR', egg((pole[0], pole[1] + .10, 2.40), (.035, .035, .05)))], k=.01, keep=.12)
    return g

def singer():
    g = body(tall=1.76, wide=.92, coat=(.36, .10, .14), legs=(.30, .08, .11), hair=(.20, .08, .05), hem=.45, stoop=-.02)
    top = g.at('head')
    scarf = [('head', egg(top + V(0, -.035, .12), (.175, .14, .15))), ('neck', capsule(top + V(.06, -.09, .10), top + V(.24, -.14, -.10), .10, .08)),
             ('hang0', capsule(top + V(.24, -.14, -.10), top + V(.40, -.18, -.50), .08, .045)), ('hang1', capsule(top + V(.40, -.18, -.50), top + V(.46, -.20, -.86), .045, .012))]
    g.bone('hang0', 'chest', top + V(.24, -.14, -.10)); g.bone('hang1', 'hang0', top + V(.40, -.18, -.50))
    g.skin('cloth', .01, scarf, k=.05, rough=.005, tone=paint(.66, .46, .14), cuts=[egg(top + V(0, .09, .035), (.092, .10, .11))], keep=.12)
    return g

def cook():
    g = body(tall=1.62, wide=1.28, belly=.17, arm=.98, coat=(.55, .50, .42), legs=(.22, .16, .12), hair=(.30, .27, .25), hem=.62)
    for s, side in ((-1, 'L'), (1, 'R')):
        sh, el, wr = g.at('shoulder' + side), g.at('elbow' + side), g.at('wrist' + side)
        g.skin('skin', .009, [('shoulder' + side, capsule(sh + (el - sh) * .55, el, .078, .066)), ('elbow' + side, capsule(el, wr, .066, .040))], k=.02, tone=paint(.68, .46, .36, .08), keep=.12)
    hips = g.at('hips')
    g.bone('hang0', 'hips', (0, .22, hips[2] - .02))
    g.skin('cloth', .009, [('spine', capsule((0, .225, hips[2] + .20), (0, .245, hips[2] - .02), .045, .07)), ('hang0', capsule((0, .22, hips[2] - .02), (0, .20, hips[2] - .36), .07, .09))], k=.04,
           rough=.004, tone=lambda p, n: V(.80, .76, .68) * np.clip(.9 + .25 * fbm(p * 9, 2), .7, 1.1)[:, None], keep=.1)
    wr = g.at('wristR')
    g.skin('iron', .007, [('wristR', capsule(wr + V(0, .03, -.02), wr + V(0, .07, -.36), .012, .012)), ('wristR', egg(wr + V(0, .08, -.39), (.055, .055, .035)))], k=.01,
           cuts=[egg(wr + V(0, .08, -.365), (.043, .043, .028))], keep=.12)
    return g

def postman():
    g = body(tall=1.50, wide=.90, leg=.94, coat=(.14, .20, .38), legs=(.11, .12, .18), hair=(.10, .07, .05))
    top = g.at('head'); hips = g.at('hips')
    g.skin('cloth', .008, [('head', egg(top + V(0, 0, .14), (.10, .105, .06))), ('head', capsule(top + V(0, .07, .12), top + V(0, .14, .11), .04, .016))], k=.02, tone=paint(.10, .14, .30), keep=.12)
    g.skin('leather', .009, [('hips', egg((-.27, -.02, hips[2] + .02), (.085, .17, .16)))], k=.01, tone=paint(.36, .20, .10), keep=.1)
    chest = g.at('chest')
    strap = [('chest', capsule((.15, .12, chest[2] + .16), (-.10, .17, chest[2] - .02), .020, .020)), ('spine', capsule((-.10, .17, chest[2] - .02), (-.25, .05, hips[2] + .15), .020, .020)),
             ('chest', capsule((.15, .12, chest[2] + .16), (.13, -.13, chest[2] + .10), .020, .020)), ('spine', capsule((.13, -.13, chest[2] + .10), (-.24, -.07, hips[2] + .15), .020, .020))]
    g.skin('leather', .008, strap, k=.008, tone=paint(.28, .15, .08), keep=.1)
    g.skin('letter', .006, [('hips', egg((-.29, .08, hips[2] + .17), (.015, .06, .075))), ('hips', egg((-.27, -.01, hips[2] + .19), (.012, .055, .08)))], k=.004, tone=paint(.85, .81, .70), keep=.14)
    return g

def tailor():
    g = body(tall=1.68, wide=.98, coat=(.24, .30, .26), legs=(.24, .30, .26), hair=(.42, .38, .34), hem=.36, stoop=.05)
    top = g.at('head'); neck = g.at('neck')
    g.skin('hair', .008, [('head', egg(top + V(0, -.11, .05), (.062, .058, .062)))], k=.01, rough=.004, tone=paint(.42, .38, .34), keep=.12)
    tape = []
    for s in (-1, 1):
        pts = [neck + V(0, -.07, .03), neck + V(s * .075, 0, .02), neck + V(s * .085, .13, -.14), neck + V(s * .08, .15, -.48)]
        tail = 'hang0' if s < 0 else 'hang1'; g.bone(tail, 'chest', pts[2])
        tape += [('neck' if i == 0 else 'chest' if i == 1 else tail, capsule(a, b, .013, .013)) for i, (a, b) in enumerate(zip(pts, pts[1:]))]
    g.skin('tape', .006, tape, k=.004, tone=paint(.90, .74, .22, .05), keep=.14)
    pins = [('head', capsule(top + V(s * .015, .095, -.02), top + V(s * .045, .15, -.035), .004, .004)) for s in (-1, 0, 1)]
    g.skin('iron', .003, pins, k=.001, keep=.2)
    chest = g.at('chest')
    a, b = V(-.34, -.19, chest[2] - .42), V(.30, -.19, chest[2] + .62)
    g.skin('cloth', .009, [('chest', capsule(a, b, .075, .075))], k=.01, tone=paint(.62, .20, .14), keep=.1)
    g.skin('wood', .007, [('chest', capsule(a - (b - a) * .09, b + (b - a) * .09, .022, .022))], k=.004, tone=paint(.38, .25, .14), keep=.14)
    return g

def roper():
    g = body(tall=1.80, wide=1.16, coat=(.30, .20, .13), legs=(.17, .15, .14), hair=(.07, .05, .04), skin=(.55, .37, .27))
    chest = g.at('chest'); sh = g.at('shoulderL')
    coil = []
    for i in range(4):
        c = (sh[0] + .015 * i - .12, 0, chest[2] + .03 - .012 * i)
        a = np.linspace(0, 6.2832, 19); r = .34 - .016 * i
        pts = [V(c[0] + np.sin(t) * r * .45, c[1] + np.sin(t) * .02 + np.cos(t) * r * .80, c[2] + np.sin(t) * r) for t in a]
        coil += [('chest', capsule(p, q, .022, .022)) for p, q in zip(pts, pts[1:])]
    g.skin('rope', .0085, coil, k=.006, tone=paint(.56, .45, .27, .3), keep=.1)
    for side in 'LR':
        wr, fi = g.at('wrist' + side), g.at('fingers' + side)
        g.skin('burn', .006, [('wrist' + side, egg((wr + fi) * .5 + V(0, .028, 0), (.026, .014, .036)))], k=.004, tone=paint(.42, .14, .10, .3), keep=.2)
    return g

def argyro():
    g = body(tall=1.48, wide=1.30, belly=.14, arm=.96, leg=.90, coat=(.27, .16, .30), legs=(.16, .12, .14), hair=(.62, .60, .58), hem=.42, stoop=.06)
    top = g.at('head'); hips = g.at('hips')
    g.skin('hair', .008, [('head', egg(top + V(0, -.085, .135), (.065, .065, .055)))], k=.01, rough=.004, tone=paint(.62, .60, .58), keep=.12)
    for s, side in ((-1, 'L'), (1, 'R')):  # the heavy pockets of her cardigan
        g.skin('coat', .009, [('thigh' + side, egg((s * .19, .10, hips[2] - .09), (.085, .065, .11)))], k=.01, tone=paint(.33, .20, .35), keep=.1)
    wl, wr = g.at('wristL'), g.at('wristR')
    basket = [('wristL', egg(wl + V(0, .03, -.27), (.17, .13, .11)))]
    g.skin('wicker', .009, basket, k=.01, rough=.008, tone=paint(.55, .38, .16, .45), cuts=[egg(wl + V(0, .03, -.17), (.145, .11, .085))], keep=.12)
    handle = [('wristL', capsule(wl + V(np.cos(a) * .15, .03, -.19 + np.sin(a) * .17), wl + V(np.cos(b) * .15, .03, -.19 + np.sin(b) * .17), .012, .012)) for a, b in zip(np.linspace(0, 3.1416, 10), np.linspace(0, 3.1416, 10)[1:])]
    g.skin('wicker', .007, handle, k=.004, tone=paint(.45, .30, .12), keep=.12)
    g.skin('brass', .006, [('wristR', capsule(wr + V(0, .03, -.01), wr + V(0, .05, -.09), .008, .008)), ('wristR', capsule(wr + V(0, .05, -.09), wr + V(0, .05, -.11), .045, .050)),
                           ('wristR', capsule(wr + V(0, .05, -.23), wr + V(0, .05, -.25), .052, .048))], k=.006, keep=.15)
    g.skin('glow', .006, [('wristR', egg(wr + V(0, .05, -.17), (.036, .036, .052)))], k=.004, keep=.14)
    return g

def keeper():
    g = body(tall=1.66, wide=1.20, belly=.19, coat=(.62, .56, .46), legs=(.10, .09, .09), hair=(.06, .04, .03), hem=.90)
    top = g.at('head'); hips = g.at('hips'); sh = g.at('shoulderL'); wl = g.at('wristL')
    g.bone('hang0', 'hips', (0, .22, hips[2] - .02)); g.bone('hang1', 'chest', sh + V(.02, .03, .06))
    g.skin('cloth', .007, [('spine', egg((0, .235, hips[2] + .05), (.135, .024, .14))), ('hang0', egg((0, .20, hips[2] - .23), (.165, .022, .23)))], k=.05,
           rough=.003, tone=paint(.46, .55, .62, .25), keep=.12)
    towel = [('hang1', capsule(sh + V(.02, .11, -.22), sh + V(.02, .02, .07), .045, .05)), ('chest', capsule(sh + V(.02, .02, .07), sh + V(.02, -.13, -.10), .05, .04))]
    g.skin('cloth', .008, towel, k=.03, tone=paint(.84, .80, .72, .1), keep=.12)
    g.skin('hair', .006, [('head', capsule(top + V(-.05, .095, -.012), top + V(.05, .095, -.012), .014, .014))], k=.004, tone=paint(.06, .04, .03), keep=.2)
    for i in range(2):
        cup = wl + V(.02 - .085 * i, .07, -.02)
        g.skin('china', .0045, [('wristL', capsule(cup, cup + V(0, 0, .06), .028, .036))], k=.003, cuts=[egg(cup + V(0, 0, .065), (.028, .028, .026))], tone=paint(.90, .88, .82, .05), keep=.2)
    return g

def lender():
    g = body(tall=1.92, wide=.78, arm=1.06, leg=1.08, coat=(.10, .10, .11), legs=(.09, .09, .10), hair=(.30, .29, .28), skin=(.62, .50, .42), hem=.34)
    top = g.at('head'); chest = g.at('chest'); neck = g.at('neck')
    # the buttons start one hole too high, so the last has none and one side of the collar stands up
    buttons = [('chest' if i < 3 else 'spine', egg((.012 + .006 * i, .132 - .004 * abs(i - 2), chest[2] + .15 - .11 * i), (.021, .012, .021))) for i in range(5)]
    g.skin('brass', .004, buttons, k=.002, keep=.2)
    g.skin('coat', .007, [('chest', capsule(neck + V(.05, .06, -.04), neck + V(.11, .07, .09), .034, .012))], k=.006, tone=paint(.13, .13, .14), keep=.14)
    wl = g.at('wristL')
    g.skin('leather', .006, [('wristL', capsule(wl + V(0, .05, -.01), wl + V(0, .05, -.21), .052, .052))], k=.004, tone=paint(.30, .08, .07), keep=.14)
    g.skin('letter', .005, [('wristL', egg(wl + V(.0, .095, -.11), (.045, .012, .085)))], k=.002, tone=paint(.86, .82, .70), keep=.2)
    g.skin('dark', .004, [('head', capsule(top + V(s * .055, .093, .05), top + V(s * .012, .093, .05), .004, .004)) for s in (-1, 1)], k=.001, tone=paint(.05, .04, .04, 0.), keep=.2)
    return g

def chin(g):
    top = g.at('head')
    g.skin('skin', .006, [('head', egg(top + V(0, .072, -.040), (.040, .034, .030)))], k=.006, tone=paint(.59, .42, .32, .08), keep=.2)

def carrier():
    g = body(tall=1.74, wide=1.22, coat=(.16, .22, .20), legs=(.19, .15, .12), hair=(.16, .12, .10), skin=(.58, .41, .31), hem=.86, stoop=.04)
    top = g.at('head'); el = g.at('elbowL'); hips = g.at('hips')
    g.skin('cloth', .008, [('head', egg(top + V(0, -.005, .115), (.105, .11, .06)))], k=.01, tone=paint(.12, .13, .15), keep=.12)
    box = [('chest', capsule((-.31, -.08, el[2] + .02), (-.31, .15, el[2] + .02), .085, .085))]
    g.skin('wood', .008, box, k=.004, rough=.003, tone=paint(.44, .29, .15, .4), keep=.12)
    g.skin('iron', .004, [('chest', capsule((-.31, y, el[2] + .11), (-.31, y + .012, el[2] + .11), .014, .014)) for y in (-.05, .11)], k=.002, keep=.2)
    chin(g)
    return g

def daughter():
    g = body(tall=1.64, wide=.96, coat=(.20, .30, .38), legs=(.14, .12, .13), hair=(.16, .12, .10), skin=(.60, .43, .33), hem=.52)
    top = g.at('head')
    g.skin('hair', .008, [('head', egg(top + V(0, -.10, .03), (.075, .07, .09)))], k=.02, rough=.004, tone=paint(.16, .12, .10), keep=.12)
    for s, side in ((-1, 'L'), (1, 'R')):
        wr = g.at('wrist' + side)
        g.skin('wicker', .009, [('wrist' + side, egg(wr + V(0, .03, -.30), (.12, .10, .13)))], k=.01, rough=.007, tone=paint(.50, .36, .18, .4), cuts=[egg(wr + V(0, .03, -.17), (.10, .085, .07))], keep=.12)
        g.skin('rope', .006, [('wrist' + side, capsule(wr + V(0, .03, -.04), wr + V(d, .03, -.22), .009, .009)) for d in (-.08, .08)], k=.003, tone=paint(.52, .42, .25), keep=.2)
        g.skin('cloth', .007, [('wrist' + side, egg(wr + V(s * .02, .03, -.20), (.055, .05, .045)))], k=.01, tone=paint(.66, .50, .22) if side == 'L' else paint(.34, .44, .20), keep=.14)
    chin(g)  # her father's
    return g

PEOPLE = {'keeper': keeper, 'lender': lender, 'carrier': carrier, 'daughter': daughter, 'lamper': lamper, 'singer': singer, 'cook': cook, 'postman': postman, 'tailor': tailor, 'roper': roper, 'argyro': argyro}

if __name__ == '__main__':
    import os, sys
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Client', 'Assets', 'Gorge', 'Cast', 'Resources', 'Cast')
    os.makedirs(out, exist_ok=True)
    for name in sys.argv[1:] or PEOPLE:
        g = PEOPLE[name](); g.save(os.path.join(out, name + '.bytes'))
        print(name, g.triangles(), 'triangles,', round(os.path.getsize(os.path.join(out, name + '.bytes')) / 1024), 'KB')
