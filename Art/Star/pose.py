"""Posing a figure by saying where things go: a hand here with the palm there, a foot flat on this spot. Used for every still and every keyed move."""
from common import *
import numpy as np
class Figure:
    def __init__(s, rig):
        s.r = rig; s.p = rig.pose.bones; b = rig.data.bones; s.rest = {x.name: x.matrix_local.copy() for x in b}
        s.palm = {}; s.across = {}
        for n in 'LR':
            y = s.rest['Hand' + n].to_3x3().col[1]; a = (b['Index1' + n].head_local - b['Pinky1' + n].head_local).normalized(); s.across[n] = a; t = b['Thumb3' + n].head_local - b['Hand' + n].head_local; q = a.cross(y).normalized(); inside = Vector((-1 if n == 'L' else 1, 0, -.2)); s.palm[n] = q if q.dot(inside) > 0 else -q
        s.clear()
    def clear(s):
        for x in s.p: x.rotation_mode = 'QUATERNION'; x.matrix_basis = Matrix.Identity(4)
        s.up()
    def up(s): bpy.context.view_layer.update()
    def turn(s, name, x=0, y=0, z=0):
        """Turns a bone about the figure's own axes, in degrees: x bows forward (+), y leans to his left (+), z looks to his left (+)."""
        q = Euler((math.radians(x), math.radians(y), math.radians(z)), 'ZXY' if False else 'XYZ').to_quaternion(); R = s.rest[name].to_quaternion(); b = s.p[name]; b.rotation_quaternion = (R.inverted() @ q @ R) @ b.rotation_quaternion
    def shift(s, name, v): R = s.rest[name].to_3x3(); s.p[name].location = R.inverted() @ Vector(v)
    def at(s, name): return s.p[name].head.copy()
    def put(s, name, y, z_from, z_to):
        """Lets the bone point along y, with the rest direction z_from now facing z_to."""
        y0 = s.rest[name].to_3x3().col[1].normalized(); y = Vector(y).normalized(); f = lambda a, n: (lambda t: Matrix((a, t, a.cross(t))).transposed())((n - a * n.dot(a)).normalized()); M = f(y, Vector(z_to)) @ f(y0, Vector(z_from)).inverted() @ s.rest[name].to_3x3(); m = M.to_4x4(); m.translation = s.p[name].head; s.p[name].matrix = m; s.up()
    def limb(s, a, b, goal, bend):
        """Two bones reach a goal; the joint between them goes towards bend."""
        A = s.p[a].head.copy(); l1 = s.r.data.bones[a].length; l2 = s.r.data.bones[b].length; G = Vector(goal); d = G - A; L = min(d.length, (l1 + l2) * .999); d.normalize(); q = Vector(bend); q = (q - d * q.dot(d)).normalized(); c = (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L); c = max(-1, min(1, c)); J = A + d * l1 * c + q * l1 * math.sqrt(1 - c * c); E = A + d * L; rest = q
        for n, to in ((a, J), (b, E)):
            y0 = s.p[n].matrix.to_3x3().col[1].normalized(); y = (to - s.p[n].head).normalized(); M = y0.rotation_difference(y).to_matrix() @ s.p[n].matrix.to_3x3(); m = M.to_4x4(); m.translation = s.p[n].head; s.p[n].matrix = m; s.up()
    def hand(s, n, wrist, fingers, palm, elbow):
        s.limb('UpperArm' + n, 'LowerArm' + n, wrist, elbow); s.put('Hand' + n, fingers, s.palm[n], palm)
    def curl(s, n, which, *deg):
        """Bends a finger into the palm, joint by joint."""
        a = s.across[n]; y = s.rest['Hand' + n].to_3x3().col[1]; sg = 1 if a.cross(y).dot(s.palm[n]) > 0 else -1
        for k, d in enumerate(deg):
            b = f'{which}{k + 1}{n}'; R = s.rest[b].to_quaternion(); s.p[b].rotation_quaternion = R.inverted() @ Quaternion(a, math.radians(d * sg)) @ R
    def fist(s, n, deg=(60, 75, 45), thumb=(10, 25, 25), but=()):
        for f in ('Index', 'Middle', 'Ring', 'Pinky'):
            if f not in but: s.curl(n, f, *deg)
        s.curl(n, 'Thumb', *thumb)
    def foot(s, n, ankle, toe_out=8, knee=(0, -1, 0), pitch=0):
        sd = 1 if n == 'L' else -1; s.limb('UpperLeg' + n, 'LowerLeg' + n, ankle, knee); q = (Euler((0, 0, math.radians(toe_out * sd))).to_matrix() @ Euler((math.radians(pitch), 0, 0)).to_matrix()); m = (q @ s.rest['Foot' + n].to_3x3()).to_4x4(); m.translation = s.p['Foot' + n].head; s.p['Foot' + n].matrix = m; s.up()
    def eyes(s, at):
        for n in 'LR':
            b = s.p['Eye' + n]; y0 = (s.p['Head'].matrix @ s.rest['Head'].inverted() @ s.rest['Eye' + n]).to_3x3().col[1].normalized(); d = (Vector(at) - b.head).normalized(); q = y0.rotation_difference(d); ang = min(q.angle, math.radians(28)); M = Quaternion(q.axis, ang).to_matrix() @ b.matrix.to_3x3(); m = M.to_4x4(); m.translation = b.head; b.matrix = m
        s.up()
    def face(s, **k):
        for o in bpy.data.objects:
            if o.type == 'MESH' and o.data.shape_keys:
                for q in o.data.shape_keys.key_blocks:
                    if q.name != 'Basis': q.value = k.get(q.name, 0)
