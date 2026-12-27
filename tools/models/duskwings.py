"""The duskwings, about three units from wing to wing, and their nest, which closes around a star of radius one.

The game bends the wings itself: whatever is more than HINGE from the middle beats. Its shader wing.gdshaderinc knows the same outline as reach() here.
"""
import math

import bmesh
from mathutils import Matrix, Vector

PI = math.pi
HINGE = .10


def reach(hind, t):
    """How far a wing goes from its root at an angle: t is 0 at its back edge and 1 at its front edge."""
    if hind:
        return 1.15 * math.sin(PI * (.16 + .70 * t)) ** .8 + .62 * math.exp(-(((t - .22) / .055) ** 2))
    return 1.74 * math.sin(PI * (.14 + .72 * t ** 1.6)) ** .9 * (1 - .030 * abs(math.sin(t * 19)))


def duskwings(b):
    def curve(points, steps):
        p = [Vector((*q[0], q[1])) for q in points]
        p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
        out = []
        for i in range(1, len(p) - 2):
            for k in range(steps):
                t = k / steps
                out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
        return out + [p[-2]]

    def limb(bm, points, steps=6, segments=8):
        way, rings, side = curve(points, steps), [], None
        for i, q in enumerate(way):
            along = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).to_3d().normalized()
            side = (side - along * side.dot(along)).normalized() if side else along.orthogonal().normalized()
            up = along.cross(side)
            rings.append([bm.verts.new(q.to_3d() + (side * math.cos(a) + up * math.sin(a)) * max(.002, q[3])) for a in (2 * PI * k / segments for k in range(segments))])
        faces = [bm.faces.new((a[k], a[(k + 1) % segments], c[(k + 1) % segments], c[k])) for a, c in zip(rings, rings[1:]) for k in range(segments)]
        faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
        bmesh.ops.recalc_face_normals(bm, faces=faces)

    def ball(bm, at, size, detail=3):
        bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1, matrix=Matrix.Translation(at) @ Matrix.Diagonal((*size, 1)))

    def part(m, material, draw):
        bm = bmesh.new()
        draw(bm)
        return m.add(bm, material, 0)

    def moth(m, fine):
        """Fine for those that come close, plain for hundreds of them on the map."""
        across, along = (44, 14) if fine else (18, 5)
        for hind in (False, True):
            root = Vector((HINGE, -.10 if hind else .14, -.035 if hind else .03))
            low, high = (-1.35, .10) if hind else (-.30, 1.05)

            def sheet(q):
                for s in (-1, 1):
                    rows = []
                    for i in range(across + 1):
                        t = i / across
                        a, r = low + (high - low) * t, reach(hind, t)
                        row = []
                        for k in range(along + 1):
                            d = r * (k / along) ** .8
                            lift = .11 * d * d * (.4 + .6 * t) + .022 * math.sin(d * 9 + t * 5) * d
                            row.append(q.verts.new((s * (root.x + math.cos(a) * d), root.y + math.sin(a) * d, root.z + lift)))
                        rows.append(row)
                    faces = [q.faces.new((x[k], x[k + 1], y[k + 1], y[k])) for x, y in zip(rows, rows[1:]) for k in range(along)]
                    if s < 0:
                        bmesh.ops.reverse_faces(q, faces=faces)
                bmesh.ops.remove_doubles(q, verts=q.verts[:], dist=1e-5)
            part(m, "hind" if hind else "wing", sheet)

        seg, steps = (14, 7) if fine else (6, 2)

        def body(q):
            limb(q, [((0, .46, .02), .06), ((0, .30, .03), .16), ((0, .06, .03), .19), ((0, -.16, .0), .13)], steps, seg)
            n = 8 if fine else 1
            for i in range(n):  # the rings of the belly
                t, u = i / n, (i + 1) / n
                at = [(0, -.16 - .92 * x, -.02 - .17 * x * x) for x in (t, (t + u) / 2, u)]
                w = [.155 * (1 - x) ** .6 * (.55 + 1.1 * x) ** .25 for x in (t, (t + u) / 2, u)]
                limb(q, [(at[0], w[0] * .84), (at[1], w[1] * 1.05), (at[2], max(.01, w[2] * .84))], 3 if fine else 2, seg)
            ball(q, (0, .50, .03), (.095, .10, .085), 3 if fine else 1)
            if fine:
                for s in (-1, 1):  # legs folded below
                    for k, y in enumerate((.26, .12, -.04)):
                        limb(q, [((s * .09, y, -.08), .020), ((s * .24, y + .10 - k * .10, -.20), .014), ((s * .17, y + .20 - k * .20, -.36), .007)], 4, 6)
        part(m, "moth", body)

        def fur(q):
            for _ in range(420):
                a, y = m.rng.uniform(0, 2 * PI), m.rng.uniform(-.14, .40)
                r = .19 - .55 * (y - .06) ** 2
                at = Vector((math.cos(a) * r, y, .03 + math.sin(a) * r)) * .97
                way = Vector((math.cos(a) * .42, -.85 + (y - .1) * 2.0, math.sin(a) * .42)).normalized() * m.rng.uniform(.09, .19)
                limb(q, [(tuple(at), .009), (tuple(at + way * .6 + at.normalized() * .01), .006), (tuple(at + way), .0015)], 1, 4)
        if fine:
            part(m, "fur", fur)

        def feelers(q):
            for s in (-1, 1):
                way = [((s * .05, .56, .08), .012), ((s * .20, .82, .22), .009), ((s * .44, .98, .26), .006), ((s * .66, .96, .20), .003)]
                limb(q, way, steps, 5 if fine else 3)
                if fine:
                    line = curve(way, 9)
                    for i, p in enumerate(line[3:-1]):
                        ahead = (line[i + 4] - p).to_3d().normalized()
                        long = .13 * math.sin(PI * (i + 3) / len(line)) + .015
                        for k in (-1, 1):
                            out = (ahead.cross(Vector((0, 0, 1))).normalized() * k + ahead * .45).normalized()
                            limb(q, [(tuple(p.to_3d()), .004), (tuple(p.to_3d() + out * long), .0015)], 1, 3)
        part(m, "fur", feelers)
        part(m, "feast", lambda q: [ball(q, (s * .072, .545, .045), (.042, .048, .046), 2 if fine else 1) for s in (-1, 1)])
        if fine:  # the light it has drunk shines between the rings
            part(m, "feast", lambda q: [ball(q, (0, -.22 - .105 * i, -.02 - .17 * ((.06 + .105 * i) / .92) ** 2), (.118 * (1 - .085 * i), .030, .118 * (1 - .085 * i)), 2) for i in range(8)])

    def duskwing(m):
        moth(m, True)

    def duskwing_far(m):
        moth(m, False)

    def chrysalis(m):
        """The nest: leaves of black glass that close around a star, threads between them and the young that hang inside."""
        n = 9

        def spot(a, h, r):
            return Vector((math.cos(a) * math.cos(h) * r, math.sin(a) * math.cos(h) * r, math.sin(h) * r))

        def leaves(q):
            for i in range(n):
                a, tall = 2 * PI * i / n + m.rng.uniform(-.10, .10), m.rng.uniform(.75, 1.18)
                rows = []
                for k in range(27):
                    t = k / 26
                    h = -1.30 + 2.35 * t * tall
                    wide = .52 * math.sin(PI * (.06 + .94 * t) ** .85) ** .7 * (1.02 - .55 * t) + .004
                    row = []
                    for j in range(13):
                        x = j / 6 - 1
                        r = 1.50 + .55 * t * t + .16 * x * x * min(1, wide * 3) + (.035 * math.sin(t * 34 + i) * (1 - x * x) + .05 * math.sin(x * 7 + t * 9 + i)) * min(1, wide * 3)
                        p = spot(a + .55 * t, 0, 1)
                        across = Vector((-p.y, p.x, 0))
                        c = spot(a + .55 * t, h, r)
                        row.append(q.verts.new(c + across * x * wide * 1.35 + spot(a + .55 * t, h, 1) * .0))
                    rows.append(row)
                faces = [q.faces.new((x[j], x[j + 1], y[j + 1], y[j])) for x, y in zip(rows, rows[1:]) for j in range(12)]
                bmesh.ops.recalc_face_normals(q, faces=faces)
                bmesh.ops.solidify(q, geom=faces, thickness=.045)
        part(m, "husk", leaves)

        def threads(q):
            for i in range(120):
                a, h = m.rng.uniform(0, 2 * PI), m.rng.uniform(-1.2, .70)
                c, g = a + m.rng.uniform(.35, 1.15), min(.8, h + m.rng.uniform(-.40, .40))
                p, o = (spot(x, y, 1.50 + .55 * ((y + 1.3) / 2.35) ** 2) for x, y in ((a, h), (c, g)))
                middle = (p + o) / 2
                limb(q, [(tuple(p), .014), (tuple(middle - Vector((0, 0, .06))), .006), (tuple(o), .014)], 7, 5)
            for i in range(n):  # the stalk below, twisted
                a = 2 * PI * i / n
                limb(q, [(tuple(spot(a, -1.2, 1.55)), .05), ((math.cos(a + .9) * .22, math.sin(a + .9) * .22, -2.0), .04), ((math.cos(a + 2) * .07, math.sin(a + 2) * .07, -2.7), .02), ((math.cos(a + 3) * .02, math.sin(a + 3) * .02, -3.3), .006)], 8, 6)
        part(m, "web", threads)
        young = [(m.rng.uniform(0, 2 * PI), m.rng.uniform(-.8, .85), m.rng.uniform(1.62, 1.95), m.rng.uniform(.055, .125)) for _ in range(46)]
        part(m, "husk", lambda q: [limb(q, [(tuple(spot(a, h, r) + Vector((0, 0, s * 2.2))), .006), (tuple(spot(a, h, r) + Vector((0, 0, s * 1.2))), s * .7), (tuple(spot(a, h, r)), s), (tuple(spot(a, h, r) - Vector((0, 0, s * 1.5))), .008)], 4, 10) for a, h, r, s in young])
        part(m, "lamp", lambda q: [ball(q, tuple(spot(a, h, r) + spot(a, h, 1) * s * .52 + Vector((0, 0, s * .2))), (s * .62, s * .62, s * 1.05), 2) for a, h, r, s in young])

    return (duskwing, duskwing_far, chrysalis)
