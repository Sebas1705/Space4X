"""The ships of each people. The Tarrow fly the plain hulls of build.py; the others have a fleet of their own.

Sedari ships float: bells and trailing arms. Okhul ships are hewn: rock, iron bands and fire. Velim ships grow: seeds, petals and scales.
The nose points to +Y, and every ship is about as long as the plain one of its class.
"""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

from soft import ball, bell, limb, part

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation
AHEAD, BACK = R(-PI / 2, 4, "X"), R(PI / 2, 4, "X")  # what looked up looks forward, or backward
PEOPLES = ("sedari", "okhul", "velim")


def placed(q, matrix, draw):
    """Draws something and moves it to its place."""
    one = bmesh.new()
    draw(one)
    bmesh.ops.transform(one, matrix=matrix, verts=one.verts[:])
    mesh = bpy.data.meshes.new("one")
    one.to_mesh(mesh)
    one.free()
    q.from_mesh(mesh)


def jet(m, x, y, z, r):
    """An engine without machinery: only its fire. The game hangs the flame on it."""
    for side in ((1, -1) if abs(x) > .01 else (1,)):
        part(m, "glow", lambda q: ball(q, (x * side, y, z), (r, r * .5, r), 2))
        e = bpy.data.objects.new("flame", None)
        bpy.context.collection.objects.link(e)
        e.location, e.scale = (x * side, y - r * .3, z), (r, r, r)


def blade(q, points, up, thick=.03, cup=.15):
    """A leaf: a way of places and half widths, flat across `up` and a little hollow."""
    way = [Vector((*p, w)) for p, w in points]
    fine = [Vector((*p, max(.004, w))) for p, w in points]
    dense = []
    for i in range(len(fine) - 1):
        a, c, d, e = fine[max(0, i - 1)], fine[i], fine[i + 1], fine[min(len(fine) - 1, i + 2)]
        for k in range(5):
            t = k / 5
            v = .5 * (2 * c + (d - a) * t + (2 * a - 5 * c + 4 * d - e) * t * t + (3 * c - a - 3 * d + e) * t ** 3)
            dense.append(v)
    dense.append(fine[-1])
    rings, up = [], Vector(up)
    for i, v in enumerate(dense):
        along = (dense[min(i + 1, len(dense) - 1)] - dense[max(i - 1, 0)]).to_3d().normalized()
        side = along.cross(up).normalized()
        out = side.cross(along).normalized()
        w, at = max(.004, v[3]), v.to_3d()
        h = min(thick, w * .6)
        rings.append([q.verts.new(at + side * x * w + out * (y * h + cup * w * x * x)) for x, y in ((-1, 0), (-.5, 1), (0, 1.5), (.5, 1), (1, 0), (.5, -1), (0, -.7), (-.5, -1))])
    faces = [q.faces.new((a[k], a[(k + 1) % 8], c[(k + 1) % 8], c[k])) for a, c in zip(rings, rings[1:]) for k in range(8)]
    faces += [q.faces.new(rings[0][::-1]), q.faces.new(rings[-1])]
    bmesh.ops.recalc_face_normals(q, faces=faces)


def rock(m, q, at, size, cuts=16, deep=(.60, .92), level=4, rough=.04):
    """A boulder that somebody has worked on: flat cuts, and a little of its old skin."""
    planes = [(Vector([m.rng.gauss(0, 1) for _ in range(3)]).normalized(), m.rng.uniform(*deep)) for _ in range(cuts)]
    ball_ = bmesh.new()
    bmesh.ops.create_icosphere(ball_, subdivisions=level, radius=1)
    for v in ball_.verts:
        for n, d in planes:
            over = v.co.dot(n) - d
            if over > 0:
                v.co -= n * over * .94
        v.co *= 1 + rough * noise.noise(v.co * 3.5)
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(at)
    mesh = bpy.data.meshes.new("rock")
    ball_.to_mesh(mesh)
    ball_.free()
    q.from_mesh(mesh)


def fleets(b):
    box, loft, tube, ring = b.box, b.loft, b.tube, b.ring

    # ---- Sedari: many bodies that float as one -------------------------------------------------------------------------------------

    def cloth(m, at, r, h, way=AHEAD, frill=.05, waves=9, material="hull", parent=None):
        part(m, material, lambda q: placed(q, T(at) @ way, lambda s: bell(s, (0, 0, 0), r, h, frill, waves, 48)), parent=parent)

    def hem(m, at, r, dots=20, axis="Y"):
        """A bright band at the edge of a bell, with its small eyes."""
        part(m, "paint", lambda q: ring(q, r * 1.015, .022, .035, 48, axis=axis, centre=at))

        def eyes(q):
            for i in range(dots):
                a = 2 * PI * i / dots
                x, y = math.cos(a) * r * 1.03, math.sin(a) * r * 1.03
                ball(q, (at[0] + x, at[1], at[2] + y) if axis == "Y" else (at[0] + x, at[1] + y, at[2]), (.026,) * 3, 1)
        part(m, "window", eyes)

    def arms(m, at, r, count, long, thick, way=(0, -1, 0), axis="Y", material="hull", open_=0):
        """Arms that trail behind and sway in the game, with a light at the end of each. They move in three groups: every group costs time."""
        way, groups = Vector(way).normalized(), [m.pivot("sway", at) for _ in range(min(3, count))]
        for i in range(count):
            a = 2 * PI * i / count + .3
            root = Vector((math.cos(a) * r, 0, math.sin(a) * r) if axis == "Y" else (math.cos(a) * r, math.sin(a) * r, 0))
            hang, l = groups[i % len(groups)], long * m.rng.uniform(.8, 1.15)
            side = way.orthogonal().normalized()
            other = way.cross(side)
            spots = [root * (1 + open_ * t) + way * l * t + root * .5 * t * (1 - t) + (side * math.sin(4.2 * t + i) + other * math.cos(4.2 * t + i * 2) - other * math.cos(i * 2) * (1 - t)) * thick * 1.9 * t for t in (0, .2, .4, .6, .8, 1)]
            part(m, material, lambda q: limb(q, [(tuple(p), thick * (1 - .85 * t)) for p, t in zip(spots, (0, .2, .4, .6, .8, 1))], 4, 8, .6), parent=hang)
            part(m, "glow", lambda q: ball(q, tuple(spots[-1]), (thick * .42,) * 3, 1), parent=hang)

    def needle_sedari(m):
        """Three bells, one behind the other, that swim like a dart."""
        for y, r, h in ((1.15, .60, 2.9), (-.20, .50, 1.75), (-1.35, .40, 1.45)):
            cloth(m, (0, y, 0), r, h, frill=.03, waves=8)
            hem(m, (0, y, 0), r, 16)
            part(m, "glow", lambda q: ball(q, (0, y + .10, 0), (r * .55, r * .35, r * .55), 2))
        part(m, "dark", lambda q: tube(q, (0, -1.5, 0), [(0, .10), (4.2, .07)], 12))
        arms(m, (0, -1.45, 0), .30, 7, 2.5, .085, open_=1.9)
        jet(m, 0, -1.55, 0, .20)

    def arc_sedari(m):
        """A parasol that opens forward and gathers its charge between long fingers."""
        cloth(m, (0, .25, 0), 1.30, 1.15, BACK, .05, 8)
        hem(m, (0, .28, 0), 1.30, 32)
        for i in range(8):
            a = 2 * PI * i / 8 + PI / 8
            e = Vector((math.cos(a), 0, math.sin(a)))
            part(m, "hull", lambda q: limb(q, [(tuple(e * 1.27 + Vector((0, .2, 0))), .10), (tuple(e * 1.36 + Vector((0, 1.1, 0))), .085), (tuple(e * .98 + Vector((0, 2.1, 0))), .06), (tuple(e * .42 + Vector((0, 2.75, 0))), .02)], 6, 8))
            part(m, "glow", lambda q: ball(q, tuple(e * .42 + Vector((0, 2.75, 0))), (.05,) * 3, 1))
        part(m, "dark", lambda q: tube(q, (0, -1.4, 0), [(0, .26), (.6, .20), (1.6, .12), (3.8, .06), (4.6, .03)], 16))
        part(m, "glow", lambda q: (ball(q, (0, 2.62, 0), (.22, .30, .22), 3), [ring(q, .17 - .018 * k, .022, .03, 24, axis="Y", centre=(0, .7 + k * .36, 0)) for k in range(5)]))
        cloth(m, (0, -1.85, 0), .62, 1.25, frill=.04)
        hem(m, (0, -1.85, 0), .62, 18)
        arms(m, (0, -1.9, 0), .44, 8, 1.6, .09)
        jet(m, 0, -1.95, 0, .26)

    def aegis_sedari(m):
        """The great bell itself, upright, with a guard of small ones around it."""
        great = R(-.16, 4, "X") @ Matrix.Diagonal((1, 1.28, 1, 1))
        cloth(m, (0, .1, -.10), 1.55, 1.45, great, .055, 11)
        cloth(m, (0, .1, -.38), 1.22, .95, great, .06, 9, "paint")
        part(m, "glow", lambda q: ball(q, (0, .1, -.05), (.62, .80, .42), 3))
        part(m, "window", lambda q: [placed(q, T((0, .1, -.10)) @ great, lambda s: [ball(s, (math.cos(a) * 1.55 * math.sin(k), math.sin(a) * 1.55 * math.sin(k), 1.45 * math.cos(k) + .01), (.03,) * 3, 1) for k, n in ((.55, 14), (.85, 22), (1.15, 30)) for a in (2 * PI * i / n for i in range(n))])])
        part(m, "dark", lambda q: [placed(q, T((0, .1, -.10)) @ great, lambda s: limb(s, [((math.cos(a) * 1.55 * math.sin(k), math.sin(a) * 1.55 * math.sin(k), 1.45 * math.cos(k)), .035) for k in (.12, .5, .9, 1.3, 1.5)], 5, 6)) for a in (2 * PI * i / 11 for i in range(11))])
        arms(m, (0, .1, -.45), .62, 6, 1.7, .19, (0, -.9, -1), "Z")
        arms(m, (0, .1, -.35), 1.35, 14, 1.25, .055, (0, -.7, -1), "Z")
        guards = {side: m.pivot("float", (0, 0, 0)) for side in (1, -1)}
        for x, y, z, s in ((1.75, 1.55, .15, .46), (1.95, -.65, .45, .50), (1.25, -1.95, .05, .42)):
            for side in (1, -1):
                guard, at = guards[side], Vector((x * side, y, z))
                cloth(m, tuple(at), s, s * 1.5, AHEAD, .06, 7, parent=guard)
                part(m, "glow", lambda q: ball(q, (at.x, at.y + .04, at.z), (s * .5, s * .3, s * .5), 2), parent=guard)
                part(m, "dark", lambda q: limb(q, [(tuple(at + Vector(p)), r) for p, r in (((0, .1, 0), .05), ((-x * side * .35, -y * .2, -.18), .035), ((-x * side * .72, -y * .72, -z * .5), .05))], 6, 6), parent=guard)
        for x, y, z in ((.55, 1.35, .72), (.0, .35, 1.36)):  # eyes on stalks, that look at whoever they fight
            for side in ((1, -1) if x else (1,)):
                e = m.pivot("gun", (x * side, y, z))
                part(m, "dark", lambda q: tube(q, (0, 0, -.1), [(0, .09), (.22, .05)], 10, axis="Z"), parent=e)
                part(m, "hull", lambda q: ball(q, (0, 0, .22), (.17, .20, .15), 2), parent=e)
                part(m, "glow", lambda q: ball(q, (0, .13, .23), (.09, .10, .09), 2), parent=e)
        for x in (0, .62):
            jet(m, x, -1.75, -.12, .20)

    def explorer_sedari(m):
        """One curious bell with very long feelers."""
        cloth(m, (0, .1, 0), .62, 1.15, R(-.95, 4, "X"), .05, 9)
        part(m, "glow", lambda q: ball(q, (0, .25, .10), (.24, .24, .20), 2))
        for i in range(5):
            a = -.95 + i * .475
            tip = (math.sin(a) * 1.35, 2.0 + .35 * math.cos(a), .55 * math.cos(a * 2))
            part(m, "dark", lambda q: limb(q, [((math.sin(a) * .28, .7, .35), .030), ((math.sin(a) * .9, 1.35, .75), .020), (tip, .010)], 7, 6))
            part(m, "glow", lambda q: ball(q, tip, (.055,) * 3, 2))
        e = m.pivot("ring", (0, -.25, 0))
        part(m, "paint", lambda q: ring(q, .95, .02, .03, 60, axis="Y"), parent=e)
        part(m, "window", lambda q: [ball(q, (math.cos(t) * .95, 0, math.sin(t) * .95), (.05,) * 3, 1) for t in (2 * PI * k / 9 for k in range(9))], parent=e)
        arms(m, (0, -.05, -.1), .40, 9, 1.8, .055)
        jet(m, 0, -.35, -.1, .14)

    def freighter_sedari(m):
        """A string of bubbles behind a bell that pulls them."""
        cloth(m, (0, 1.7, 0), .55, 1.1, frill=.05)
        hem(m, (0, 1.7, 0), .55, 16)
        part(m, "dark", lambda q: tube(q, (0, -2.3, 0), [(0, .06), (4.3, .06)], 10))
        for k in range(5):
            y = 1.05 - k * .72
            s = (.46, .52, .50, .44, .34)[k]
            turn = m.pivot("ring", (0, y, 0))
            for i in range(3):
                a = 2 * PI * i / 3 + k * .5
                at = (math.cos(a) * s * .72, 0, math.sin(a) * s * .72)
                part(m, "silk", lambda q: ball(q, at, (s * .60,) * 3, 3), parent=turn)
                part(m, ("paint", "hull", "leaf")[(i + k) % 3], lambda q: ball(q, at, (s * .36, s * .40, s * .36), 2), parent=turn)
            part(m, "hull", lambda q: ring(q, s * .20, .05, .05, 24, axis="Y"), parent=turn)
        jet(m, 0, -2.35, 0, .16)

    def yard_sedari(m):
        """Hoops of a net in which a ship is born."""
        part(m, "hull", lambda q: [ring(q, 1.45 - .18 * abs(i - 3) ** 1.3 / 2.2, .055, .06, 40, axis="Y", centre=(0, -3.3 + i * 1.1, 0)) for i in range(7)])
        part(m, "dark", lambda q: [limb(q, [((math.cos(a + t * .5) * (1.45 - .18 * abs(t - 3) ** 1.3 / 2.2), -3.3 + t * 1.1, math.sin(a + t * .5) * (1.45 - .18 * abs(t - 3) ** 1.3 / 2.2)), .022) for t in range(7)], 5, 5) for a in (2 * PI * i / 10 for i in range(10))])
        part(m, "window", lambda q: [ball(q, (math.cos(a) * 1.40, -3.3 + i * 1.1, math.sin(a) * 1.40), (.035,) * 3, 1) for i in range(1, 6) for a in (2 * PI * k / 10 for k in range(10))])
        cloth(m, (0, 3.35, 0), 1.0, .9)
        for z in (1.05, -1.05):
            e = m.pivot("crane", (0, 0, z))
            part(m, "paint", lambda q: placed(q, Matrix.Diagonal((1, 1, 1 if z > 0 else -1, 1)), lambda s: bell(s, (0, 0, 0), .34, .30, .05, 7, 32)), parent=e)
            part(m, "dark", lambda q: [limb(q, [((math.cos(a) * .22, math.sin(a) * .22, 0), .03), ((math.cos(a) * .30, math.sin(a) * .30, -.3 * z), .02), ((math.cos(a) * .10, math.sin(a) * .10, -.6 * z), .008)], 5, 5) for a in (0, 1.57, 3.14, 4.71)], parent=e)

    # ---- Okhul: hewn out of rock, bound with iron ----------------------------------------------------------------------------------

    def stack(m, x, y, z, r, h):
        """A chimney with fire in it."""
        part(m, "dark", lambda q: tube(q, (x, y, z), [(0, r * 1.25), (h * .15, r), (h * .85, r * .86), (h * .87, r * 1.15), (h, r * 1.15), (h, r * .8), (h * .9, r * .75)], 14, axis="Z", cap=False), .006)
        part(m, "ember", lambda q: tube(q, (x, y, z), [(h * .90, r * .76), (h * .93, r * .5)], 14, axis="Z"))

    def band(m, y, w, h, thick=.10, long=.16):
        """An iron band with rivets around the body."""
        def draw(q):
            q2 = loft([(y - long, 0, 0, w, h, .62), (y - long * .8, 0, 0, w + thick, h + thick, .62), (y + long * .8, 0, 0, w + thick, h + thick, .62), (y + long, 0, 0, w, h, .62)])
            mesh = bpy.data.meshes.new("band")
            q2.to_mesh(mesh)
            q2.free()
            q.from_mesh(mesh)
        part(m, "paint", draw, .02)

    def needle_okhul(m):
        """An axe: a tall blade in front and all the weight behind it."""
        m.add(m.armour(loft([(1.2, 0, 0, .34, .42, .6), (1.7, 0, 0, .34, .95, .6), (2.4, 0, 0, .22, 1.42, .7), (2.85, 0, 0, .05, 1.60, .85)]), .03, 2, .7), "hull", .02)
        m.add(m.armour(loft([(-2.3, 0, 0, .52, .46, .6), (-1.6, 0, 0, .62, .56, .6), (-.4, 0, 0, .50, .46, .6), (1.4, 0, 0, .36, .36, .6)]), .04, 2, .6), "hull", .02)
        part(m, "basalt", lambda q: [rock(m, q, (x, -1.5, -.12), (.40, .95, .42), 12) for x in (.55, -.55)])
        for y, w, h in ((.75, .42, .42), (-.55, .53, .49)):
            band(m, y, w, h)
        part(m, "ember", lambda q: [box(q, (x, .1, .0), (.02, .8, .06)) for x in (.47, -.47)])
        stack(m, 0, -1.25, .48, .13, .62)
        m.detail(60, (-2.1, 1.0), 1.1)
        m.windows((.05, .22), (-2.0, 1.2), .11, .018)
        m.engine(.34, -2.3, 0, .27, .4)

    def arc_okhul(m):
        """A cannon that is older than the ship around it."""
        part(m, "hull", lambda q: tube(q, (0, -.6, .05), [(0, .66), (.5, .66), (.55, .52), (2.7, .44), (2.75, .62), (3.55, .66), (3.6, .60), (3.6, .36), (2.4, .30)], 10, cap=False), .02)
        part(m, "ember", lambda q: tube(q, (0, -.6, .05), [(2.5, .31), (2.6, .12)], 12))
        for y, r in ((.45, .52), (1.05, .50), (1.65, .47)):
            part(m, "paint", lambda q: ring(q, r + .03, .07, .10, 10, axis="Y", centre=(0, y, .05)), .015)
        part(m, "hull", lambda q: rock(m, q, (0, -1.55, .05), (1.05, 1.15, .95), 20, (.70, .95)))
        part(m, "basalt", lambda q: [rock(m, q, (x, -1.0, -.45), (.50, 1.05, .42), 12) for x in (.85, -.85)])
        part(m, "hull", lambda q: [box(q, (0, 0, 0), (.26, 1.5, .62), matrix=T((x, .05, -.05)) @ R(-.18 if x > 0 else .18, 4, "Z")) for x in (.82, -.82)], .03)
        part(m, "dark", lambda q: [box(q, (0, 0, 0), (.5, .16, .16), matrix=T((x, .35 * k, -.02))) for x in (.62, -.62) for k in (-1, 1)], .015)
        band(m, -1.55, .98, .88, .10, .15)
        stack(m, .34, -1.75, .78, .15, .72)
        stack(m, -.30, -1.35, .82, .12, .52)
        m.detail(70, (-2.4, .5), 1.2)
        m.windows((.1, .3, -.1), (-2.5, -.6), .12, .02)
        m.engine(.42, -2.45, .0, .28, .42)

    def aegis_okhul(m):
        """A mountain that they taught to move, with a furnace for a mouth."""
        part(m, "hull", lambda q: rock(m, q, (0, -.35, .05), (1.40, 2.55, 1.02), 30, (.70, .96), 5))
        part(m, "basalt", lambda q: [rock(m, q, (x, y, -.62), (.62, 1.15, .52), 14) for x in (.72, -.72) for y in (.75, -1.35)])
        jaw = [(1.6, 0, 0, 1.02, .34, .6), (2.4, 0, 0, 1.08, .36, .6), (3.0, 0, 0, .78, .22, .6)]
        for z, turn in ((.50, .10), (-.52, -.10)):
            one = loft(jaw)
            bmesh.ops.transform(one, matrix=T((0, 0, z)) @ R(turn, 4, "X"), verts=one.verts[:])
            m.add(m.armour(one, .04, 2, .6), "hull", .025)
        part(m, "ember", lambda q: ball(q, (0, 2.0, -.02), (.86, .55, .30), 3))
        part(m, "dark", lambda q: [box(q, (x, 2.62, .02), (.09, .12, .72)) for x in (-.6, -.3, 0, .3, .6)], .012)
        for y in (-1.7, -.35, .95):
            band(m, y, 1.30 if y > -1 else 1.12, .95 if y > -1 else .82, .10, .17)

        def keep(q):
            for x, y, w, l, h in ((0, -.75, .95, 1.5, .55), (0, -.95, .66, .95, .95), (.0, .35, .6, .6, .40), (.62, -1.3, .30, .5, .55), (-.62, -1.3, .30, .5, .55)):
                box(q, (x, y, .82 + h / 2), (w, l, h))
            for i in range(5):
                for side in (-1, 1):
                    box(q, (side * .42, -1.4 + i * .32, 1.42), (.12, .16, .14))
        part(m, "hull", keep, .02)
        stack(m, 0, -1.15, 1.70, .27, 1.45)
        stack(m, .46, -1.72, 1.20, .22, 1.50)
        stack(m, -.46, -1.72, 1.20, .22, 1.20)
        part(m, "crystal", lambda q: [placed(q, T((x, y, z)) @ R(.5 * s, 4, "Y") @ R(t, 4, "X"), lambda k: tube(k, (0, 0, 0), [(0, .07), (l * .8, .09), (l, .01)], 6, axis="Z")) for s in (1, -1) for x, y, z, t, l in ((1.12 * s, .1, .55, .1, .5), (1.18 * s, -.15, .5, -.3, .65), (1.10 * s, .35, .5, .4, .36))])
        m.turret(0, .95, 1.0, 1.15)
        m.turret(.72, 0, .95, .75)
        m.detail(110, (-2.6, 1.6), 1.4)
        m.windows((.15, .35, -.1, .95, 1.15), (-2.5, 1.6), .13, .022)
        m.engine(.48, -2.75, .22, .33, .5)
        m.engine(.48, -2.65, -.42, .27, .45)

    def explorer_okhul(m):
        """A head of stone with one eye."""
        part(m, "hull", lambda q: rock(m, q, (0, -.2, 0), (.62, .95, .60), 18, (.70, .95)))
        part(m, "dark", lambda q: tube(q, (0, .55, .05), [(0, .42), (.25, .44), (.30, .36), (.22, .30)], 20, cap=False), .012)
        part(m, "crystal", lambda q: ball(q, (0, .62, .05), (.34, .24, .34), 3))
        part(m, "glow", lambda q: ball(q, (0, .60, .05), (.13, .10, .13), 2))
        part(m, "basalt", lambda q: rock(m, q, (0, -.55, -.42), (.52, .62, .32), 12))
        band(m, -.45, .56, .54, .06, .10)
        for side in (1, -1):  # two picks to knock on the stones that it meets
            e = m.pivot("dish", (side * .58, .25, -.15))
            part(m, "dark", lambda q: limb(q, [((0, 0, 0), .07), ((side * .42, .55, .22), .06), ((side * .22, 1.30, .02), .05)], 6, 8), parent=e)
            part(m, "hull", lambda q: limb(q, [((side * .02, 1.25, .28), .02), ((side * .22, 1.36, .02), .09), ((side * .06, 1.28, -.30), .02)], 6, 6), parent=e)
        stack(m, .0, -.55, .52, .10, .42)
        m.detail(30, (-.9, .3), .8)
        m.windows((.05, .2), (-.9, .4), .1, .016)
        m.engine(.22, -1.05, 0, .17, .26)

    def freighter_okhul(m):
        """A sledge that carries mountains in slices."""
        m.add(m.armour(loft([(-2.4, 0, -.38, .62, .12, .7), (1.7, 0, -.38, .62, .12, .7), (2.2, 0, -.25, .45, .10, .7)]), .015, 1, .6), "hull", .015)
        part(m, "stone", lambda q: [rock(m, q, (m.rng.uniform(-.12, .12), y, .02), (.48, .36, .42), 14, (.6, .9), 3) for y in (-.95, -.25, .45, 1.1)])
        part(m, "crystal", lambda q: [ball(q, (m.rng.uniform(-.35, .35), y + m.rng.uniform(-.2, .2), .30), (.07, .07, .12), 1) for y in (-.95, -.25, .45, 1.1) for _ in range(3)])
        part(m, "paint", lambda q: [box(q, (x, y, -.02), (.07, .10, .78)) for x in (.60, -.60) for y in (-1.3, -.6, .1, .8, 1.45)], .01)
        part(m, "dark", lambda q: [limb(q, [((.60, y, .34), .03), ((0, y, .58), .03), ((-.60, y, .34), .03)], 5, 6) for y in (-1.3, -.6, .1, .8, 1.45)])
        m.add(m.armour(loft([(-2.5, 0, .05, .52, .42, .6), (-1.6, 0, .05, .54, .46, .6)]), .03, 2, .5), "hull", .02)
        stack(m, .2, -2.0, .46, .12, .5)
        stack(m, -.2, -2.15, .46, .10, .36)
        m.windows((.1, .25), (-2.4, -1.65), .09, .016)
        m.engine(.24, -2.5, .05, .21, .3)

    def yard_okhul(m):
        """A quarry between four pillars."""
        part(m, "stone", lambda q: [rock(m, q, (x, y, 0), (.34, .52, 1.30), 14, (.6, .9), 3) for x in (1.55, -1.55) for y in (-2.6, 2.6)])
        part(m, "hull", lambda q: [box(q, (x, 0, z), (.24, 5.6, .20)) for x in (1.5, -1.5) for z in (1.0, -1.0)], .02)
        part(m, "hull", lambda q: [box(q, (0, y, z), (3.1, .26, .16)) for y in (-2.6, 0, 2.6) for z in (1.08, -1.08)], .02)
        part(m, "paint", lambda q: [box(q, (x, y, z), (.32, .34, .30)) for x in (1.5, -1.5) for z in (1.0, -1.0) for y in (-1.3, 1.3)], .02)
        part(m, "ember", lambda q: [box(q, (x, y, .86), (.08, .5, .05)) for x in (1.32, -1.32) for y in (-1.9, -.7, .7, 1.9)])
        for x in (1.55, -1.55):
            stack(m, x, -2.6, 1.15, .14, .6)
        for z in (1.0, -1.0):
            e = m.pivot("crane", (0, 0, z))
            part(m, "dark", lambda q: (box(q, (0, 0, 0), (2.9, .30, .20)), box(q, (.4, 0, -.26 * z), (.14, .14, .4))), .012, e)
            part(m, "paint", lambda q: box(q, (.4, 0, -.55 * z), (.42, .30, .24)), .02, e)

    # ---- Velim: nobody builds them, they are sown -----------------------------------------------------------------------------------

    def leafy(m, points, up, material="hull", vein=True, parent=None, thick=.03):
        part(m, material, lambda q: blade(q, points, up, thick), parent=parent)
        if vein:
            lift = Vector(up).normalized() * thick * 1.3
            part(m, "paint", lambda q: limb(q, [(tuple(Vector(p) + lift), max(.006, w * .055)) for p, w in points], 4, 5), parent=parent)

    def roots(m, at, count, long, thick, r=.18):
        groups = [m.pivot("sway", at) for _ in range(2)]
        for i in range(count):
            a = 2 * PI * i / count + .4
            e, x, z = groups[i % 2], math.cos(a) * r, math.sin(a) * r
            l, k = long * m.rng.uniform(.7, 1.15), m.rng.uniform(.25, .6)
            part(m, "leaf", lambda q: limb(q, [((x + px, py, z + pz), w) for px, py, pz, w in ((0, .15, 0, thick), (math.cos(a) * k * .7, -l * .35, math.sin(a) * k * .7, thick * .7), (math.cos(a + .6) * k, -l * .7, math.sin(a + .6) * k, thick * .4), (math.cos(a + 1.2) * k * .8, -l, math.sin(a + 1.2) * k * .8, .008))], 5, 7), parent=e)

    def needle_velim(m):
        """A seed with three wings, that falls towards its enemy."""
        part(m, "hull", lambda q: limb(q, [((0, 3.6, 0), .02), ((0, 2.7, .02), .20), ((0, 1.5, .04), .38), ((0, .3, 0), .36), ((0, -.8, 0), .20), ((0, -1.5, 0), .10)], 7, 16))
        part(m, "leaf", lambda q: [limb(q, [((math.cos(a) * .03, 3.3, math.sin(a) * .03), .02), ((math.cos(a) * .30, 1.9, math.sin(a) * .30 + .03), .045), ((math.cos(a) * .36, .5, math.sin(a) * .36), .045), ((math.cos(a) * .10, -1.2, math.sin(a) * .10), .03)], 6, 6) for a in (2 * PI * i / 6 for i in range(6))])
        for side in (1, -1):
            leafy(m, [((.10 * side, 1.0, .22), .06), ((.38 * side, .0, .62), .42), ((.72 * side, -1.3, 1.05), .60), ((1.0 * side, -2.6, 1.30), .38), ((1.12 * side, -3.4, 1.34), .02)], (-.75 * side, 0, 1))
        leafy(m, [((0, .8, -.25), .05), ((0, -.4, -.66), .34), ((0, -1.7, -1.0), .42), ((0, -2.9, -1.08), .02)], (1, 0, .02))
        part(m, "window", lambda q: [ball(q, (math.cos(a) * .37, y, math.sin(a) * .37), (.028,) * 3, 1) for y in (.4, .9, 1.4) for a in (2 * PI * (i + .5) / 6 for i in range(6))])
        roots(m, (0, -1.3, 0), 4, 1.2, .05, .05)
        jet(m, 0, -1.5, 0, .19)

    def arc_velim(m):
        """A flower that opens only once it has chosen somebody."""
        part(m, "leaf", lambda q: limb(q, [((0, -3.0, -.55), .07), ((0, -2.1, -.15), .17), ((0, -1.0, .10), .24), ((0, .0, .03), .30), ((0, .6, 0), .40)], 8, 14))
        for ring_, (n, r0, r1, r2, y1, y2, w) in enumerate(((7, .34, .86, 1.42, 1.65, 2.35, .44), (6, .28, .50, .82, 1.80, 2.75, .32))):
            for i in range(n):
                a = 2 * PI * i / n + ring_ * .4
                e = Vector((math.cos(a), 0, math.sin(a)))
                leafy(m, [(tuple(e * r0 + Vector((0, .35, 0))), .16), (tuple(e * (r0 + r1) * .5 + Vector((0, .95, 0))), w * .8), (tuple(e * r1 + Vector((0, y1, 0))), w), (tuple(e * r2 + Vector((0, y2, 0))), .02)], tuple(-e + Vector((0, .3, 0))), "hull" if ring_ == 0 else "paint", ring_ == 0)
        part(m, "glow", lambda q: (ball(q, (0, .85, 0), (.27, .34, .27), 3), [ball(q, (math.cos(a) * .20, 3.1 + .12 * math.sin(3 * a), math.sin(a) * .20), (.06, .09, .06), 2) for a in (2 * PI * i / 5 for i in range(5))]))
        part(m, "dark", lambda q: [limb(q, [((math.cos(a) * .10, .9, math.sin(a) * .10), .04), ((math.cos(a) * .24, 2.2, math.sin(a) * .24), .03), ((math.cos(a) * .20, 3.05, math.sin(a) * .20), .025)], 5, 6) for a in (2 * PI * i / 5 for i in range(5))])
        for side in (1, -1):
            leafy(m, [((.10 * side, -.7, .10), .06), ((.75 * side, -1.3, .42), .36), ((1.35 * side, -2.2, .50), .34), ((1.7 * side, -3.0, .30), .02)], (-.3 * side, 0, 1))
        leafy(m, [((0, -.9, .28), .05), ((0, -1.6, .85), .30), ((0, -2.5, 1.15), .26), ((0, -3.2, 1.10), .02)], (1, 0, .02))
        roots(m, (0, -2.9, -.52), 4, .9, .05, .04)
        jet(m, 0, -3.0, -.55, .17)
        jet(m, .20, -2.3, -.22, .12)

    def aegis_velim(m):
        """A cone of hard scales around a heart that nobody has seen."""
        part(m, "leaf", lambda q: limb(q, [((0, 2.7, 0), .10), ((0, 2.0, 0), .55), ((0, .8, 0), .90), ((0, -.7, 0), .92), ((0, -2.0, 0), .58), ((0, -2.7, 0), .24)], 7, 20))
        rows = 9
        for k in range(rows):
            y = 2.35 - k * .50
            r = .92 * math.sqrt(max(.05, 1 - ((y - .1) / 2.75) ** 2))
            n = max(5, int(r * 11))
            for i in range(n):
                a = 2 * PI * (i + .5 * (k % 2)) / n
                e = Vector((math.cos(a), 0, math.sin(a)))
                w, out = r * 2.6 / n + .10, .26 + .16 * math.sin(k * 1.3 + 1) ** 2 + .10 * (k > 5)
                leafy(m, [(tuple(e * r * .88 + Vector((0, y + .38, 0))), w * .7), (tuple(e * (r + .16) + Vector((0, y - .10, 0))), w), (tuple(e * (r + out) + Vector((0, y - .72, 0))), .015)], tuple(e + Vector((0, .3, 0))), "paint" if (k + i) % 9 == 0 else "hull", False, thick=.05)
        part(m, "glow", lambda q: ball(q, (0, 2.72, 0), (.24, .30, .24), 3))
        part(m, "hull", lambda q: [blade(q, [((math.cos(a) * .30, 2.4, math.sin(a) * .30), .16), ((math.cos(a) * .48, 2.95, math.sin(a) * .48), .20), ((math.cos(a) * .30, 3.5, math.sin(a) * .30), .012)], (math.cos(a), 0, math.sin(a)), .04) for a in (2 * PI * i / 6 for i in range(6))])
        part(m, "window", lambda q: [ball(q, (math.cos(a) * r * 1.04, y, math.sin(a) * r * 1.04), (.032,) * 3, 1) for y, r in ((1.72, .75), (.72, .93), (-.28, .95), (-1.28, .82)) for a in (2 * PI * i / 17 for i in range(17)) if m.rng.random() < .8])
        for x, y, z in ((0, .9, 1.12), (.72, -.5, .92)):  # thorns that turn towards whoever comes near
            for side in ((1, -1) if x else (1,)):
                e = m.pivot("gun", (x * side, y, z))
                part(m, "leaf", lambda q: ball(q, (0, 0, .02), (.24, .26, .20), 3), parent=e)
                part(m, "dark", lambda q: [limb(q, [((s, .1, .10), .07), ((s * 1.2, .5, .18), .05), ((s, 1.0, .20), .012)], 5, 7) for s in (-.09, .09)], parent=e)
        roots(m, (0, -2.5, 0), 8, 1.4, .10, .28)
        for x, z in ((.34, .22), (.34, -.24)):
            jet(m, x, -2.65, z, .20)

    def explorer_velim(m):
        """The head of a dandelion that somebody blew."""
        part(m, "leaf", lambda q: (limb(q, [((0, -1.7, -.25), .04), ((0, -1.0, -.02), .09), ((0, -.1, .02), .10), ((0, .5, 0), .20)], 7, 10), ball(q, (0, .55, 0), (.22, .22, .22), 3)))
        ways = []
        for i in range(46):
            z = 1 - 2 * (i + .5) / 46
            a = i * 2.39996
            ways.append(Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)))
        ways = [w for w in ways if w.y > -.72]
        head = m.pivot("ring", (0, .55, 0))
        part(m, "dark", lambda q: [limb(q, [(tuple(w * .2), .014), (tuple(w * .95), .009)], 2, 5) for w in ways], parent=head)
        part(m, "paint", lambda q: [placed(q, T(w * .97) @ w.to_track_quat("Z", "Y").to_matrix().to_4x4(), lambda s: [blade(s, [((0, 0, 0), .010), ((math.cos(t) * .11, math.sin(t) * .11, .07), .028), ((math.cos(t) * .23, math.sin(t) * .23, .08), .004)], (0, 0, 1), .008) for t in (0, 1.257, 2.513, 3.77, 5.027)]) for w in ways], parent=head)
        part(m, "window", lambda q: [ball(q, tuple(w * .98), (.022,) * 3, 1) for w in ways], parent=head)
        for side in (1, -1):
            leafy(m, [((.05 * side, -.6, 0), .04), ((.45 * side, -1.0, .16), .20), ((.95 * side, -1.6, .10), .01)], (0, 0, 1))
        jet(m, 0, -1.7, -.25, .11)

    def freighter_velim(m):
        """An open pod with its peas."""
        for side in (1, -1):
            leafy(m, [((.03 * side, 2.3, .06), .02), ((.42 * side, 1.3, -.02), .40), ((.56 * side, 0, -.08), .50), ((.42 * side, -1.4, -.02), .40), ((.03 * side, -2.4, .06), .04)], (-1.0 * side, 0, .55), thick=.05)
        part(m, "leaf", lambda q: limb(q, [((0, 2.75, .22), .02), ((0, 2.2, .02), .06), ((0, 1.0, -.42), .09), ((0, -1.0, -.42), .09), ((0, -2.4, .02), .10)], 7, 9))
        for k, (y, s) in enumerate(((1.45, .28), (.85, .36), (.12, .40), (-.65, .37), (-1.32, .30))):
            part(m, ("paint", "hull")[k % 2], lambda q: ball(q, (0, y, .02), (s, s, s), 3))
            part(m, "leaf", lambda q: limb(q, [((0, y, -.40), .05), ((0, y, -s * .8), .06)], 3, 6))
        part(m, "window", lambda q: [ball(q, (math.cos(a) * s * 1.0, y + .02, .02 + math.sin(a) * s * 1.0), (.024,) * 3, 1) for y, s in ((.85, .36), (.12, .40), (-.65, .37)) for a in (.5, .9, 1.3, 1.8, 2.2, 2.6)])
        roots(m, (0, -2.3, .02), 4, .8, .05, .05)
        jet(m, 0, -2.45, .02, .17)

    def yard_velim(m):
        """A cradle of thorns that close while the ship inside them ripens."""
        part(m, "leaf", lambda q: limb(q, [((0, -3.7, -1.15), .06), ((0, -2.0, -1.32), .17), ((0, 0, -1.36), .20), ((0, 2.0, -1.32), .17), ((0, 3.7, -1.15), .06)], 8, 12))
        for i in range(7):
            y = -3.0 + i
            k = 1 - .10 * abs(i - 3)
            for side in (1, -1):
                part(m, "hull", lambda q: limb(q, [((0, y, -1.32), .13), ((1.15 * k * side, y + .05, -1.0 * k), .12), ((1.58 * k * side, y + .10, .1), .10), ((1.10 * k * side, y + .15, 1.10 * k), .07), ((.45 * k * side, y + .18, 1.40 * k), .012)], 6, 9))
                if i % 2:
                    leafy(m, [((1.55 * k * side, y + .1, .1), .03), ((1.95 * side, y - .3, .45), .20), ((2.25 * side, y - .8, .55), .01)], (-.4 * side, 0, 1))
        part(m, "window", lambda q: [ball(q, ((1.46 - .14 * abs(i - 3)) * s, -3.0 + i + .1, z), (.04,) * 3, 1) for i in range(7) for s in (1, -1) for z in (-.3, .15, .6)])
        for z in (1.15, -1.0):
            e = m.pivot("crane", (0, 0, z))
            part(m, "paint", lambda q: ball(q, (0, 0, 0), (.24, .32, .15), 3), parent=e)
            part(m, "leaf", lambda q: [limb(q, [((0, 0, 0), .05), ((s * .30, .1, -.16 * z), .035), ((s * .22, .15, -.45 * z), .01)], 5, 6) for s in (1, -1)], parent=e)

    return tuple(f for name, f in list(locals().items()) if name.rsplit("_", 1)[-1] in PEOPLES)
