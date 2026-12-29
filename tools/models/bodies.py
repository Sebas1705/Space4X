"""The four species, alive, about three units tall, looking to -Y. Each one is a single skin over a skeleton, so it bends without seams.

The game poses the bones by name (game/space/Bodies.cs): `_l` is at x < 0 and `_r` at x > 0. All of them have eyes with lids, because a lid tells
calm from anger in any face. The colours of the corners carry numbers: how open the corner is, how dark the pattern, how pale the skin.
"""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

from soft import ball, bell, flesh, limb, part

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def bodies(b):
    box, tube, ring = b.box, b.tube, b.ring

    def both(bones):
        """The other side of every bone that ends in _r."""
        out = {}
        for name, (head, tail, parent, thick) in bones.items():
            if name.endswith("_r"):
                turn = lambda p: (-p[0], p[1], p[2])
                out[name[:-2] + "_l"] = (turn(head), turn(tail), parent[:-2] + "_l" if parent and parent.endswith("_r") else parent, thick)
            out[name] = (head, tail, parent, thick)
        return out

    def spots(co, size, seed=0.0):
        """How much of a spot there is at a place, from 0 to 1."""
        v = noise.noise(Vector(co) * size + Vector((seed, seed * 2, 7)))
        return min(1, max(0, (v - .08) * 5))

    def eyed(at, r, parent):
        """The bones of an eye: it turns, and its lids turn around it."""
        x, y, z = at
        ahead = (x, y - r, z)
        return {"eye_r": (at, ahead, parent, r), "lid_r": (at, (x, y - r * .6, z + r), parent, r), "low_r": (at, (x, y - r * .6, z - r), parent, r)}

    def eyes(m, at, r, lid, iris=.62, pupil=.30, slit=1.0, socket=None, marks=(.75, 0)):
        """Two eyes that look, each between two lids."""
        for s, side in ((-1, "_l"), (1, "_r")):
            here = Vector((at[0] * s, at[1], at[2]))
            o = part(m, "eye", lambda q: ball(q, tuple(here), (r, r, r), 4))

            def look(co, n):
                d = (co - here).normalized()
                off = math.hypot(d.x, d.z) if d.y < 0 else 2
                hole = math.hypot(d.x / slit, d.z) if d.y < 0 else 2
                return min(1, max(0, (iris - off) * 16)), min(1, max(0, (pupil - hole) * 16))
            m.bind(m.ink(o, look), "eye" + side)
            for name, up in (("lid", 1), ("low", -1)):
                pole = R(-up * math.radians(108), 4, "X") @ Vector((0, -1, 0))
                wide = math.radians(76 if up > 0 else 68)
                turn = Vector((0, 0, 1)).rotation_difference(pole).to_matrix().to_4x4()

                def shell(q):
                    rows = []
                    for k, thick in ((1.13, 0), (1.04, 0)):
                        for i in (range(11) if k > 1.1 else range(10, -1, -1)):
                            a = wide * max(.02, i / 10)
                            kk = k + (.05 if k > 1.1 and i == 10 else 0)
                            rows.append([q.verts.new(here + turn @ Vector((math.sin(a) * math.cos(t), math.sin(a) * math.sin(t), math.cos(a))) * r * kk) for t in (2 * PI * j / 28 for j in range(28))])
                    faces = [q.faces.new((c[j], c[(j + 1) % 28], d[(j + 1) % 28], d[j])) for c, d in zip(rows, rows[1:]) for j in range(28)]
                    bmesh.ops.recalc_face_normals(q, faces=faces)
                m.bind(m.ink(part(m, lid, shell), lambda co, n: marks), name + side)
            if socket:
                m.bind(m.ink(part(m, "gum", lambda q: ring(q, r * 1.05, r * .16, r * .14, 28, axis="Y", centre=tuple(here + Vector((0, r * .25, 0))))), lambda co, n: (1, 0)), socket)

    # ---- Sedari ------------------------------------------------------------------------------------------------------------------

    def sedari(m):
        """One mind in many bodies: a great bell with a face and its small ones, joined by threads of light. Its arms bend in silk.gdshader."""
        small = [((-1.25, -.30, .10), .34), ((1.20, -.42, .42), .30), ((.95, .75, -.25), .26), ((-.85, .85, .75), .24), ((-.80, -.95, -.75), .22), ((.68, -1.0, -.55), .20)]
        eye, r = (.31, -.70, .98), .175
        bones = {"root": ((0, 0, 0), (0, 0, .4), None, 1), "bell": ((0, 0, .55), (0, 0, 1.4), "root", 1), **eyed(eye, r, "bell"), "brow_r": ((.10, -.84, 1.18), (.50, -.70, 1.20), "bell", .1)}
        for i, (at, size) in enumerate(small):
            bones[f"kin{i}"] = (at, tuple(Vector(at) + Vector((0, 0, size))), "root", size)
        m.skeleton(both(bones))

        def body(at, size, count, bone, great):
            c = Vector(at)
            along = lambda co, n: (0, 0)
            m.bind(m.ink(part(m, "silk", lambda q: bell(q, at, size, size * .95, .07)), along), bone)
            m.bind(part(m, "glow", lambda q: ball(q, tuple(c + Vector((0, size * (.18 if great else 0), size * .44))), (size * .20, size * .20, size * .15))), bone)
            if great:
                def ribs(q):
                    for i in range(9):
                        a = 2 * PI * i / 9
                        limb(q, [(tuple(c + Vector((math.cos(a) * size * x, math.sin(a) * size * x, size * z))), size * w) for x, z, w in ((.10, .42, .03), (.45, .58, .028), (.82, .18, .014))], 5, 6)
                m.bind(m.ink(part(m, "silk", ribs), along), bone)
            for i in range(count):
                a = 2 * PI * i / count + m.rng.uniform(-.2, .2)
                inner = i % 3 == 0
                root = c + Vector((math.cos(a), math.sin(a), 0)) * size * (.30 if inner else .86)
                long, turn, phase = size * m.rng.uniform(1.5, 2.1) * (1.15 if inner else 1), m.rng.uniform(-1, 1), m.rng.random()
                w = size * (.085 if inner else .03)
                spot = lambda t: root + Vector((math.cos(a + turn * t) * size * .13 * math.sin(4 * t), math.sin(a + turn * t) * size * .13 * math.sin(4 * t), -long * t + size * .04))

                def arm(q):
                    limb(q, [(tuple(spot(t)), w * (1 - .88 * t)) for t in (0, .2, .4, .6, .8, .93)], 6, 8, .35 if inner else 1)
                    if not inner:
                        ball(q, tuple(spot(1) + Vector((0, 0, long * .06))), (size * .026,) * 3, 1)
                m.bind(m.ink(part(m, "silk", arm), lambda co, n: ((root.z + size * .04 - co.z) / long * (1 if not inner else .9), phase)), bone)
        body((0, 0, .55), .92, 18, "bell", True)
        for i, (at, size) in enumerate(small):
            body(at, size, 9, f"kin{i}", False)
            thread = part(m, "glow", lambda q: limb(q, [(tuple(Vector(at) + Vector((0, 0, size * .5))), .007), (tuple(Vector(at) * .62 + Vector((0, .10, .75))), .005), ((0, .17, .95), .009)], 8, 5))
            m.bind(thread, (f"kin{i}", "bell"), 3)

        # the mask: a darker skin around the eyes, that melts into the bell
        def mask(q):
            for s in (-1, 1):
                ball(q, (s * .30, -.66, .97), (.225, .13, .205), 3)
            ball(q, (0, -.72, .95), (.20, .08, .10), 3)
        skin = flesh(m, "pelt", mask, .022, 5, triangles=4200)
        m.ink(skin, lambda co, n: (.25 + .75 * spots(co, 9), max(0, 1 - abs(co.x) * 5) * .8))
        m.bind(skin, "bell")
        eyes(m, eye, r, "pelt", .70, .34, marks=(.85, 0))
        for s, side in ((-1, "_l"), (1, "_r")):
            brow = part(m, "pelt", lambda q: limb(q, [((s * .10, -.87, 1.185), .020), ((s * .29, -.885, 1.215), .030), ((s * .51, -.74, 1.17), .012)], 7, 9))
            m.bind(m.ink(brow, lambda co, n: (1, 0)), "brow" + side)
            part_ = part(m, "window", lambda q: [ball(q, (s * x, y, z), (.024,) * 3, 2) for x, y, z in ((.12, -.885, 1.30), (.27, -.80, 1.36), (.42, -.68, 1.36))])
            m.bind(part_, "bell")

    # ---- Okhul -------------------------------------------------------------------------------------------------------------------

    def okhul(m):
        """A slow giant of stone with a furnace in its mouth. What it eats grows on its back."""
        eye, r = (.225, -.985, 1.055), .115
        bones = {
            "root": ((0, .10, -.75), (0, .10, -.45), None, .7), "spine": ((0, .10, -.50), (0, .14, .20), "root", .75), "chest": ((0, .14, .20), (0, .14, .85), "spine", .85),
            "head": ((0, -.25, .80), (0, -.70, 1.05), "chest", .46), "jaw": ((0, -.40, .66), (0, -1.0, .55), "head", .26), "brow_r": ((.04, -1.02, 1.17), (.44, -.92, 1.20), "head", .13),
            "arm_r": ((.90, .12, .66), (1.34, .02, .10), "chest", .36), "fore_r": ((1.34, .02, .10), (1.62, -.12, -.52), "arm_r", .33), "hand_r": ((1.62, -.12, -.52), (1.72, -.22, -.92), "fore_r", .33),
            "leg_r": ((.42, .06, -.58), (.54, -.04, -1.42), "root", .34), "foot_r": ((.54, -.04, -1.36), (.56, -.34, -1.50), "leg_r", .30), **eyed(eye, r, "head")}
        m.skeleton(both(bones))

        def skin(q):
            ball(q, (0, .10, .18), (.95, .74, .80))
            ball(q, (0, .22, .72), (.78, .66, .52))
            ball(q, (0, -.05, -.45), (.70, .58, .50))
            ball(q, (0, -.16, .84), (.42, .40, .34))
            ball(q, (0, -.58, 1.00), (.52, .48, .37))
            ball(q, (0, -.84, .90), (.42, .26, .13))
            ball(q, (0, -.72, .56), (.46, .36, .13))
            for s in (-1, 1):
                ball(q, (s * .38, -.52, .76), (.18, .30, .26))
                ball(q, (s * .86, .12, .62), (.42, .42, .40))
                limb(q, [((s * .42, .02, -.60), .32), ((s * .52, -.04, -1.0), .27), ((s * .54, -.06, -1.42), .30)])
                ball(q, (s * .55, -.16, -1.46), (.34, .42, .17))
                limb(q, [((s * .92, .12, .60), .34), ((s * 1.32, .02, .10), .24), ((s * 1.58, -.10, -.42), .33), ((s * 1.68, -.18, -.74), .34)])
                for k in range(3):
                    a = -.7 + k * .7
                    limb(q, [((s * 1.70, -.18 + a * .32, -.86), .13), ((s * (1.76 - .04 * k), -.26 + a * .44, -1.12), .105), ((s * 1.66, -.34 + a * .38, -1.32), .055)], 5)
        o = flesh(m, "rind", skin, .034, 3, .06, 3.2, triangles=30000)
        cracks = lambda co: max(0, 1 - abs(noise.noise(co * 1.9 + Vector((3, 1, 8)))) * 30) * min(1, max(0, 6 * noise.noise(co * 1.1 + Vector((9, 4, 2))) + .4)) * (1 if co.z < .7 else 0)
        m.ink(o, lambda co, n: (cracks(co), max(0, n.z) * .8 * spots(co, 2.2) + max(0, 1 - (co - Vector((0, -1.0, .72))).length * 2.6)))
        m.bind(o, [n for n in m.bones if n.split("_")[0] in ("spine", "chest", "head", "jaw", "arm", "fore", "hand", "leg", "foot")])
        for s, side in ((-1, "_l"), (1, "_r")):
            brow = flesh(m, "rind", lambda q: limb(q, [((s * .03, -1.02, 1.14), .070), ((s * .22, -1.07, 1.20), .092), ((s * .46, -.92, 1.21), .060)], 7, 10), .02, 2, .03, 7, triangles=900)
            m.bind(m.ink(brow, lambda co, n: (0, .55)), "brow" + side)
        eyes(m, eye, r, "rind", .66, .28, .62, "head", (0, .25))
        m.bind(part(m, "ember", lambda q: ball(q, (0, -.66, .71), (.34, .28, .10))), ("head", "jaw"), 2)

        def teeth(low):
            def draw(q):
                for i, a in enumerate((-1.15, -.70, -.24, .24, .70, 1.15)):
                    x, y = math.sin(a) * .36, -.72 - math.cos(a) * .28
                    tube(q, (x, y, .63 if low else .84), [(0, .06), ((.15 if i in (0, 5) else .11) * (1 if low else -1), .012)], 6, axis="Z")
            return draw
        m.bind(part(m, "dark", teeth(True), .004), "jaw")
        m.bind(part(m, "dark", teeth(False), .004), "head")

        def spines(q):
            for i in range(30):
                a, z = m.rng.uniform(-1.35, 1.35), m.rng.uniform(.35, 1.05)
                at = Vector((math.sin(a) * (1.0 - .35 * z), .14 + math.cos(a) * .52, .10 + z * .95))
                way = Vector((math.sin(a) * .75, math.cos(a) * .7, .35 + z)).normalized()
                one = bmesh.new()
                l, w = m.rng.uniform(.35, .95), m.rng.uniform(.06, .13)
                tube(one, (0, 0, 0), [(0, w), (l * .75, w * .9), (l, w * .1)], 6, axis="Z")
                b.shift(one, T(at) @ Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4())
                mesh = bpy.data.meshes.new("spine")
                one.to_mesh(mesh)
                one.free()
                q.from_mesh(mesh)
        o = part(m, "crystal", spines)
        for p in o.data.polygons:
            p.use_smooth = False
        m.bind(o, "chest")

    # ---- Velim -------------------------------------------------------------------------------------------------------------------

    def velim(m):
        """A seed that walks: roots for legs, a crown of petals that shows what it feels, and a third eye on a stalk."""
        eye, r = (.175, -.42, 1.02), .125
        n = 11
        crown = [2 * PI * (i + .5) / n - PI / 2 for i in range(n)]
        petal = lambda a, t, k=1.0: Vector((math.cos(a) * (.24 + .88 * t * k), .10 + .05 * t - .20 * t * t, .98 + math.sin(a) * (.26 + .74 * t * k)))
        bones = {
            "root": ((0, .04, -.95), (0, .04, -.70), None, .4), "spine": ((0, .05, -.70), (0, .06, -.05), "root", .42), "chest": ((0, .06, -.05), (0, .0, .50), "spine", .36),
            "neck": ((0, .0, .50), (0, -.04, .82), "chest", .30), "head": ((0, -.04, .82), (0, -.10, 1.24), "neck", .34), "jaw": ((0, -.20, .82), (0, -.46, .72), "head", .14), "mouth_r": ((.17, -.37, .82), (.24, -.35, .82), "head", .07),
            "stalk": ((0, -.12, 1.26), (0, -.22, 1.62), "head", .08), "arm_r": ((.26, -.04, .34), (.72, -.10, .10), "chest", .11), "fore_r": ((.72, -.10, .10), (1.12, -.24, .12), "arm_r", .09), "hand_r": ((1.12, -.24, .12), (1.34, -.36, .22), "fore_r", .10), **eyed(eye, r, "head")}
        for i, a in enumerate(crown):
            bones[f"petal{i}"] = (tuple(petal(a, 0)), tuple(petal(a, .5)), "head", .2)
            bones[f"tip{i}"] = (tuple(petal(a, .5)), tuple(petal(a, 1)), f"petal{i}", .2)
        for i in range(7):
            a = 2 * PI * i / 7 + .2
            bones[f"leg{i}"] = ((math.cos(a) * .30, .04 + math.sin(a) * .28, -.70), (math.cos(a) * .95, .04 + math.sin(a) * .9, -1.45), "root", .13)
        m.skeleton(both(bones))

        def skin(q):
            limb(q, [((0, .04, -.74), .26), ((0, .06, -.42), .41), ((0, .05, .05), .33), ((0, .02, .42), .21), ((0, -.02, .72), .15), ((0, -.04, .9), .16)], 10, 16)
            ball(q, (0, -.10, 1.02), (.34, .32, .33))
            ball(q, (0, -.24, .90), (.28, .20, .15))
            ball(q, (0, -.27, .76), (.21, .17, .055))
            for i in range(7):
                a = 2 * PI * i / 7 + .2
                c, s = math.cos(a), math.sin(a)
                limb(q, [((c * .12, .04 + s * .12, -.66), .17), ((c * .55, .04 + s * .50, -.76), .115), ((c * .82, .04 + s * .76, -1.22), .085), ((c * 1.08, .04 + s * 1.0, -1.58), .040)], 7)
                limb(q, [((c * .80, .04 + s * .74, -1.2), .065), ((math.cos(a + .35) * .95, .04 + math.sin(a + .35) * .9, -1.45), .042), ((math.cos(a + .5) * 1.12, .04 + math.sin(a + .5) * 1.05, -1.58), .022)], 5)
            for s in (-1, 1):
                limb(q, [((s * .16, .0, .36), .12), ((s * .46, -.06, .22), .085), ((s * .74, -.10, .10), .070), ((s * 1.10, -.24, .12), .060), ((s * 1.18, -.28, .15), .065)], 7)
                for x, y, z in ((.30, -.10, .24), (.26, -.26, .16), (.20, -.02, -.02), (.10, -.24, .14)):
                    at = Vector((s * 1.18, -.28, .15))
                    way = Vector((s * x, y, z))
                    limb(q, [(tuple(at), .045), (tuple(at + way * .55 + Vector((0, 0, .03))), .034), (tuple(at + way), .014)], 5, 8)
        o = flesh(m, "bark", skin, .021, 4, .022, 7, triangles=20000)

        def marks(co, n):
            rings = .5 + .5 * math.sin(co.z * 30 + 4 * noise.noise(co * 3))
            face = max(0, 1 - (co - Vector((0, -.46, .92))).length * 2.4)
            return (rings ** 3 * (1 if co.z < .7 else .25) + spots(co, 6) * .5) * (1 - face), max(face * 1.3, max(0, -n.y) * .5 * (1 if co.z > -.6 else 0))
        m.ink(o, marks)
        m.bind(o, [n for n in m.bones if n[:3] in ("spi", "che", "nec", "hea", "jaw", "arm", "for", "han", "leg", "mou")])
        lips = part(m, "gum", lambda q: ball(q, (0, -.36, .815), (.17, .085, .030), 4))
        m.bind(m.ink(lips, lambda co, n: (1, 0)), ("head", "jaw", "mouth_l", "mouth_r"), 1)
        eyes(m, eye, r, "bark", .66, .30, marks=(.5, .35))

        def leaf(q, a, long, wide, back):
            rows = []
            side = Vector((-math.sin(a), 0, math.cos(a)))
            for i in range(15):
                t = i / 14
                w = wide * math.sin(PI * min(1, t * .90 + .10)) ** .8 * (1 - .15 * t)
                at = petal(a, t, long) + Vector((0, back, 0))
                rows.append([q.verts.new(at + side * x * w + Vector((0, -abs(x) ** 1.5 * w * .30 - .015 * math.sin(t * 20) * abs(x), 0))) for x in (-1, -.62, -.22, 0, .22, .62, 1)])
            faces = [q.faces.new((c[i], c[i + 1], d[i + 1], d[i])) for c, d in zip(rows, rows[1:]) for i in range(6)]
            bmesh.ops.recalc_face_normals(q, faces=faces)
            bmesh.ops.solidify(q, geom=faces, thickness=.018)
        for i, a in enumerate(crown):
            for long, wide, back in ((1.0, .20, .05), (.70, .15, -.05)):
                aa = a if long == 1 else a + PI / n
                o = part(m, "bark", lambda q: leaf(q, aa, long, wide, back))
                side = Vector((-math.sin(aa), 0, math.cos(aa)))

                def veins(co, n):
                    off, far = abs((co - petal(aa, 0)).dot(side)), (co - petal(aa, 0)).length
                    return max(0, 1 - off * 60) + .7 * max(0, math.sin((far * 1.0 + off * 1.4) * 42)) ** 6, .15 + far * 1.1
                m.bind(m.ink(o, veins), (f"petal{i}", f"tip{i}"), 2)
        o = part(m, "bark", lambda q: (limb(q, [((0, -.10, 1.24), .045), ((0, -.10, 1.44), .030), ((0, -.20, 1.62), .035)], 7, 9), ball(q, (0, -.23, 1.66), (.075,) * 3, 3)))
        m.bind(m.ink(o, lambda co, n: (.3, .5)), ("head", "stalk"), 2)
        m.bind(part(m, "window", lambda q: ball(q, (0, -.275, 1.66), (.052,) * 3, 3)), "stalk")
        for i in range(14):
            a, far = m.rng.uniform(0, 2 * PI), m.rng.uniform(.9, 1.35)
            seed = m.pivot("float", (math.cos(a) * far, .2 + .5 * math.sin(a) * far, m.rng.uniform(.4, 1.75)))
            part(m, "window", lambda q: ball(q, (0, 0, 0), (.018,) * 3, 1), parent=seed)

    # ---- Tarrow ------------------------------------------------------------------------------------------------------------------

    def tarrow(m):
        """Born in a hull: long, thin, with four arms, and never far from its suit. Only head and hands are bare."""
        eye, r = (.155, -.335, 1.235), .118
        bones = {
            "root": ((0, .08, -.80), (0, .08, -.55), None, .25), "spine": ((0, .08, -.62), (0, .04, .0), "root", .25), "chest": ((0, .04, .0), (0, .04, .55), "spine", .33), "neck": ((0, .04, .55), (0, -.04, .92), "chest", .13), "head": ((0, -.04, .92), (0, -.06, 1.42), "neck", .32),
            "jaw": ((0, -.12, 1.00), (0, -.38, .93), "head", .13), "mouth_r": ((.10, -.365, 1.02), (.18, -.33, 1.02), "head", .06), "brow_r": ((.05, -.42, 1.38), (.26, -.34, 1.40), "head", .08),
            "ear_r": ((.20, .06, 1.38), (.33, .20, 1.56), "head", .10), "eartip_r": ((.33, .20, 1.56), (.40, .42, 1.62), "ear_r", .08),
            "arm_r": ((.30, .04, .46), (.74, .04, .20), "chest", .10), "fore_r": ((.74, .04, .20), (1.06, -.26, .30), "arm_r", .085), "hand_r": ((1.06, -.26, .30), (1.22, -.44, .40), "fore_r", .09),
            "low_arm_r": ((.27, .04, .06), (.62, .02, -.20), "chest", .095), "low_fore_r": ((.62, .02, -.20), (.86, -.28, -.26), "low_arm_r", .08), "low_hand_r": ((.86, -.28, -.26), (.96, -.46, -.24), "low_fore_r", .085),
            "leg_r": ((.13, .10, -.78), (.24, -.04, -1.18), "root", .16), "shin_r": ((.24, -.04, -1.18), (.22, .10, -1.60), "leg_r", .13), "foot_r": ((.22, .10, -1.60), (.23, -.16, -1.68), "shin_r", .12), **eyed(eye, r, "head")}
        m.skeleton(both(bones))
        arms = (("arm_r", "fore_r", "hand_r"), ("low_arm_r", "low_fore_r", "low_hand_r"))
        at = lambda name, k=0: Vector(m.bones[name][k])

        def suit(q):
            limb(q, [((0, .10, -.84), .24), ((0, .07, -.46), .21), ((0, .03, .04), .29), ((0, .05, .42), .32), ((0, .03, .62), .22), ((0, .02, .74), .17)], 9, 18)
            for s in (-1, 1):
                limb(q, [((s * .12, .10, -.78), .19), ((s * .23, -.05, -1.18), .145), ((s * .22, .09, -1.52), .125)])
                ball(q, (s * .225, -.02, -1.62), (.13, .25, .09))
                for a, f, h in arms:
                    k = 1 if a == "arm_r" else .88
                    p = [Vector((s * v.x, v.y, v.z)) for v in (at(a), at(f), at(h))]
                    limb(q, [(tuple(p[0] * .82 + Vector((0, 0, .05))), .12 * k), (tuple((p[0] + p[1]) / 2), .100 * k), (tuple(p[1]), .088 * k), (tuple((p[1] + p[2]) / 2), .082 * k), (tuple(p[2]), .078 * k)], 7)
        o = flesh(m, "weave", suit, .022, 4, .006, 12, triangles=17000)

        def folds(co, n):
            side = max(0, 1 - abs(abs(co.x) - .24 + .05 * co.z) * 14) if co.z < .55 and co.z > -.75 and abs(co.x) < .34 else 0
            return max(side, max(0, math.sin(co.z * 34 + 2 * noise.noise(co * 4))) ** 4 * .35 * (1 if co.z < -.3 else 0)), max(0, 1 - abs(co.z + 1.60) * 6) * .9
        m.ink(o, folds)
        m.bind(o, [n for n in m.bones if n.split("_")[0] in ("spine", "chest", "neck", "arm", "fore", "hand", "low", "leg", "shin", "foot") and not n.startswith("low_l") and not n.startswith("low_r") or n.startswith("low_") and n.count("_") == 2])

        def bare(q):
            limb(q, [((0, .03, .60), .12), ((0, -.01, .80), .105), ((0, -.02, .98), .13)], 7, 14)
            ball(q, (0, -.05, 1.24), (.30, .32, .31))
            ball(q, (0, .16, 1.34), (.22, .30, .21))
            ball(q, (0, -.22, 1.06), (.19, .19, .10))
            ball(q, (0, -.20, .965), (.155, .165, .055))
            for s in (-1, 1):
                ball(q, (s * .20, -.16, 1.12), (.12, .16, .12))
                limb(q, [((s * .17, .04, 1.36), .080), ((s * .33, .18, 1.55), .055), ((s * .40, .40, 1.62), .022)], 7, 10, .5)
        o = flesh(m, "pelt", bare, .017, 4, .008, 9, triangles=14000)

        def coat(co, n):
            face = max(0, 1 - (co - Vector((0, -.40, 1.10))).length * 2.6)
            stripes = max(0, math.sin(co.y * 26 + abs(co.x) * 14 + 2 * noise.noise(co * 5))) ** 2 * (1 if co.y > -.12 else max(0, 1 - (-.12 - co.y) * 6))
            return stripes * (1 - face) + spots(co, 16) * .35, face * 1.2
        m.ink(o, coat)
        m.bind(o, ("neck", "head", "jaw", "mouth_l", "mouth_r", "ear_l", "ear_r", "eartip_l", "eartip_r"))
        for s, side in ((-1, "_l"), (1, "_r")):
            for a, f, h in arms:
                name = h[:-2] + side
                p, way = Vector(m.bones[name][0]), (Vector(m.bones[name][1]) - Vector(m.bones[name][0])).normalized()
                across = way.cross(Vector((0, 0, 1))).normalized()

                def hand(q):
                    ball(q, tuple(p + way * .08), (.068, .075, .045))
                    limb(q, [(tuple(p - way * .06), .058), (tuple(p + way * .06), .055)], 4, 10)
                    for x, l in ((-1, .22), (0, .26), (1, .22)):
                        limb(q, [(tuple(p + way * .08 + across * x * .035), .032), (tuple(p + way * (.08 + l * .55) + across * x * .075 + Vector((0, 0, .02))), .026), (tuple(p + way * (.08 + l) + across * x * .085 - Vector((0, 0, .03))), .012)], 5, 8)
                    limb(q, [(tuple(p + way * .04), .030), (tuple(p + way * .12 - across * s * .10), .024), (tuple(p + way * .20 - across * s * .11), .011)], 5, 8)
                o = flesh(m, "pelt", hand, .013, 3, triangles=1500)
                m.bind(m.ink(o, lambda co, n: (.4 * spots(co, 14), .2)), name)
                cuff = Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4()

                def band(q):
                    one = bmesh.new()
                    ring(one, .078, .016, .035, 20)
                    b.shift(one, T(p - way * .03) @ cuff)
                    mesh = bpy.data.meshes.new("band")
                    one.to_mesh(mesh)
                    one.free()
                    q.from_mesh(mesh)
                m.bind(part(m, "hull", band, .004), name)
            brow = part(m, "pelt", lambda q: limb(q, [((s * .045, -.415, 1.365), .022), ((s * .16, -.405, 1.405), .032), ((s * .28, -.31, 1.395), .014)], 6, 8))
            m.bind(m.ink(brow, lambda co, n: (1, 0)), "brow" + side)
        lips = part(m, "gum", lambda q: ball(q, (0, -.355, 1.012), (.115, .055, .020), 4))
        m.bind(m.ink(lips, lambda co, n: (1, 0)), ("head", "jaw", "mouth_l", "mouth_r"), 1)
        eyes(m, eye, r, "pelt", .74, .40, .55, marks=(.9, 0))
        m.bind(part(m, "visor", lambda q: ball(q, (0, .02, 1.27), (.52, .56, .50), 4)), "head")
        m.bind(part(m, "hull", lambda q: (ring(q, .30, .05, .05, 40, centre=(0, .02, .80)), ring(q, .535, .022, .05, 44, axis="Y", centre=(0, .12, 1.27), start=0, end=PI)), .008), "neck")
        m.bind(part(m, "window", lambda q: [box(q, (s * .53, .10, 1.30), (.05, .10, .07)) for s in (-1, 1)], .006), "head")
        m.bind(part(m, "hull", lambda q: ([box(q, (s * .30, .05, .60), (.20, .30, .09)) for s in (-1, 1)], box(q, (0, -.285, .24), (.32, .08, .34))), .02), "chest")
        m.bind(part(m, "paint", lambda q: (box(q, (0, -.33, .32), (.22, .03, .10)), [box(q, (s * .30, .05, .65), (.14, .22, .03)) for s in (-1, 1)]), .008), "chest")
        m.bind(part(m, "glow", lambda q: [box(q, (x, -.33, .16), (.045, .02, .045)) for x in (-.10, 0, .10)], .003), "chest")
        m.bind(part(m, "dark", lambda q: (box(q, (0, .42, .28), (.46, .24, .66)), [tube(q, (s * .15, .46, -.22), [(0, .06), (.05, .075), (.20, .055)], 16, axis="Z") for s in (-1, 1)]), .02), "chest")
        m.bind(part(m, "hull", lambda q: [tube(q, (s * .29, .44, -.02), [(0, .04), (.04, .095), (.52, .095), (.58, .04)], 18, axis="Z") for s in (-1, 1)], .004), "chest")
        m.bind(part(m, "hull", lambda q: (ring(q, .235, .03, .045, 28, centre=(0, .085, -.60)), box(q, (0, -.17, -.60), (.13, .05, .11))), .008), "root")
        line = m.pivot("sway", (0, .54, .10))
        part(m, "window", lambda q: limb(q, [((0, 0, 0), .014), ((.35, .30, -.45), .014), ((-.25, .55, -.90), .014), ((.30, .75, -1.35), .014), ((.9, .60, -1.6), .014)], 10, 6), 0, line)
        tool = m.pivot("float", (1.10, -.45, 1.10))
        part(m, "hull", lambda q: (ball(q, (0, 0, 0), (.13, .13, .13), 3), tube(q, (0, -.08, 0), [(-.16, .05), (0, .07)], 14)), .004, tool)
        part(m, "glow", lambda q: ball(q, (0, -.225, 0), (.045, .02, .045), 2), 0, tool)
        part(m, "paint", lambda q: ring(q, .135, .012, .025, 24), 0, tool)

    return (sedari, okhul, velim, tarrow)
