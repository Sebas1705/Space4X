"""The four species, alive, about three units tall, looking to -Y. Each has also the station that it builds over its worlds, about three units wide."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def species(b):
    box, tube, ring = b.box, b.tube, b.ring

    # ---- soft shapes ----------------------------------------------------------------------------------------------------------

    def curve(points, steps):
        """A smooth way through some points; each has a place and a radius."""
        p = [Vector((*q[0], q[1])) for q in points]
        p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
        out = []
        for i in range(1, len(p) - 2):
            for k in range(steps):
                t = k / steps
                out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
        return out + [p[-2]]

    def limb(bm, points, steps=8, segments=12, flat=1.0):
        """A limb along a curve. flat < 1 makes it a ribbon."""
        way, rings, side = curve(points, steps), [], None
        for i, q in enumerate(way):
            along = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).to_3d().normalized()
            side = (side - along * side.dot(along)).normalized() if side else along.orthogonal().normalized()
            up = along.cross(side)
            rings.append([bm.verts.new(q.to_3d() + (side * math.cos(a) + up * math.sin(a) * flat) * max(.002, q[3])) for a in (2 * PI * k / segments for k in range(segments))])
        faces = [bm.faces.new((a[k], a[(k + 1) % segments], c[(k + 1) % segments], c[k])) for a, c in zip(rings, rings[1:]) for k in range(segments)]
        faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
        bmesh.ops.recalc_face_normals(bm, faces=faces)

    def ball(bm, at, size, detail=3, matrix=None):
        q = (matrix or Matrix.Identity(4)).copy()
        bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1, matrix=T(at) @ q @ Matrix.Diagonal((*size, 1)))

    def part(m, material, draw, bevel=0.0, parent=None, mirror=False):
        bm = bmesh.new()
        draw(bm)
        return m.add(bm, material, bevel, mirror=mirror, parent=parent)

    def flesh(m, material, draw, voxel=.03, smooth=6, bumps=0.0, grain=4.0, parent=None, mirror=False, triangles=9000):
        """Melts simple shapes into one skin."""
        o = part(m, material, draw, parent=None, mirror=mirror)
        bpy.context.view_layer.objects.active = o
        r = o.modifiers.new("skin", "REMESH")
        r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voxel, True
        s = o.modifiers.new("soft", "SMOOTH")
        s.factor, s.iterations = .5, smooth
        for name in ("skin", "soft"):
            bpy.ops.object.modifier_apply(modifier=name)
        if bumps:
            normals = [v.normal.copy() for v in o.data.vertices]
            for v, n in zip(o.data.vertices, normals):
                v.co += n * bumps * (noise.noise(v.co * grain) + .5 * noise.noise(v.co * grain * 2.3))
        count = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if count > triangles:
            d = o.modifiers.new("fewer", "DECIMATE")
            d.ratio = triangles / count
            bpy.ops.object.modifier_apply(modifier="fewer")
        for p in o.data.polygons:
            p.use_smooth = True
        o.parent = parent
        return o

    def bell(bm, at, r, h, frill=0.0, waves=9, segments=54):
        """The body of a creature that floats: thin, open below, with a wavy edge."""
        rings = []
        inside = [] if frill > .065 else [(.97, -.06), (.90, .04), (.70, .34), (.40, .56), (.02, .66)]
        outside = [(math.sin(t * PI / 32 * 1.02 + .01), math.cos(t * PI / 32)) for t in range(17)] + [(1.01, -.05), (1.02, -.10)]
        for k, z in outside + inside:
            low = max(0, 1 - z * 3)
            rings.append([bm.verts.new((at[0] + math.cos(a) * r * k * (1 + frill * low * math.sin(waves * a)), at[1] + math.sin(a) * r * k * (1 + frill * low * math.sin(waves * a)), at[2] + h * (z - .5 * frill * low * math.cos(waves * a)))) for a in (2 * PI * i / segments for i in range(segments))])
        faces = [bm.faces.new((a[i], a[(i + 1) % segments], c[(i + 1) % segments], c[i])) for a, c in zip(rings, rings[1:]) for i in range(segments)]
        faces += [bm.faces.new(rings[0][::-1])] + ([bm.faces.new(rings[-1])] if inside else [])
        bmesh.ops.recalc_face_normals(bm, faces=faces)

    # ---- the four species -------------------------------------------------------------------------------------------------------

    def sedari(m):
        """One mind in many bodies: a great bell and its small ones, joined by threads of light."""
        def body(at, size, count, great):
            whole = m.pivot("float", at)
            top = m.pivot("pulse", (0, 0, 0))
            top.parent = whole
            part(m, "silk", lambda q: bell(q, (0, 0, 0), size, size * .95, .07), parent=top)
            part(m, "glow", lambda q: ball(q, (0, 0, size * .44), (size * .20, size * .20, size * .15)), parent=top)
            if great:
                part(m, "silk", lambda q: [limb(q, [((math.cos(a) * size * .10, math.sin(a) * size * .10, size * .42), size * .03), ((math.cos(a) * size * .45, math.sin(a) * size * .45, size * .58), size * .028), ((math.cos(a) * size * .82, math.sin(a) * size * .82, size * .18), size * .014)], 5, 6) for a in (2 * PI * i / 9 for i in range(9))], parent=top)

                def eyes(q):
                    for i in range(9):
                        a = 2 * PI * (i + .5) / 9
                        ball(q, (math.cos(a) * size * .97, math.sin(a) * size * .97, size * .16), (size * .045,) * 3, 2)
                part(m, "glow", eyes, parent=top)
            for i in range(count):
                a = 2 * PI * i / count + m.rng.uniform(-.2, .2)
                inner = i % 3 == 0
                r = size * (.30 if inner else .86)
                hang = m.pivot("sway", (math.cos(a) * r, math.sin(a) * r, 0))
                hang.parent = whole
                long = size * m.rng.uniform(1.5, 2.1) * (1.15 if inner else 1)
                turn = m.rng.uniform(-1, 1)

                def arm(q, w=size * (.085 if inner else .03)):
                    limb(q, [((math.cos(a + turn * t) * size * .16 * math.sin(5 * t + i), math.sin(a + turn * t) * size * .16 * math.sin(5 * t + i), -long * t + size * .04), w * (1 - .88 * t)) for t in (0, .2, .4, .6, .8, 1)], 5, 8, .35 if inner else 1)
                part(m, "silk", arm, parent=hang)
                if not inner:
                    end = (math.cos(a + turn) * size * .16 * math.sin(5 + i), math.sin(a + turn) * size * .16 * math.sin(5 + i), -long + size * .04)
                    part(m, "glow", lambda q: ball(q, end, (size * .026,) * 3, 1), parent=hang)
        body((0, 0, .55), .92, 18, True)
        small = [((-1.25, -.30, .10), .34), ((1.20, -.42, .42), .30), ((.95, .75, -.25), .26), ((-.85, .85, .75), .24), ((-.80, -.85, -.55), .22), ((.62, -.95, -.35), .20)]
        for at, size in small:
            body(at, size, 9, False)
            part(m, "glow", lambda q: limb(q, [(tuple(Vector(at) + Vector((0, 0, size * .5))), .007), (tuple(Vector(at) * .62 + Vector((0, 0, .75))), .005), ((0, 0, .95), .009)], 8, 5))

    def okhul(m):
        """A slow giant of stone with a furnace in its mouth. What it eats grows on its back."""
        def trunk(q):
            ball(q, (0, .10, .18), (.95, .74, .80))
            ball(q, (0, .22, .72), (.78, .66, .52))
            ball(q, (0, -.05, -.45), (.70, .58, .50))
            for s in (-1, 1):
                ball(q, (s * .86, .12, .62), (.42, .42, .40))
                limb(q, [((s * .42, .02, -.60), .32), ((s * .52, -.04, -1.0), .27), ((s * .54, -.06, -1.42), .30)])
                ball(q, (s * .55, -.16, -1.46), (.34, .42, .17))
        flesh(m, "basalt", trunk, .045, 3, .075, 3.2)
        for s in (-1, 1):
            arm = m.pivot("sway", (s * 1.02, .08, .62))

            def draw(q):
                limb(q, [((0, 0, 0), .33), ((s * .26, -.10, -.55), .24), ((s * .20, -.34, -1.10), .33), ((s * .10, -.46, -1.42), .36)])
                for k in range(3):
                    a = -.7 + k * .7
                    limb(q, [((s * .10 + math.sin(a) * .22, -.60, -1.50), .13), ((s * .08 + math.sin(a) * .32, -.76, -1.72), .10), ((s * .06 + math.sin(a) * .26, -.70, -1.94), .05)], 5)
            flesh(m, "basalt", draw, .04, 3, .055, 3.6, arm)
            part(m, "ember", lambda q: [box(q, (0, 0, 0), (.05, .02, .22), matrix=T((s * .47, -.24, -.55 - k * .16)) @ R(s * .5, 4, "Z") @ R(.5 - k * .5, 4, "Y")) for k in range(3)], .004, arm)
        head = m.pivot("nod", (0, -.42, .80))
        flesh(m, "basalt", lambda q: (ball(q, (0, -.14, .10), (.46, .46, .34)), ball(q, (0, -.40, .22), (.40, .20, .13)), [ball(q, (s * .34, -.14, .02), (.17, .28, .24)) for s in (-1, 1)]), .032, 2, .045, 5, head)
        part(m, "ember", lambda q: [ball(q, (s * .19, -.56, .10), (.055, .04, .035), 2) for s in (-1, 1)], 0, head)
        part(m, "ember", lambda q: ball(q, (0, -.36, -.14), (.27, .17, .10)), 0, head)
        jaw = m.pivot("chew", (0, .05, -.10))
        jaw.parent = head
        flesh(m, "basalt", lambda q: (ball(q, (0, -.36, -.18), (.40, .30, .12)), [ball(q, (s * .30, -.16, -.10), (.12, .22, .14)) for s in (-1, 1)]), .03, 2, .035, 6, jaw)
        part(m, "dark", lambda q: [tube(q, (math.sin(a) * .31, -.36 - math.cos(a) * .24, -.12), [(0, .055), (.15, .012)], 6, axis="Z") for a in (-1.2, -.72, -.24, .24, .72, 1.2)], .004, jaw)

        def spines(q):
            for i in range(26):
                a, z = m.rng.uniform(-1.35, 1.35), m.rng.uniform(.35, 1.05)
                at = Vector((math.sin(a) * (1.0 - .35 * z), .12 + math.cos(a) * .52, .10 + z * .95))
                way = Vector((math.sin(a) * .75, math.cos(a) * .7, .35 + z)).normalized()
                k = Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4()
                one = bmesh.new()
                l, r = m.rng.uniform(.35, .95), m.rng.uniform(.06, .13)
                tube(one, (0, 0, 0), [(0, r), (l * .75, r * .9), (l, r * .1)], 6, axis="Z")
                b.shift(one, T(at) @ k)
                mesh = bpy.data.meshes.new("spine")
                one.to_mesh(mesh)
                one.free()
                q.from_mesh(mesh)
        o = part(m, "crystal", spines)
        for p in o.data.polygons:
            p.use_smooth = False
        part(m, "ember", lambda q: [limb(q, [((x, -.58 + abs(x) * .20, z), .012), ((x * .8 + .05, -.64 + abs(x) * .18, z - .16), .02), ((x * 1.1, -.62 + abs(x) * .2, z - .34), .010)], 5, 6) for x, z in ((-.34, .30), (.30, .36), (.06, .12), (-.12, -.10))])

    def velim(m):
        """A seed that walks: roots for legs, leaves that turn to the light and eyes on stalks."""
        def trunk(q):
            limb(q, [((0, .04, -.72), .20), ((0, .08, -.35), .40), ((0, .04, .15), .34), ((0, -.02, .60), .19), ((0, -.10, .96), .16)], 10, 16)
            ball(q, (0, -.14, 1.10), (.27, .30, .30))
            for i in range(7):
                a = 2 * PI * i / 7 + .2
                c, s = math.cos(a), math.sin(a)
                limb(q, [((c * .12, .04 + s * .12, -.62), .15), ((c * .55, .04 + s * .50, -.72), .10), ((c * .82, .04 + s * .76, -1.22), .075), ((c * 1.08, .04 + s * 1.0, -1.58), .035)], 7)
                limb(q, [((c * .80, .04 + s * .74, -1.2), .055), ((math.cos(a + .35) * .95, .04 + math.sin(a + .35) * .9, -1.45), .035), ((math.cos(a + .5) * 1.12, .04 + math.sin(a + .5) * 1.05, -1.58), .018)], 5)
        flesh(m, "leaf", trunk, .03, 4, .03, 7, triangles=13000)

        def blade(q, long, wide, bend):
            rows = []
            for i in range(13):
                t = i / 12
                w = wide * math.sin(PI * min(1, t * .92 + .08)) ** .8 * (1 - .25 * t)
                y, z = long * t, bend * math.sin(t * 2.2) * long
                rows.append([q.verts.new((x * w, y, z + abs(x) ** 1.5 * w * .45 + .02 * math.sin(t * 22) * abs(x))) for x in (-1, -.6, -.15, 0, .15, .6, 1)])
            faces = [q.faces.new((r[i], r[i + 1], n[i + 1], n[i])) for r, n in zip(rows, rows[1:]) for i in range(6)]
            bmesh.ops.recalc_face_normals(q, faces=faces)
            bmesh.ops.solidify(q, geom=faces, thickness=.014)
        for k, (n, z, long, wide, up) in enumerate(((7, .62, 1.15, .24, .35), (6, .88, .85, .19, .85), (5, 1.30, .52, .12, 1.15))):
            for i in range(n):
                a = 2 * PI * (i + k * .5) / n + PI / 2
                stem = m.pivot("sway", (math.cos(a) * .12, -.02 * k + math.sin(a) * .12, z), (up, 0, a - PI / 2))
                part(m, "leaf", lambda q: blade(q, long, wide, .22), parent=stem)
                part(m, "paint", lambda q: limb(q, [((0, long * t, .22 * math.sin(t * 2.2) * long + .012), .012 * (1.1 - t)) for t in (0, .25, .5, .75, .96)], 4, 5), parent=stem)
        for i, (x, z) in enumerate(((-.17, .10), (0, .20), (.17, .10))):
            eye = m.pivot("sway", (x, -.34, 1.10 + z * .6))
            part(m, "leaf", lambda q: limb(q, [((0, .04, 0), .05), ((x * .3, -.10, .07), .03), ((x * .5, -.20, .10), .035)], 5, 8), parent=eye)
            part(m, "leaf", lambda q: ball(q, (x * .5, -.23, .11), (.072,) * 3, 2), parent=eye)
            part(m, "window", lambda q: ball(q, (x * .5, -.265, .11), (.052,) * 3, 2), parent=eye)
        for s in (-1, 1):
            arm = m.pivot("sway", (s * .26, -.10, .34))
            part(m, "leaf", lambda q: (limb(q, [((0, 0, 0), .10), ((s * .36, -.16, -.20), .06), ((s * .46, -.46, -.10), .045), ((s * .36, -.66, .10), .04)], 7), [limb(q, [((s * .36, -.66, .10), .032), ((s * .36 + x * .14, -.78, .18), .022), ((s * .36 + x * .10, -.80, .32), .008)], 5, 7) for x in (-1, 0, 1)]), parent=arm)
        for i in range(14):
            a, r = m.rng.uniform(0, 2 * PI), m.rng.uniform(.75, 1.35)
            seed = m.pivot("float", (math.cos(a) * r, math.sin(a) * r, m.rng.uniform(.4, 1.75)))
            part(m, "window", lambda q: ball(q, (0, 0, 0), (.018,) * 3, 1), parent=seed)

    def tarrow(m):
        """Born in a hull: long, thin, with four arms, and never far from its suit."""
        def trunk(q):
            limb(q, [((0, .10, -.78), .21), ((0, .06, -.42), .19), ((0, .02, .05), .28), ((0, .06, .42), .30), ((0, .02, .66), .14), ((0, -.10, 1.00), .10)], 9, 16)
            for s in (-1, 1):
                limb(q, [((s * .12, .10, -.78), .17), ((s * .22, -.06, -1.18), .12), ((s * .20, .10, -1.62), .08)])
                ball(q, (s * .20, .0, -1.66), (.10, .20, .06))
        flesh(m, "hide", trunk, .03, 4)
        part(m, "hull", lambda q: (ring(q, .27, .05, .10, 28, centre=(0, .04, .48)), [box(q, (s * .33, .06, .50), (.20, .30, .12)) for s in (-1, 1)], box(q, (0, -.24, .22), (.34, .10, .36)), [ring(q, .205, .035, .06, 24, centre=(0, .08, z)) for z in (-.30, -.52, -.74)]), .02)
        part(m, "paint", lambda q: (box(q, (0, -.30, .30), (.22, .03, .10)), [box(q, (s * .33, .06, .57), (.14, .22, .03)) for s in (-1, 1)]), .008)
        part(m, "glow", lambda q: [box(q, (x, -.30, .14), (.045, .02, .045)) for x in (-.10, 0, .10)], .003)
        part(m, "dark", lambda q: (box(q, (0, .42, .28), (.46, .24, .66)), [tube(q, (s * .15, .46, -.22), [(0, .06), (.05, .075), (.20, .055)], 16, axis="Z") for s in (-1, 1)]), .02)
        part(m, "hull", lambda q: [tube(q, (s * .29, .44, -.02), [(0, .04), (.04, .095), (.52, .095), (.58, .04)], 18, axis="Z") for s in (-1, 1)], .004)
        head = m.pivot("nod", (0, -.10, 1.02))
        flesh(m, "hide", lambda q: (ball(q, (0, -.02, .20), (.20, .24, .26)), ball(q, (0, .16, .30), (.15, .28, .17)), ball(q, (0, -.17, .08), (.12, .14, .11))), .022, 4, parent=head)
        part(m, "glow", lambda q: [ball(q, (s * .115, -.19, .22), (.055, .035, .075), 2, R(s * .35, 4, "Y")) for s in (-1, 1)], 0, head)
        part(m, "visor", lambda q: ball(q, (0, .0, .22), (.37, .42, .40), 4), 0, head)
        part(m, "hull", lambda q: (ring(q, .30, .045, .045, 36, centre=(0, 0, -.06)), ring(q, .40, .022, .05, 36, axis="Y", centre=(0, .10, .22), start=0, end=PI)), .008, head)
        part(m, "window", lambda q: [box(q, (s * .40, .06, .26), (.05, .09, .06)) for s in (-1, 1)], .006, head)
        for s in (-1, 1):
            for k, (z, reach, lift) in enumerate(((.46, 1.0, .10), (.12, .82, -.38))):
                arm = m.pivot("sway", (s * .30, .03, z))
                hand = Vector((s * .62 * reach, -.62, lift - .12))
                flesh(m, "hide", lambda q: (limb(q, [((0, 0, 0), .09), ((s * .46 * reach, -.02, -.34 + lift * .3), .065), (tuple(hand), .05)]), [limb(q, [(tuple(hand), .032), (tuple(hand + Vector((x * .06, -.12, .03))), .024), (tuple(hand + Vector((x * .05, -.20, -.03))), .012)], 5, 7) for x in (-1, 0, 1)]), .018, 3, parent=arm, triangles=2600)
                part(m, "hull", lambda q: [ring(q, .085, .022, .04, 20, centre=(s * .46 * reach * .5, -.01, (-.34 + lift * .3) * .5))], .004, arm)
        line = m.pivot("sway", (0, .54, .10))
        part(m, "window", lambda q: limb(q, [((0, 0, 0), .014), ((.35, .30, -.45), .014), ((-.25, .55, -.90), .014), ((.30, .75, -1.35), .014), ((.9, .60, -1.6), .014)], 10, 6), 0, line)
        tool = m.pivot("float", (1.05, -.55, .95))
        part(m, "hull", lambda q: (ball(q, (0, 0, 0), (.13, .13, .13), 3), tube(q, (0, -.08, 0), [(-.16, .05), (0, .07)], 14)), .004, tool)
        part(m, "glow", lambda q: ball(q, (0, -.225, 0), (.045, .02, .045), 2), 0, tool)
        part(m, "paint", lambda q: ring(q, .135, .012, .025, 24), 0, tool)

    # ---- what each one builds over its worlds --------------------------------------------------------------------------------------

    def port_sedari(m):
        """Bells around one light: every hall hears the others."""
        part(m, "glow", lambda q: ball(q, (0, 0, .10), (.17, .17, .30)))
        part(m, "hull", lambda q: (bell(q, (0, 0, .28), .62, .55, .04), tube(q, (0, 0, -1.25), [(0, .015), (.45, .05), (.95, .10), (1.15, .19)], 20, axis="Z")))
        part(m, "paint", lambda q: ring(q, .635, .012, .02, 64, centre=(0, 0, .27)))
        wheel = m.pivot("wheel", (0, 0, 0))
        n = 7
        for i in range(n):
            a = 2 * PI * i / n
            at = Vector((math.cos(a) * 1.22, math.sin(a) * 1.22, .12 * math.sin(3 * a)))
            part(m, "hull", lambda q: (bell(q, at, .26, .26, .05, segments=36), tube(q, tuple(at + Vector((0, 0, -.42))), [(0, .008), (.30, .03), (.44, .07)], 12, axis="Z")), 0, wheel)
            part(m, "glow", lambda q: (ball(q, tuple(at + Vector((0, 0, .05))), (.07, .07, .06), 2), limb(q, [(tuple(at + Vector((0, 0, .08))), .010), (tuple(at * .55 + Vector((0, 0, -.16))), .007), ((0, 0, .02), .012)], 8, 5)), 0, wheel)
            nxt = Vector((math.cos(a + 2 * PI / n) * 1.22, math.sin(a + 2 * PI / n) * 1.22, .12 * math.sin(3 * (a + 2 * PI / n))))
            part(m, "dark", lambda q: limb(q, [(tuple(at + Vector((0, 0, .02))), .016), (tuple((at + nxt) * .56 + Vector((0, 0, -.08))), .012), (tuple(nxt + Vector((0, 0, .02))), .016)], 8, 6), 0, wheel)
            part(m, "window", lambda q: [box(q, tuple(at + Vector((math.cos(t) * .262, math.sin(t) * .262, .03))), (.014, .014, .018)) for t in (2 * PI * k / 12 for k in range(12)) if m.rng.random() < .8], 0, wheel)
        part(m, "window", lambda q: [box(q, (math.cos(t) * r, math.sin(t) * r, z), (.016, .016, .02)) for r, z in ((.60, .40), (.52, .56)) for t in (2 * PI * k / 40 for k in range(40)) if m.rng.random() < .7])

    def port_okhul(m):
        """A rock with a furnace inside. It eats another rock."""
        rock = bmesh.new()
        bmesh.ops.create_icosphere(rock, subdivisions=5, radius=1)
        cuts = [(Vector([m.rng.gauss(0, 1) for _ in range(3)]).normalized(), m.rng.uniform(.62, .95)) for _ in range(26)]
        for v in rock.verts:
            for n, d in cuts:
                over = v.co.dot(n) - d
                if over > 0:
                    v.co -= n * over * .9
            v.co *= 1 + .05 * noise.noise(v.co * 4)
            hole = Vector((v.co.x, v.co.z)).length
            if v.co.y < 0 and hole < .46:
                v.co.y += (1 - (hole / .46) ** 4) * .75
        m.add(rock, "stone", 0)
        part(m, "ember", lambda q: ball(q, (0, -.22, 0), (.36, .10, .36)))
        part(m, "dark", lambda q: (ring(q, .50, .07, .13, 40, axis="Y", centre=(0, -.86, 0)), [box(q, (0, 0, 0), (.09, .30, .16), matrix=R(2 * PI * i / 8, 4, "Y") @ T((.52, -1.0, 0)) @ R(.35, 4, "Z")) for i in range(8)]), .012)
        part(m, "paint", lambda q: ring(q, .50, .075, .025, 40, axis="Y", centre=(0, -.93, 0)), .004)

        def works(q):
            for i in range(26):
                a, z = m.rng.uniform(0, 2 * PI), m.rng.uniform(-.55, .55)
                if abs(a - 1.5 * PI) < .7:
                    continue
                r = math.sqrt(1 - z * z) * .84
                box(q, (0, 0, 0), (m.rng.uniform(.12, .30), m.rng.uniform(.12, .28), m.rng.uniform(.10, .34)), matrix=T((math.cos(a) * r, math.sin(a) * r, z * .9)) @ R(a, 4, "Z"))
        part(m, "hull", works, .012)
        part(m, "hull", lambda q: [tube(q, (x, y, .55), [(0, .12), (.10, .10), (h, .075), (h + .02, .10), (h + .08, .10)], 20, axis="Z") for x, y, h in ((-.30, .15, .75), (.05, .32, .95), (.36, .10, .62))], .004)
        part(m, "ember", lambda q: [tube(q, (x, y, .55 + h + .07), [(0, .08), (.015, .08)], 16, axis="Z") for x, y, h in ((-.30, .15, .75), (.05, .32, .95), (.36, .10, .62))])
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .03, .022), matrix=T((math.cos(a) * r, math.sin(a) * r, z)) @ R(a, 4, "Z")) for a, z, r in ((m.rng.uniform(-.7, PI + .7), m.rng.uniform(-.45, .55), 1.005) for _ in range(90))])
        arms = m.pivot("ring", (0, -1.55, 0))
        food = bmesh.new()
        bmesh.ops.create_icosphere(food, subdivisions=4, radius=.27)
        for v in food.verts:
            v.co *= 1 + .45 * noise.noise(v.co * 3 + Vector((7, 1, 4)))
        m.add(food, "stone", 0, parent=arms)
        part(m, "crystal", lambda q: [ball(q, (m.rng.uniform(-.2, .2), m.rng.uniform(-.2, .2), m.rng.uniform(-.2, .2)), (.09, .09, .09), 1) for _ in range(5)], 0, arms)
        part(m, "hull", lambda q: [limb(q, [((s * .62, -.72, z * .3), .055), ((s * .80, -1.25, z * .42), .045), ((s * .36, -1.60, z * .22), .028)], 6, 8) for s in (-1, 1) for z in (-1, 1)])

    def port_velim(m):
        """It is not built but grown: a tree without ground, with a garden in every pod."""
        def trunk(q):
            limb(q, [((0, 0, -1.45), .02), ((.05, .02, -.9), .07), ((-.03, 0, -.3), .15), ((0, 0, .30), .20), ((0, 0, .75), .12)], 9, 14)
            for i in range(9):
                a = 2 * PI * i / 9
                limb(q, [((0, 0, -.35), .09), ((math.cos(a) * .35, math.sin(a) * .35, -.62), .045), ((math.cos(a + .4) * .62, math.sin(a + .4) * .62, -1.10 + .1 * (i % 3)), .012)], 6)
        flesh(m, "leaf", trunk, .024, 3, .015, 9, triangles=8000)
        for level, (n, r, z, size) in enumerate(((6, 1.12, .12, .27), (5, .80, .62, .22), (1, .0, 1.05, .30))):
            for i in range(n):
                a = 2 * PI * (i + level * .5) / n
                at = Vector((math.cos(a) * r, math.sin(a) * r, z))
                stem = m.pivot("sway", (0, 0, z - .28))
                here = at - Vector((0, 0, z - .28))
                part(m, "leaf", lambda q: (limb(q, [((0, 0, 0), .06), (tuple(here * .5 + Vector((0, 0, -.06))), .04), (tuple(here - Vector((0, 0, size * .6))), .035)], 7, 9), bell(q, tuple(here - Vector((0, 0, size * .06))), size * 1.02, -size * .72, .06, 7, 36)), parent=stem)
                part(m, "crystal", lambda q: ball(q, tuple(here), (size, size, size * .92), 3), parent=stem)
                part(m, "window", lambda q: [ball(q, tuple(here + Vector((m.rng.uniform(-.55, .55) * size, m.rng.uniform(-.55, .55) * size, m.rng.uniform(-.1, .5) * size))), (.016,) * 3, 1) for _ in range(14)], parent=stem)
                part(m, "paint", lambda q: ring(q, size * 1.02, .010, .014, 36, centre=tuple(here)), parent=stem)

    def port_tarrow(m):
        """Old hulls that never parted again: every family has its own ship."""
        part(m, "hull", lambda q: tube(q, (0, 0, -1.0), [(0, .10), (.08, .18), (.75, .18), (.80, .25), (1.2, .25), (1.25, .18), (1.92, .18), (2.0, .10)], 28, axis="Z"), .008)
        part(m, "dark", lambda q: [ring(q, .22, .05, .035, 32, centre=(0, 0, z)) for z in (-.72, -.40, .40, .72)], .006)
        for level, z in enumerate((-.56, 0, .56)):
            wheel = m.pivot("wheel", (0, 0, z))
            for i in range(4):
                a = 2 * PI * i / 4 + level * .8
                turn = R(a, 4, "Z")
                long = m.rng.uniform(.62, 1.0)

                def hull(q):
                    one = b.loft([(-long * .5, 0, 0, .06, .06, .6), (-long * .38, 0, 0, .13, .10, .6), (long * .22, 0, 0, .15, .11, .6), (long * .5, 0, 0, .05, .04, .6)])
                    b.shift(one, turn @ T((.98, 0, 0)) @ R(.25 * (i % 2 * 2 - 1), 4, "X"))
                    mesh = bpy.data.meshes.new("hull")
                    one.to_mesh(mesh)
                    one.free()
                    q.from_mesh(mesh)
                part(m, "hull", hull, .012, wheel)
                part(m, "dark", lambda q: (box(q, (0, 0, 0), (.62, .06, .06), matrix=turn @ T((.52, 0, 0))), box(q, (0, 0, 0), (.16, .20, .07), matrix=turn @ T((.98, .05, .11)))), .008, wheel)
                part(m, "paint", lambda q: box(q, (0, 0, 0), (.31, .07, .09), matrix=turn @ T((.98, -long * .12, 0)) @ R(.25 * (i % 2 * 2 - 1), 4, "X")), .004, wheel)
                part(m, "window", lambda q: [box(q, (0, 0, 0), (.31, .018, .016), matrix=turn @ T((.98, -long * .30 + k * .055, .02)) @ R(.25 * (i % 2 * 2 - 1), 4, "X")) for k in range(11) if m.rng.random() < .7], 0, wheel)
                part(m, "glow", lambda q: ball(q, tuple(turn @ Vector((.98, -long * .5 - .01, 0))), (.05, .02, .05) if i % 2 else (.03, .03, .05), 2), 0, wheel)
        part(m, "window", lambda q: [box(q, (math.cos(t) * .185, math.sin(t) * .185, z), (.012, .014, .02)) for z in (-.20, -.86, .28, .88) for t in (2 * PI * k / 18 for k in range(18)) if m.rng.random() < .7])
        dish = m.pivot("dish", (0, 0, 1.06))
        part(m, "hull", lambda q: (tube(q, (0, 0, 0), [(0, .02), (.16, .02)], 10, axis="Z"), tube(q, (0, .04, .20), [(-.08, .20), (0, .04), (.02, .04), (-.06, .215)], 28, cap=False)), 0, dish)

    return (sedari, okhul, velim, tarrow, port_sedari, port_okhul, port_velim, port_tarrow)
