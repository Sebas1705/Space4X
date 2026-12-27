"""What the long stories are about: one object for each, about four units wide."""
import math

import bmesh
from mathutils import Matrix, Vector

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def stories(b):
    box, loft, tube, ring = b.box, b.loft, b.tube, b.ring

    def part(m, material, draw, bevel=.008, parent=None, plates=0.0):
        bm = bmesh.new()
        draw(bm)
        if plates:
            m.armour(bm, .014, 1, plates)
        return m.add(bm, material, bevel, parent=parent)

    def around(bm, n, at, size, start=0.0, only=None, axis="Z"):
        for i in range(n):
            if only is None or only(i):
                box(bm, (0, 0, 0), size, matrix=R(start + 2 * PI * i / n, 4, axis) @ T(at))

    def rock(m, radius, cuts, flat=1.0, level=4):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=level, radius=radius)
        lumps = [(Vector([m.rng.gauss(0, 1) for _ in range(3)]).normalized(), m.rng.uniform(.72, .97)) for _ in range(cuts)]
        for v in bm.verts:
            for n, d in lumps:
                over = v.co.dot(n) - d * radius
                if over > 0:
                    v.co -= n * over * .9
            v.co.z *= flat
        return bm

    def branch(m, wood, tips, at, way, length, r, depth):
        """A limb of five pieces that bends as it grows, and splits at its end."""
        for k in range(5):
            to = at + way * (length / 5)
            q = T(at) @ Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4()
            piece = bmesh.new()
            tube(piece, (0, 0, 0), [(-.02, r * (1 - k * .09)), (length / 5 + .02, r * (1 - (k + 1) * .09))], segments=9 if depth > 1 else 6, axis="Z")
            bmesh.ops.transform(piece, matrix=q, verts=piece.verts[:])
            mesh = b.bpy.data.meshes.new("limb")
            piece.to_mesh(mesh)
            piece.free()
            wood.from_mesh(mesh)
            at, way = to, (way + Vector([m.rng.gauss(0, .13) for _ in range(3)])).normalized()
        if depth == 0:
            tips.append((at, way))
            return
        for _ in range(3 if depth > 1 else 2 + (m.rng.random() < .6)):
            turn = (way + Vector([m.rng.gauss(0, .55) for _ in range(3)])).normalized()
            branch(m, wood, tips, at, turn, length * m.rng.uniform(.62, .8), r * .58, depth - 1)

    def cradle(m):
        """A bed of ice between two ribs of metal, with a light where the heart is."""
        part(m, "hull", lambda q: loft([(-1.7, 0, -.34, .16, .14, .6), (-1.35, 0, -.36, .55, .24, .6), (0, 0, -.40, .74, .30, .6), (1.35, 0, -.36, .55, .24, .6), (1.7, 0, -.34, .16, .14, .6)], q), .01, plates=.35)
        ice = part(m, "crystal", lambda q: loft([(-1.35, 0, .02, .26, .20, .7), (-1.0, 0, .08, .50, .34, .7), (.0, 0, .12, .58, .42, .7), (1.0, 0, .08, .50, .34, .7), (1.35, 0, .02, .26, .20, .7)], q), 0)
        for p in ice.data.polygons:
            p.use_smooth = False
        part(m, "dark", lambda q: [ring(q, .72, .05, .10, 40, axis="Y", centre=(0, y, -.02)) for y in (-1.05, -.35, .35, 1.05)], .004)
        part(m, "glow", lambda q: [tube(q, (0, .32, .54), [(-.02, .10), (.02, .10)], 20, axis="Z"), [box(q, (s * .70, -1.2 + i * .3, -.16), (.03, .10, .03)) for s in (-1, 1) for i in range(9)]], 0)
        part(m, "paint", lambda q: [box(q, (s * .60, 0, -.46), (.10, 2.1, .05)) for s in (-1, 1)], .004)
        halo = m.pivot("wheel0", (0, 0, 0))
        part(m, "dark", lambda q: ring(q, 1.62, .03, .05, 72, start=.3, end=2 * PI - .3, axis="Z"), 0, halo)
        part(m, "glow", lambda q: around(q, 24, (1.62, 0, .05), (.03, .09, .02), only=lambda i: i % 3), 0, halo)

    def drifter(m):
        """A moon without a planet: old, cut, and with a door that nobody has seen yet."""
        body = m.pivot("wheel0", (0, 0, 0))
        bm = rock(m, 1.55, 34, .92, 5)
        pits = [(Vector([m.rng.gauss(0, 1) for _ in range(3)]).normalized(), m.rng.uniform(.18, .52)) for _ in range(26)]
        for v in bm.verts:
            n = v.co.normalized()
            for c, r in pits:
                d = (n - c).length / r
                if d < 1.25:
                    v.co += n * ((d * d - 1) * .16 * r if d < 1 else (1.25 - d) * .22 * r)
        m.add(bm, "stone", 0, parent=body)
        part(m, "dark", lambda q: [box(q, (0, 0, 0), (.42, .10, .62), matrix=R(.4, 4, "Z") @ T((0, -1.40, .1))), [box(q, (0, 0, 0), (.05, .16, .80), matrix=R(.4, 4, "Z") @ T((s * .27, -1.40, .1))) for s in (-1, 1)]], .01, body)
        part(m, "glow", lambda q: [box(q, (0, 0, 0), (.30 * (1 - i % 2 * .4), .03, .02), matrix=R(.4, 4, "Z") @ T((0, -1.47, -.1 + i * .09))) for i in range(5)], 0, body)
        chips = m.pivot("wheel1", (0, 0, 0), (.25, .1, 0))

        def crumbs(q):
            for _ in range(46):
                a, r, s = m.rng.uniform(0, 2 * PI), m.rng.uniform(1.8, 2.4), m.rng.uniform(.02, .09)
                box(q, (0, 0, 0), (s, s * 1.4, s * .8), matrix=T((r * math.cos(a), r * math.sin(a), m.rng.uniform(-.10, .10))) @ R(a * 5, 4, (1, 1, .4)))
        part(m, "stone", crumbs, .004, chips)

    def bulwark(m):
        """A fort larger than a city: three terraces, a crown of guns and a flag that nobody remembers."""
        part(m, "hull", lambda q: [tube(q, (0, 0, z), [(0, r * .9), (h * .25, r), (h * .8, r), (h, r * .86)], 12, axis="Z") for z, r, h in ((-.62, 1.75, .42), (-.22, 1.32, .44), (.20, .86, .50))], .012, plates=.4)
        part(m, "hull", lambda q: tube(q, (0, 0, -1.75), [(0, .05), (.5, .42), (.95, .95), (1.15, 1.5)], 12, axis="Z"), .01, plates=.4)
        part(m, "dark", lambda q: [around(q, 12, (1.70, 0, -.42), (.26, .24, .46), start=PI / 12), around(q, 12, (1.28, 0, .0), (.22, .18, .46), start=PI / 12), around(q, 6, (.55, 0, -1.15), (.08, .08, 1.0))], .01)
        part(m, "window", lambda q: [around(q, n, (r, 0, z), (.02, .035, .025), only=lambda i: m.rng.random() < .62) for n, r, z in ((84, 1.752, -.46), (84, 1.752, -.36), (64, 1.322, -.06), (64, 1.322, .05), (44, .862, .36), (44, .862, .48))], 0)
        for i in range(8):
            a = i * PI / 4 + PI / 8
            q = R(a, 4, "Z") @ T((1.36, 0, -.16)) @ R(-PI / 2, 4, "Z") @ R(.16, 4, "X")
            for s in (-1, 1):
                barrel = bmesh.new()
                tube(barrel, (s * .08, 0, .05), [(0, .055), (.5, .05), (.5, .036), (1.05, .032), (1.05, .05), (1.14, .05)], segments=12)
                bmesh.ops.transform(barrel, matrix=q, verts=barrel.verts[:])
                m.add(barrel, "dark", 0)
            base = bmesh.new()
            box(base, (0, .05, .03), (.34, .36, .20), matrix=q)
            m.add(base, "hull", .02)
        part(m, "paint", lambda q: [around(q, 12, (1.45, 0, -.196), (.24, .10, .02)), box(q, (.02, .22, 1.62), (.02, .44, .26))], .004)
        part(m, "dark", lambda q: tube(q, (0, 0, .68), [(0, .16), (.12, .10), (.14, .03), (1.10, .015)], 12, axis="Z"), 0)
        part(m, "glow", lambda q: [tube(q, (0, 0, -1.86), [(0, .02), (.10, .12), (.2, .03)], 16, axis="Z"), ring(q, .87, .02, .03, 60, axis="Z", centre=(0, 0, .30))], 0)
        eye = m.pivot("wheel0", (0, 0, .92))
        part(m, "dark", lambda q: ring(q, .42, .05, .05, 40, end=PI * 1.5, axis="Z"), .004, eye)
        part(m, "glow", lambda q: around(q, 3, (.42, 0, 0), (.08, .08, .08)), 0, eye)

    def lighthouse(m):
        """A tower on a splinter of rock, with a lamp that still turns."""
        base = rock(m, .92, 26, .62)
        bmesh.ops.translate(base, verts=base.verts[:], vec=(0, 0, -1.35))
        m.add(base, "stone", 0)
        part(m, "hull", lambda q: tube(q, (0, 0, -.95), [(0, .52), (.14, .50), (.20, .42), (2.05, .25), (2.10, .40), (2.20, .42), (2.24, .40)], 20, axis="Z"), .006, plates=.4)
        part(m, "paint", lambda q: [tube(q, (0, 0, -.95 + z), [(0, r + .012), (.24, r - .012)], 20, axis="Z", cap=False) for z, r in ((.48, .395), (1.12, .336), (1.68, .287))], 0)
        part(m, "dark", lambda q: [ring(q, .47, .02, .025, 40, axis="Z", centre=(0, 0, 1.48)), around(q, 16, (.47, 0, 1.38), (.014, .014, .20)), around(q, 8, (.24, 0, 1.58), (.022, .022, .50)), tube(q, (0, 0, 1.82), [(0, .32), (.05, .32), (.28, .05), (.46, .02)], 16, axis="Z")], 0)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .05, .09), matrix=R(i * 1.9, 4, "Z") @ T((.47 - .082 * (i * .22 + .3), 0, -.65 + i * .22))) for i in range(9)], 0)
        part(m, "dark", lambda q: box(q, (.44, 0, -.72), (.10, .16, .26)), .01)
        part(m, "window", lambda q: box(q, (1.0, .0, -.86), (.05, .05, .05)), 0)
        lamp = m.pivot("wheel0", (0, 0, 1.58))
        part(m, "glow", lambda q: [tube(q, (0, 0, -.16), [(0, .05), (.08, .14), (.24, .14), (.32, .05)], 16, axis="Z"), [loft([(s * .16, 0, 0, .03, .03, .5), (s * 2.1, 0, 0, .17, .10, .5)], q) for s in (-1, 1)]], 0, lamp)

    def caravan(m):
        """A train of old wagons pulled by a small tug, with lanterns between them."""
        x, ys = 0, (-1.75, -.95, -.12, .74)
        for i, y in enumerate(ys):
            k, up = (.30, .34, .32, .37)[i], (.06, -.05, .08, 0)[i]
            part(m, "hull", lambda q: loft([(y - .36, x, up, k * .80, k * .80, .75), (y - .30, x, up, k, k, .75), (y + .30, x, up, k, k, .75), (y + .36, x, up, k * .80, k * .80, .75)], q), .012, plates=.3)
            part(m, "dark", lambda q: [ring(q, k * 1.10, .035, .05, 8, axis="Y", centre=(x, y + s * .22, up)) for s in (-1, 1)], .006)
            part(m, "paint", lambda q: box(q, (x, y, up + k * .98), (k * 1.1, .24, .05)), .006)
            part(m, "window", lambda q: [box(q, (s * (k * .99), y - .16 + j * .11, up + .06), (.03, .05, .08)) for s in (-1, 1) for j in range(4) if m.rng.random() < .8], 0)
            if i % 2 == 0:
                part(m, "crystal", lambda q: tube(q, (x, y, up + k), [(0, .22), (.12, .19), (.20, .08), (.22, .01)], 18, axis="Z"), 0)
        part(m, "dark", lambda q: [box(q, (0, y, 0), (.05, .22, .05)) for y in (-1.35, -.54, .31, 1.22)], .004)
        part(m, "hull", lambda q: loft([(1.28, 0, 0, .20, .20, .6), (1.45, 0, 0, .30, .26, .6), (1.90, 0, .02, .26, .22, .6), (2.25, 0, .0, .08, .07, .6)], q), .01, plates=.25)
        part(m, "window", lambda q: box(q, (0, 2.03, .16), (.20, .12, .04)), 0)
        m.engine(.34, 1.45, 0, .12, .3)
        for i, y in enumerate((-1.35, -.54, .31, 1.22)):
            part(m, "dark", lambda q: box(q, (0, y, .30), (.015, .015, .5)), 0)
            part(m, "glow", lambda q: tube(q, (0, y, .52), [(0, .02), (.04, .065), (.12, .065), (.16, .02)], 12, axis="Z"), 0)

    def worldtree(m):
        """A tree that grows in the vacuum, with a dead station held in its roots."""
        wood, tips = bmesh.new(), []
        branch(m, wood, tips, Vector((0, 0, -.75)), Vector((.05, 0, 1)).normalized(), 1.05, .17, 4)
        for i in range(7):
            a = i * 2 * PI / 7
            branch(m, wood, [], Vector((0, 0, -.68)), Vector((math.cos(a), math.sin(a), -.55)).normalized(), .62, .085, 1)
        m.add(wood, "stone", 0)

        def leaves(q, share):
            for at, way in tips:
                for _ in range(7):
                    if m.rng.random() < share:
                        p, s = at + Vector([m.rng.gauss(0, .11) for _ in range(3)]), m.rng.uniform(.035, .075)
                        box(q, (0, 0, 0), (s, s * 1.7, .008), matrix=T(p) @ R(m.rng.uniform(0, 6), 4, (m.rng.gauss(0, 1), m.rng.gauss(0, 1), 1)))
        part(m, "leaf", lambda q: leaves(q, .95), 0)
        part(m, "window", lambda q: leaves(q, .05), 0)
        part(m, "hull", lambda q: [tube(q, (0, 0, -1.55), [(0, .30), (.08, .44), (.40, .44), (.48, .30)], 14, axis="Z"), ring(q, .86, .10, .12, 40, start=.4, end=4.9, axis="Z", centre=(0, 0, -1.30))], .01, plates=.25)
        part(m, "dark", lambda q: around(q, 5, (.62, 0, -1.30), (.42, .06, .06), start=.4, only=lambda i: i < 4), .006)
        part(m, "window", lambda q: around(q, 26, (.445, 0, -1.32), (.02, .04, .03), only=lambda i: m.rng.random() < .3), 0)
        air = m.pivot("wheel0", (0, 0, .5))

        def seeds(q):
            for _ in range(34):
                a, r, z = m.rng.uniform(0, 2 * PI), m.rng.uniform(1.2, 2.0), m.rng.uniform(-.9, .9)
                box(q, (r * math.cos(a), r * math.sin(a), z), (.022, .022, .022))
        part(m, "glow", seeds, 0, air)

    return (cradle, drifter, bulwark, lighthouse, caravan, worldtree)
