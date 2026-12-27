"""Ilias, fourth step: paint. The parts are joined into three sheets (skin, cloth, things), unfolded, and every sheet is painted by code and baked: colour, relief, and a mask (R rough, G hollow, B metal, A how much light comes through).
blender -b ilias_3_things.blend --python ilias_paint.py -- out_folder join        joins, unfolds and saves ilias_4_joined.blend
blender -b ilias_4_joined.blend --python ilias_paint.py -- out_folder bake Skin colour 2048   one picture; several can run at once"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import *
import numpy as np, time
A = sys.argv[sys.argv.index('--') + 1:]; OUT, WHAT = A[0], A[1]
SHEETS = {'Skin': ['Body'], 'Hair': ['Moustache', 'Brows', 'Tufts'], 'Cloth': ['Coat', 'Trousers', 'Pullover', 'Scarf', 'Cap', 'Brim', 'Gloves', 'Pockets', 'Flaps', 'Piping', 'Patch A', 'Patch B', 'Stitches', 'Straps'], 'Things': ['Rack', 'Lashings', 'Boots', 'Soles', 'Laces', 'Buttons']}
NOOK = {'NookWood': ['Plank', 'PlankPale', 'PlankDark', 'PaintTeal', 'PaintRed', 'PaintOchre', 'Shingle'], 'NookThings': ['Rope', 'Iron', 'Tin', 'Brass', 'Canvas', 'Linen', 'WoolRed', 'WoolOchre', 'Straw', 'Chalk'], 'NookRock': ['Rock']}
SOLO = ['Pole', 'Pole end'] + [f'Lamp {i}' for i in range(1, 6)]

class Nodes:
    """Arithmetic on pictures: every value is a socket, or a plain number."""
    def __init__(s, tree): s.t = tree; s.n = tree.nodes; s.l = tree.links
    def put(s, sock, v):
        if hasattr(v, 'is_output'): s.l.new(v, sock)
        elif isinstance(v, (tuple, list)) and len(v) == 3 and len(getattr(sock, 'default_value', (0,) * 3)) == 4: sock.default_value = (*v, 1)
        else: sock.default_value = v
    def m(s, op, a, b=0., c=0., clamp=False):
        n = s.n.new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b, c)): s.put(n.inputs[i], v)
        return n.outputs[0]
    def add(s, a, b): return s.m('ADD', a, b)
    def sub(s, a, b): return s.m('SUBTRACT', a, b)
    def mul(s, *v):
        r = v[0]
        for x in v[1:]: r = s.m('MULTIPLY', r, x)
        return r
    def sat(s, a): return s.m('ADD', a, 0., clamp=True)
    def step(s, a, b, x):
        n = s.n.new('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'; s.put(n.inputs['Value'], x); s.put(n.inputs['From Min'], a); s.put(n.inputs['From Max'], b); return n.outputs[0]
    def mix(s, k, a, b, kind='MIX'):
        n = s.n.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = kind; s.put(n.inputs[0], k); s.put(n.inputs[6], a); s.put(n.inputs[7], b); return n.outputs[2]
    def xyz(s, v): n = s.n.new('ShaderNodeSeparateXYZ'); s.l.new(v, n.inputs[0]); return n.outputs
    def vec(s, x, y, z): n = s.n.new('ShaderNodeCombineXYZ'); [s.put(n.inputs[i], v) for i, v in enumerate((x, y, z))]; return n.outputs[0]
    def noise(s, at, scale, detail=3, rough=.55, bend=0.): n = s.n.new('ShaderNodeTexNoise'); s.l.new(at, n.inputs['Vector']); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = detail; n.inputs['Roughness'].default_value = rough; n.inputs['Distortion'].default_value = bend; return n.outputs[0]
    def cells(s, at, scale, kind='F1'): n = s.n.new('ShaderNodeTexVoronoi'); s.l.new(at, n.inputs['Vector']); n.feature = kind; n.inputs['Scale'].default_value = scale; return n.outputs
    def far(s, p, c): n = s.n.new('ShaderNodeVectorMath'); n.operation = 'DISTANCE'; s.l.new(p, n.inputs[0]); n.inputs[1].default_value = c; return n.outputs['Value']
    def scale(s, p, k): n = s.n.new('ShaderNodeVectorMath'); n.operation = 'MULTIPLY'; s.l.new(p, n.inputs[0]); n.inputs[1].default_value = k; return n.outputs[0]

# colour of a stuff: hollow, middle, lit; then what is special about it
STUFF = {'Coat': ('wool', (.018, .034, .046), (.055, .098, .112), (.145, .205, .205)), 'Pockets': ('wool', (.016, .030, .042), (.048, .088, .102), (.135, .19, .19)), 'Trousers': ('stripe', (.022, .014, .013), (.082, .056, .042), (.18, .13, .095)),
         'Pullover': ('knit', (.13, .055, .018), (.40, .235, .075), (.66, .45, .19)), 'Scarf': ('knit', (.17, .022, .012), (.55, .115, .030), (.80, .29, .085)), 'Cap': ('check', (.022, .016, .016), (.085, .066, .058), (.20, .165, .135)), 'Glove': ('knit', (.028, .026, .020), (.10, .095, .068), (.22, .205, .15)),
         'Trim': ('wool', (.010, .012, .016), (.034, .038, .044), (.10, .105, .11)), 'PatchA': ('check', (.12, .07, .02), (.38, .25, .095), (.58, .43, .20)), 'PatchB': ('stripe', (.09, .016, .014), (.27, .062, .045), (.45, .15, .10)), 'Thread': ('plain', (.20, .15, .08), (.62, .52, .34), (.80, .72, .52)), 'Leather': ('leather', (.030, .013, .009), (.115, .055, .030), (.27, .15, .085)),
         'Boot': ('leather', (.022, .010, .008), (.088, .040, .022), (.25, .135, .075)), 'Iron': ('metal', (.012, .012, .014), (.045, .046, .050), (.13, .12, .11)), 'Rope': ('rope', (.09, .055, .025), (.34, .25, .14), (.56, .45, .28)), 'Wood': ('wood', (.035, .018, .012), (.17, .098, .055), (.34, .23, .145)), 'Brass': ('metal', (.075, .035, .010), (.42, .25, .075), (.75, .52, .22)),
         'Plank': ('wood', (.040, .026, .020), (.165, .118, .082), (.36, .285, .205)), 'PlankPale': ('wood', (.060, .046, .038), (.245, .195, .150), (.47, .40, .31)), 'PlankDark': ('wood', (.018, .013, .012), (.075, .052, .040), (.19, .145, .11)), 'Shingle': ('wood', (.022, .022, .026), (.095, .092, .094), (.25, .235, .215)), 'Straw': ('hair', (.12, .07, .02), (.42, .29, .10), (.68, .52, .24)),
         'PaintTeal': ('painted', (.012, .040, .046), (.050, .150, .150), (.155, .33, .30)), 'PaintRed': ('painted', (.07, .010, .008), (.27, .050, .028), (.50, .15, .075)), 'PaintOchre': ('painted', (.09, .042, .010), (.38, .205, .050), (.62, .42, .15)),
         'Tin': ('metal', (.020, .022, .026), (.12, .125, .130), (.30, .30, .29)), 'Canvas': ('sail', (.13, .095, .06), (.47, .38, .26), (.72, .64, .48)), 'Linen': ('plain', (.15, .125, .11), (.52, .46, .38), (.80, .75, .65)), 'WoolRed': ('knit', (.10, .012, .010), (.38, .06, .035), (.60, .19, .11)), 'WoolOchre': ('knit', (.13, .06, .012), (.44, .26, .06), (.70, .50, .18)), 'Chalk': ('plain', (.45, .43, .40), (.70, .68, .63), (.85, .84, .80)),
         'Rock': ('rock', (.020, .022, .030), (.095, .094, .102), (.235, .225, .215)), 'Hair': ('hair', (.20, .17, .15), (.56, .53, .48), (.86, .84, .79)), 'Body': ('skin', (.24, .075, .055), (.60, .335, .235), (.80, .55, .42))}

def build(m, name):
    """Returns the sockets for colour, height of the relief, and the mask."""
    kind, dark, mid, lit = STUFF[name]; m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = Nodes(t); g = t.nodes.new('ShaderNodeNewGeometry'); tc = t.nodes.new('ShaderNodeTexCoord'); P = tc.outputs['Object']; x, y, z = N.xyz(P); u, v, _ = N.xyz(uvs(t, 'UVMap')); up = N.xyz(g.outputs['Normal'])[2]
    ao = t.nodes.new('ShaderNodeAmbientOcclusion'); ao.samples = 8; ao.inputs['Distance'].default_value = .09; hollow = ao.outputs['AO']; wide = t.nodes.new('ShaderNodeAmbientOcclusion'); wide.samples = 8; wide.inputs['Distance'].default_value = .35; point = g.outputs['Pointiness']
    # broad strokes: noise pulled long and bent, cut into flat steps so that it reads as a brush
    slant = N.vec(N.add(N.mul(x, .8), N.mul(z, .35)), y, N.sub(N.mul(z, .55), N.mul(x, .25))); wet = N.noise(slant, 11., 4, .6, 1.6); fleck = N.noise(slant, 42., 3, .6, .8); flat = N.m('SNAP', N.add(wet, N.mul(N.sub(fleck, .5), .35)), .07); tone = N.add(N.mul(wet, .45), N.mul(flat, .55))
    value = N.add(N.add(N.mul(N.sub(tone, .5), 1.5), .42), N.add(N.mul(up, .16), N.mul(N.sub(hollow, .75), .55))); edge = N.step(.515, .60, point); crease = N.step(.485, .42, point)
    height = N.mul(tone, .15); rough = .85; metal = 0.; thin = 0.; low = N.step(.95, .45, z); extra = []; own = g.outputs['Random Per Island']
    dye = None
    if kind in ('wool', 'check', 'stripe', 'plain'):
        turn = N.m('ARCTAN2', x, N.mul(y, -1.)); warp = N.m('SINE', N.mul(N.add(N.mul(turn, .22), N.mul(z, .7)), 1900.)); weft = N.m('SINE', N.mul(N.sub(N.mul(turn, .22), N.mul(z, .7)), 1900.)); weave = N.mul(warp, weft); fuzz = N.noise(P, 420., 2, .7); height = N.add(height, N.add(N.mul(weave, .10), N.mul(fuzz, .30))); value = N.add(value, N.add(N.mul(weave, .035), N.mul(N.sub(fuzz, .5), .22)))
        if kind == 'check': a = N.step(.80, .92, N.m('SINE', N.mul(turn, 24.))); b = N.step(.80, .92, N.m('SINE', N.mul(z, 150.))); value = N.add(value, N.mul(N.add(a, b), .16)); extra.append((N.mul(N.step(.93, .97, N.m('SINE', N.add(N.mul(turn, 12.), 1.))), .5), (.30, .07, .03)))
        if kind == 'stripe': value = N.add(value, N.mul(N.step(.86, .97, N.m('SINE', N.mul(x, 420.))), .22))
        if name in ('Coat', 'Trousers', 'Pockets'): extra += [(N.mul(low, N.step(.42, .62, N.noise(P, 7., 4, .65)), .60), (.115, .085, .055)), (N.mul(N.step(.70, .28, N.add(z, N.mul(N.noise(P, 5.), .3))), .55), (.05, .045, .04)), (N.mul(N.step(.58, .70, N.noise(P, 3.3, 3, .5, 1.)), .30), (.16, .17, .13))]
        rough = N.sub(.95, N.mul(edge, .15)); thin = .12
    if kind == 'knit':
        if name == 'Scarf': cu, cv = N.mul(u, 26.), N.mul(v, 26.)
        elif name == 'Glove': cu, cv = N.mul(N.add(x, y), 190.), N.mul(z, 190.)
        else: cu, cv = N.mul(N.m('ARCTAN2', x, N.mul(y, -1.)), 26.), N.mul(z, 112.)
        # a stocking stitch is a column of small v shapes
        fu = N.sub(N.m('FRACT', cu), .5); au = N.m('ABSOLUTE', fu); row = N.m('FRACT', N.sub(cv, N.mul(au, 1.3))); leg = N.mul(N.m('SINE', N.mul(row, 3.14159)), N.step(.0, .09, au), N.step(.5, .40, au)); height = N.add(height, N.mul(leg, 1.6)); value = N.add(value, N.mul(N.sub(leg, .55), .62)); fuzz = N.noise(P, 300., 2, .7); height = N.add(height, N.mul(fuzz, .3)); value = N.add(value, N.mul(N.sub(fuzz, .5), .25)); rough = .95; thin = .2
        if name == 'Scarf': s_ = N.m('FRACT', N.mul(v, .62)); extra += [(N.mul(N.step(.60, .61, s_), N.step(.74, .73, s_)), (.62, .36, .10)), (N.mul(N.step(.80, .81, s_), N.step(.88, .87, s_)), (.10, .075, .085))]
        if name == 'Pullover': b = N.step(.55, .75, N.m('SINE', N.mul(z, 38.))); extra.append((N.mul(b, .55), (.30, .10, .035)))
    if kind == 'leather': crack = N.cells(P, 95., 'DISTANCE_TO_EDGE')[0]; c = N.step(.0, .05, crack); height = N.add(height, N.mul(c, .25)); value = N.add(value, N.mul(N.sub(c, 1.), .22)); rough = N.sub(N.add(.50, N.mul(fleck, .25)), N.mul(edge, .15)); extra.append((N.mul(edge, .7), (.40, .25, .15))); extra.append((N.mul(N.step(.14, .03, z), N.step(.35, .6, N.noise(P, 14.)), .6), (.16, .12, .08)))
    if kind == 'rock':
        bed = N.noise(N.scale(P, (.8, .8, 5.)), 1.6, 5, .6, .8); crack = N.step(.0, .045, N.cells(N.scale(P, (1.6, 1.6, .8)), 1.5, 'DISTANCE_TO_EDGE')[0]); grit = N.noise(P, 26., 5, .7); height = N.add(N.mul(grit, 2.2), N.mul(crack, 1.)); value = N.add(N.add(value, N.mul(N.sub(bed, .5), .9)), N.add(N.mul(N.sub(grit, .5), .5), N.mul(N.sub(crack, 1.), .25))); moss = N.mul(N.step(.15, .60, up), N.step(.40, .58, N.noise(P, 3., 4, .65))); extra += [(N.mul(moss, .85), (.085, .115, .030)), (N.mul(N.step(.60, .70, N.noise(N.scale(P, (3., 3., .35)), 1.8, 4, .6)), .5), (.030, .034, .044)), (N.mul(N.step(.62, .72, N.noise(P, 5., 3, .6)), .35), (.30, .27, .20))]; rough = .88
    if kind == 'sail':
        s_ = N.step(.46, .54, N.m('PINGPONG', N.mul(u, 5.5), 1.)); weave = N.mul(N.m('SINE', N.mul(u, 2600.)), N.m('SINE', N.mul(v, 1700.))); value = N.add(value, N.mul(weave, .05)); height = N.add(height, N.mul(weave, .2)); extra += [(N.mul(s_, N.sub(.92, N.mul(N.step(.5, .75, wet), .5))), (.36, .085, .045)), (N.mul(N.step(.52, .66, N.noise(P, 4., 4, .6)), .45), (.16, .13, .09))]; rough = .95; thin = .55
    if kind == 'plain': value = N.add(value, .06); thin = .35
    if kind in ('wood', 'painted') and name != 'Wood':
        turnd = N.add(N.mul(u, 1.), N.mul(own, 37.)); grain = N.noise(N.vec(N.mul(turnd, 7.), N.add(N.mul(v, 1.1), N.mul(own, 19.)), 0.), 5., 5, .68, 1.1); fine = N.noise(N.vec(N.mul(turnd, 60.), N.mul(v, 3.), 0.), 5., 3, .6); ring_ = N.m('SINE', N.mul(grain, 46.)); wv = N.add(N.mul(N.sub(grain, .5), 1.3), N.add(N.mul(ring_, .10), N.mul(N.sub(fine, .5), .55))); height = N.add(height, N.add(N.mul(ring_, .30), N.mul(fine, 1.2))); split = N.step(.0, .012, N.m('ABSOLUTE', N.sub(N.noise(N.vec(N.mul(turnd, 3.), N.mul(v, .35), 7.), 4., 2, .5), .5))); rough = .82; bright = N.mul(N.sub(own, .5), .55)
        if kind == 'painted':
            chip = N.add(N.add(N.noise(N.vec(N.mul(turnd, 3.), N.mul(v, 1.6), 3.), 6., 5, .72), N.mul(edge, .30)), N.mul(N.step(.35, .02, z), .16)); off = N.step(.560, .575, chip); lip = N.mul(N.step(.535, .560, chip), N.sub(1., off)); value = N.add(N.add(value, N.mul(bright, .8)), N.mul(N.sub(fine, .5), .25)); w_ = N.sat(N.add(.40, wv)); wood = N.mix(w_, (.045, .032, .026), (.33, .26, .19)); extra.append((N.mul(lip, .7), tuple(min(1, q * 1.6) for q in lit))); extra.append((off, wood)); height = N.add(height, N.mul(N.sub(1., off), .9)); rough = N.sub(.80, N.mul(N.sub(1., off), .22))
        else: value = N.add(N.add(value, wv), bright); height = N.add(height, N.mul(split, 1.5)); extra.append((N.mul(N.sub(1., split), .75), (.020, .014, .012)))
        if name == 'Shingle': extra += [(N.mul(N.step(.50, .66, N.noise(P, 4.2, 4, .65)), N.step(.2, .7, up), .85), (.095, .125, .035)), (N.mul(N.step(.86, .90, own), .5), (.27, .16, .09))]
        extra += [(N.mul(N.step(.30, .0, z), N.step(.40, .62, N.noise(P, 5., 4, .6)), .55 if kind == 'painted' else .0), (.055, .062, .030)), (N.mul(N.step(.60, .75, N.noise(N.vec(N.mul(turnd, 9.), N.mul(v, .5), 5.), 3., 3, .6)), .35), (.055, .05, .05))]
    elif kind == 'wood': grain = N.noise(N.vec(N.mul(u, 9.), N.mul(v, .9), N.mul(x, 3.)), 6., 5, .7, .7); knot = N.step(.70, .78, N.noise(P, 16.)); height = N.add(height, N.mul(grain, 1.5)); value = N.add(value, N.mul(N.sub(grain, .5), 1.1)); extra += [(N.mul(knot, .8), (.045, .02, .013)), (N.mul(edge, .45), (.46, .35, .24))]; rough = .72
    if kind == 'rope': tw = N.m('SINE', N.mul(N.add(u, N.mul(v, 3.)), 6.2832 * 2.)); height = N.add(height, N.mul(tw, .7)); value = N.add(value, N.mul(tw, .28)); rough = .95
    if kind == 'metal': rough = N.add(.28, N.mul(N.step(.35, .75, wet), .35)); metal = 1.; green = N.mul(N.step(.62, .74, N.noise(P, 26., 4, .65)), N.sub(1., N.mul(edge, .9))); extra += [(N.mul(green, .65), (.10, .24, .19) if name == 'Brass' else (.24, .085, .03)), (N.mul(edge, .6), (.95, .72, .36) if name == 'Brass' else (.24, .23, .22))]; metal = N.sub(1., N.mul(green, .7))
    if kind == 'hair': st = N.noise(N.vec(N.mul(u, 1.), N.mul(v, .10), N.mul(x, 2.)), 26., 3, .6); height = N.add(height, N.mul(st, 1.4)); value = N.add(value, N.add(N.mul(N.sub(st, .5), .9), N.mul(N.sub(v, .45), .55))); extra.append((N.mul(N.step(.052, .012, N.far(N.scale(P, (1., .35, 1.)), (0, -.06, 1.575))), .55), (.62, .40, .16))); rough = .62; thin = .35
    if kind == 'skin':
        warm = lambda c, r0, r1, k: N.mul(N.step(r1, r0, N.far(P, c)), k); red = (.62, .13, .085); body = bpy.data.objects['Skin']; q = np.array([v_.co for v_ in body.data.vertices]); nose = q[(np.abs(q[:, 0]) < .03) & (q[:, 2] > 1.56) & (q[:, 2] < 1.70)]; nose = nose[np.argmin(nose[:, 1])]; ears = q[(q[:, 2] > 1.60) & (q[:, 2] < 1.74)]; ear = ears[np.argmax(ears[:, 0])]
        value = N.add(N.mul(value, .55), .30); pores = N.noise(P, 520., 2, .6); lines = N.noise(N.scale(P, (1., 1., 5.)), 55., 3, .6, .6); height = N.add(N.mul(tone, .06), N.add(N.mul(pores, .22), N.mul(lines, .16))); br = N.add(.55, N.mul(N.sub(wet, .5), 1.4))
        extra += [(N.mul(warm(tuple(nose), .012, .062, .80), br), red), (N.mul(N.add(warm((.078, -.095, 1.622), .010, .060, .62), warm((-.078, -.095, 1.622), .010, .060, .62)), br), red), (N.add(warm((ear[0], ear[1], ear[2]), .010, .055, .62), warm((-ear[0], ear[1], ear[2]), .010, .055, .62)), (.64, .17, .11)),
                  (N.add(N.mul(N.step(.036, .020, N.far(P, (.0545, -.128, 1.687))), .42), N.mul(N.step(.036, .020, N.far(P, (-.0545, -.128, 1.687))), .42)), (.36, .115, .115)), (N.mul(N.step(1.575, 1.52, z), N.step(-.02, -.08, y), .45, N.add(.4, N.mul(fleck, .8))), (.40, .33, .31)), (N.mul(N.step(.62, .70, N.noise(P, 60., 2, .5)), N.step(1.70, 1.78, z), .5), (.36, .16, .09)), (N.mul(crease, .55), (.26, .06, .05)), (N.mul(N.step(1.15, 1.0, z), N.step(.45, .62, wet), .5), (.60, .16, .11))]
        rough = N.sub(.58, N.mul(N.add(warm(tuple(nose), .01, .05, .22), warm((0, -.12, 1.78), .02, .08, .08)), 1.)); thin = N.add(.35, N.add(warm(ear, .02, .06, .5), warm((-ear[0], ear[1], ear[2]), .02, .06, .5)))
    value = N.sat(value); a = N.mix(N.step(0., .5, value), dark, mid); a = N.mix(N.step(.5, 1., value), a, lit)
    for k, c in extra: a = N.mix(N.sat(k), a, c if hasattr(c, 'is_output') else N.mix(value, tuple(q * .55 for q in c), tuple(min(1, q * 1.25) for q in c)))
    if kind != 'skin': a = N.mix(N.mul(edge, .40 if kind in ('wool', 'check', 'stripe') else .2), a, lit)
    # hollows go cool and deep, never grey
    shade = N.sat(N.add(N.mul(hollow, .75), N.mul(wide.outputs['AO'], .35))); a = N.mix(N.mul(N.sub(1., shade), .75), a, N.mix(1., a, (.38, .22, .30) if kind == 'skin' else (.24, .27, .42), 'MULTIPLY')); return N, a, height, (rough, shade, metal, thin)

def uvs(t, name): n = t.nodes.new('ShaderNodeUVMap'); n.uv_map = name; return n.outputs[0]

def sheet_of(obs, name, margin=.0016):
    for o in obs:
        if not o.data.uv_layers: o.data.uv_layers.new(name='UVMap')
        o.data.uv_layers[0].name = 'UVMap'
        if o.matrix_world != Matrix.Identity(4): active(o); bpy.ops.object.transform_apply()
    active(obs[0]); [o.select_set(True) for o in obs]; bpy.ops.object.join() if len(obs) > 1 else None; o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; a = o.data.uv_layers.new(name='Atlas'); o.data.uv_layers.active = a; t0 = time.time()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=margin, area_weight=.2, correct_aspect=True, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT'); o.data.uv_layers['Atlas'].active_render = True   # fetched anew: a layer held through edit mode points at freed memory
    print('SHEET', name, len(o.data.vertices), 'keys', len(o.data.shape_keys.key_blocks) if o.data.shape_keys else 0, 'groups', len(o.vertex_groups), 'mods', [m.type for m in o.modifiers], round(time.time() - t0, 1), 's')
def solo(names, first):
    # each keeps its own place, but all share one sheet: unfolded as one, then taken apart again
    where = {}; kids = {}; own = {}
    for n in names:
        o = bpy.data.objects[n]; o.data.uv_layers[0].name = 'UVMap'; where[n] = o.matrix_world.copy(); own[n] = dict(o.items()); kids[n] = [(c, c.matrix_world.copy()) for c in o.children if c.name.startswith('Light')]; o.data.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', [names.index(n)] * len(o.data.polygons))
    for n in names:
        bpy.data.objects[n].parent = None; bpy.data.objects[n].matrix_world = where[n]
        for c, _ in kids[n]: c.parent = None
    active(bpy.data.objects[names[0]]); [bpy.data.objects[n].select_set(True) for n in names]; bpy.ops.object.join(); one = bpy.context.view_layer.objects.active; one.data.uv_layers.active = one.data.uv_layers.new(name='Atlas'); one.data.uv_layers['Atlas'].active_render = True
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.002); bpy.ops.object.mode_set(mode='OBJECT'); base = one.matrix_world.copy(); one.name = 'One'; import bmesh
    for k, n in enumerate(names):
        me = one.data.copy(); me.name = n; o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(me); q = bm.faces.layers.int['part']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[q] != k], context='FACES'); bmesh.ops.transform(bm, matrix=where[n].inverted() @ base, verts=bm.verts); bm.to_mesh(me); bm.free(); me.uv_layers['Atlas'].active_render = True; me.uv_layers.active = me.uv_layers['Atlas']; o.matrix_world = where[n]
        for p_, v_ in own[n].items(): o[p_] = v_
        for c, m_ in kids[n]: bpy.context.view_layer.update(); c.parent = o; c.matrix_world = m_
    bpy.data.objects.remove(one)
SMALL = lambda: [o.name for o in bpy.data.objects if o.type == 'MESH' and (o.name.startswith('Lamp ') or o.name.startswith(('Lid ', 'Run legs')))]
if WHAT == 'nook':
    for sheet, parts in NOOK.items(): sheet_of([bpy.data.objects['N ' + p] for p in parts], sheet, .0012)
    solo(SMALL(), 0); r_ = bpy.data.objects['Run legs']; l_ = bpy.data.objects['Lamp Run']; m_ = r_.matrix_world.copy(); r_.parent = l_; r_.matrix_world = m_
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/nook_2.blend'))
elif WHAT == 'join':
    rig = bpy.data.objects['Rig']
    for sheet, parts in SHEETS.items(): sheet_of([bpy.data.objects[p] for p in parts], sheet)
    solo(SOLO, 0)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT + '/ilias_4_joined.blend'))
else:
    sheet, which, size = A[2], A[3], int(A[4]); obs = [bpy.data.objects[n] for n in SOLO] if sheet == 'Lamps' else [bpy.data.objects[n] for n in SMALL()] if sheet == 'NookLamps' else [bpy.data.objects[sheet]]; t0 = time.time(); im = bpy.data.images.new('b', size, size, alpha=which == 'mask', float_buffer=False); im.colorspace_settings.name = 'sRGB' if which == 'colour' else 'Non-Color'
    for m in {m for o in obs for m in o.data.materials}:
        N, col, height, (rough, shade, metal, thin) = build(m, m.name); t = m.node_tree; o_ = t.nodes.new('ShaderNodeOutputMaterial')
        if which == 'normal': b = t.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = .55; b.inputs['Distance'].default_value = .0016; t.links.new(height, b.inputs['Height']); d = t.nodes.new('ShaderNodeBsdfDiffuse'); t.links.new(b.outputs[0], d.inputs['Normal']); t.links.new(d.outputs[0], o_.inputs[0])
        else: e = t.nodes.new('ShaderNodeEmission'); N.put(e.inputs[0], col if which == 'colour' else N.vec(rough, shade, metal if which == 'mask' else thin)); t.links.new(e.outputs[0], o_.inputs[0])
        i = t.nodes.new('ShaderNodeTexImage'); i.image = im; t.nodes.active = i
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.cycles.samples = 1 if which == 'normal' else 4; s.cycles.use_denoising = False; s.render.bake.margin = 8; s.render.bake.use_clear = False; s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('BAKE_THREADS', '6'))
    for o in bpy.data.objects: o.hide_render = o not in obs and not (o.name in SHEETS and sheet != 'Lamps') and not (o.name in NOOK and sheet.startswith('Nook'))
    for o in obs:
        for m in o.modifiers: m.show_render = False
        active(o); bpy.ops.object.bake(type='NORMAL' if which == 'normal' else 'EMIT')
    im.filepath_raw = os.path.abspath(f'{OUT}/' + ('' if sheet.startswith('Nook') else 'ilias_') + f'{sheet}_{which}.png'); im.file_format = 'PNG'; im.save(); print('BAKED', sheet, which, size, round(time.time() - t0, 1), 's')
