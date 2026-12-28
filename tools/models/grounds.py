"""What people build when they understand a world: one kind of work for each nature. They stand on +Z, about one unit tall."""
import math

import bmesh
from mathutils import Matrix, Vector

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def grounds(b):
    box, tube, ring = b.box, b.tube, b.ring

    def part(m, material, draw, bevel=.008, parent=None):
        bm = bmesh.new()
        draw(bm)
        return m.add(bm, material, bevel, parent=parent)

    def spot(a, r, z=0.0):
        return Vector((r * math.cos(a), r * math.sin(a), z))

    def ball(q, at, size, level=2):
        bmesh.ops.create_icosphere(q, subdivisions=level, radius=1, matrix=T(at) @ Matrix.Diagonal((*size, 1)))

    def rod(q, start, end, r, tip=None, sides=8):
        way = Vector(end) - Vector(start)
        bmesh.ops.create_cone(q, cap_ends=True, segments=sides, radius1=r, radius2=r if tip is None else tip, depth=way.length, matrix=T(Vector(start) + way * .5) @ way.to_track_quat("Z", "Y").to_matrix().to_4x4())

    def around(q, n, r, z, size, tilt=0.0, start=0.0, only=None):
        for i in range(n):
            if only is None or only(i):
                box(q, (0, 0, 0), size, matrix=R(start + 2 * PI * i / n, 4, "Z") @ T((r, 0, z)) @ R(tilt, 4, "Y"))

    def drum(q, at, profile, sides=32):
        tube(q, at, profile, sides, axis="Z")

    def lit(m, share):
        return lambda i: m.rng.random() < share

    def ground_ocean(m):
        """A harbour that floats, with a mill that the tide turns."""
        part(m, "dark", lambda q: [drum(q, (0, 0, -.06), [(0, .62), (.08, .70), (.12, .66)], 48), ring(q, .98, .07, .06, 72)] + [rod(q, spot(a, .62, .02), spot(a, 1.0, .02), .03) for a in [2 * PI * i / 6 for i in range(6)]])
        part(m, "hull", lambda q: [drum(q, (0, 0, .06), [(0, .46), (.10, .42), (.13, .30), (.42, .20), (.50, .24), (.56, .16)], 40)] + [drum(q, spot(2 * PI * i / 6, 1.0, .02), [(0, .12), (.08, .12), (.14, .05)], 16) for i in range(6)], .01)
        part(m, "paint", lambda q: [ring(q, .47, .02, .03, 64, centre=(0, 0, .12)), ring(q, .245, .012, .03, 48, centre=(0, 0, .56))], 0)
        part(m, "window", lambda q: [around(q, 26, .445 - .012 * j, .10 + .035 * j, (.02, .03, .018), only=lit(m, .7)) for j in range(2)] + [around(q, 14, .27 - .02 * j, .24 + .09 * j, (.03, .025, .03), only=lit(m, .7)) for j in range(3)], 0)
        mill = m.pivot("wheel0", (0, 0, .70))

        def sails(q):
            for i in range(5):
                for k in range(7):
                    a = 2 * PI * i / 5 + k * .10
                    box(q, (0, 0, 0), (.05, .13 - .008 * k, .10 + .03 * math.sin(k * .5)), matrix=R(a, 4, "Z") @ T((.12 + .085 * k, 0, .05 + .02 * k)) @ R(.5, 4, "X"))

        part(m, "hull", sails, .008, mill)
        part(m, "glow", lambda q: [ring(q, .10, .02, .03, 32), ball(q, (0, 0, .06), (.05, .05, .09))] + [ball(q, spot(2 * PI * i / 5 + .62, .66, .20), (.022, .022, .022), 1) for i in range(5)], 0, mill)

    def ground_jungle(m):
        """Houses in a tree that was old before the first ship landed."""
        trunk = [(0, .30), (.10, .19), (.35, .13), (.62, .11), (.86, .15), (.95, .06)]
        part(m, "stone", lambda q: [drum(q, (0, 0, -.04), trunk, 18)] + [rod(q, spot(a, .10, .10), spot(a + .25, .52, -.05), .07, .015) for a in [2 * PI * i / 7 for i in range(7)]] + [rod(q, (0, 0, .60 + .05 * (i % 3)), spot(2 * PI * i / 8, .50, .92 + .10 * (i % 2)), .045, .012) for i in range(8)], .01)

        def crown(q):
            for i in range(26):
                a, r = i * 2.4, .13 * math.sqrt(i)
                k = m.rng.uniform(.15, .24)
                ball(q, spot(a, r, 1.14 - .55 * r * r + m.rng.uniform(-.05, .05)), (k, k, k * .55))
            for v in q.verts:
                v.co += Vector((m.rng.uniform(-1, 1), m.rng.uniform(-1, 1), m.rng.uniform(-1, 1))) * .022

        part(m, "leaf", crown, 0)
        part(m, "hull", lambda q: [drum(q, spot(a, .27, z), [(0, .02), (.02, .12), (.05, .13), (.13, .11), (.19, .02)], 14) for a, z in ((.3, .34), (2.3, .46), (4.2, .38), (5.4, .60), (1.3, .64))], .006)
        part(m, "dark", lambda q: [ring(q, r, .05, .015, 40, centre=(0, 0, z)) for r, z in ((.22, .33), (.20, .56))] + [rod(q, spot(a, .16, z), spot(c, .24, y), .008, sides=5) for a, z, c, y in ((.3, .40, 2.3, .52), (4.2, .42, 5.4, .66))], 0)
        part(m, "window", lambda q: [around(q, 9, .115, .42, (.02, .02, .03))] + [ball(q, spot(a, .39, z), (.022, .022, .03), 1) for a, z in ((.3, .42), (2.3, .54), (4.2, .46), (5.4, .68), (1.3, .72))] + [ball(q, spot(i * 1.7, .30 + .05 * (i % 4), .80 + .03 * (i % 3)), (.016, .016, .022), 1) for i in range(12)], 0)

    def ground_desert(m):
        """Rows of mirrors that follow the star, and the tower that drinks their light."""
        part(m, "stone", lambda q: drum(q, (0, 0, -.05), [(0, .34), (.07, .28), (.12, .20)], 24), .01)
        part(m, "hull", lambda q: [drum(q, (0, 0, .05), [(0, .13), (.30, .075), (.62, .06), (.70, .10), (.86, .12), (.92, .07)], 28)], .008)
        part(m, "glow", lambda q: [drum(q, (0, 0, .76), [(0, .108), (.02, .125), (.09, .128), (.11, .11)], 28), ball(q, (0, 0, 1.02), (.04, .04, .07))], 0)
        part(m, "paint", lambda q: [ring(q, .09, .014, .05, 32, centre=(0, 0, .50)), ring(q, .11, .014, .05, 32, centre=(0, 0, .24))], 0)
        rows = [(n, .52 + .27 * k, .5 * k) for k, n in enumerate((12, 18, 24))]
        part(m, "dark", lambda q: [rod(q, spot(s + 2 * PI * i / n, r, -.04), spot(s + 2 * PI * i / n, r, .10), .012, sides=6) for n, r, s in rows for i in range(n)], 0)
        part(m, "visor", lambda q: [around(q, n, r, .13, (.012, .13, .15), tilt=-.95 + .12 * k, start=s) for k, (n, r, s) in enumerate(rows)], .004)
        part(m, "window", lambda q: [around(q, 10, .118 - .04 * z, z, (.02, .02, .03), only=lit(m, .7)) for z in (.12, .18, .34, .40)], 0)

    def ground_ice(m):
        """A hearth under a dome. Its pipes keep the ground soft for the others."""
        part(m, "hull", lambda q: [drum(q, (0, 0, -.05), [(0, .52), (.16, .50), (.20, .44)], 40)] + [drum(q, spot(PI / 4 + PI / 2 * i, .70, -.05), [(0, .15), (.18, .14), (.26, .07)], 20) for i in range(4)], .012)
        part(m, "crystal", lambda q: ball(q, (0, 0, .13), (.42, .42, .40), 3), 0)
        part(m, "ember", lambda q: [ball(q, (0, 0, .22), (.17, .17, .19)), ring(q, .54, .018, .02, 64, centre=(0, 0, .02))] + [box(q, (0, 0, 0), (.62, .022, .02), matrix=R(2 * PI * i / 8, 4, "Z") @ T((.86, 0, -.01))) for i in range(8)], 0)
        part(m, "dark", lambda q: [rod(q, spot(2 * PI * i / 6, .43, .12), spot(2 * PI * i / 6, .06, .55), .014, sides=6) for i in range(6)] + [box(q, (0, 0, 0), (.62, .07, .03), matrix=R(2 * PI * i / 8, 4, "Z") @ T((.86, 0, -.035))) for i in range(8)] + [drum(q, (.0, 0, .50), [(0, .09), (.10, .06), (.42, .045), (.46, .07), (.50, .07)], 16)], .005)
        part(m, "paint", lambda q: ring(q, .075, .012, .05, 24, centre=(0, 0, .82)), 0)
        part(m, "window", lambda q: [around(q, 30, .505, .03 + .05 * j, (.02, .03, .022), only=lit(m, .6)) for j in range(2)] + [around(q, 1, .0, 1.02, (.03, .03, .03))], 0)

    def ground_rock(m):
        """A derrick over a shaft that nobody has seen the end of."""
        part(m, "basalt", lambda q: [ring(q, .52, .20, .12, 40), ring(q, .70, .16, .05, 40)] + [ball(q, spot(i * 1.9, .86 + .05 * (i % 3), 0), (.13, .10, .09), 1) for i in range(9)], .01)
        part(m, "ember", lambda q: drum(q, (0, 0, -.04), [(0, .02), (.01, .40)], 32), 0)
        legs = [PI / 4 + PI / 2 * i for i in range(4)]
        part(m, "hull", lambda q: [rod(q, spot(a, .50, .02), spot(a, .10, 1.0), .035, .022) for a in legs] + [box(q, (0, 0, 1.02), (.26, .26, .08))], .006)
        part(m, "dark", lambda q: [rod(q, spot(a, .50 - .4 * z, z + .02), spot(a + PI / 2, .50 - .4 * (z + .18), z + .20), .012, sides=5) for a in legs for z in (.10, .32, .54)] + [box(q, (0, 0, 0), (.95, .09, .05), matrix=R(a, 4, "Z") @ T((.86, 0, .22)) @ R(.32, 4, "Y")) for a in (0, 2.1, 4.2)], .005)
        lift = m.pivot("wheel0", (0, 0, .62))
        part(m, "paint", lambda q: [ring(q, .15, .03, .04, 24), box(q, (0, 0, 0), (.30, .03, .03)), box(q, (0, 0, 0), (.03, .30, .03))], .004, lift)
        part(m, "dark", lambda q: drum(q, (0, 0, -.60), [(0, .02), (.10, .10), (.16, .05), (.95, .05)], 12), 0, lift)
        part(m, "window", lambda q: [around(q, 12, .56, .09, (.03, .03, .03), only=lit(m, .7))] + [box(q, (x, y, 1.08), (.03, .03, .03)) for x in (-.1, .1) for y in (-.1, .1)], 0)

    def ground_lava(m):
        """It stands over an open vein on four long legs and fills its pots."""
        legs = [PI / 4 + PI / 2 * i for i in range(4)]
        part(m, "basalt", lambda q: [ball(q, spot(i * 1.05, .62 + .06 * (i % 2), 0), (.22, .16, .10), 2) for i in range(6)], 0)
        part(m, "ember", lambda q: [drum(q, (0, 0, -.03), [(0, .02), (.02, .52)], 32), drum(q, (0, 0, .02), [(0, .10), (.12, .05), (.44, .045)], 14), ring(q, .255, .02, .03, 40, centre=(0, 0, .665))], 0)
        part(m, "hull", lambda q: [drum(q, (0, 0, .42), [(0, .12), (.06, .26), (.22, .30), (.30, .24), (.36, .10)], 32)] + [rod(q, spot(a, .26, .55), spot(a, .60, .62), .04, .035) for a in legs] + [rod(q, spot(a, .60, .64), spot(a, .74, -.05), .04, .025) for a in legs], .008)
        part(m, "dark", lambda q: [drum(q, spot(a + PI / 4, .17, .70), [(0, .06), (.10, .04), (.36, .035), (.40, .05)], 14) for a in legs] + [ball(q, spot(a, .60, .63), (.06, .06, .06)) for a in legs], .004)
        part(m, "paint", lambda q: ring(q, .305, .014, .04, 48, centre=(0, 0, .60)), 0)
        part(m, "window", lambda q: around(q, 22, .285, .54, (.02, .03, .025), only=lit(m, .7)), 0)

    def ground_toxic(m):
        """Bulbs of clean air, and between them the work on what is outside."""
        bulbs = ((0, 0, .80, .26), (.42, .10, .46, .19), (-.30, .34, .54, .17), (-.14, -.44, .38, .20), (.24, -.30, .66, .12))
        part(m, "dark", lambda q: [drum(q, (0, 0, -.05), [(0, .40), (.08, .36), (.12, .14)], 28)] + [rod(q, (x * .4, y * .4, 0), (x, y, z), .04, .025) for x, y, z, r in bulbs] + [ring(q, r * 1.02, .015, .03, 36, centre=(x, y, z)) for x, y, z, r in bulbs], .004)
        part(m, "crystal", lambda q: [ball(q, (x, y, z), (r, r, r), 3) for x, y, z, r in bulbs], 0)
        part(m, "leaf", lambda q: [ball(q, (x, y, z - r * .35), (r * .72, r * .72, r * .35), 2) for x, y, z, r in bulbs], 0)
        part(m, "window", lambda q: [ball(q, (x + .3 * r, y, z + .1 * r), (r * .14,) * 3, 1) for x, y, z, r in bulbs] + [around(q, 18, .37, .02, (.02, .035, .02), only=lit(m, .7))], 0)
        fan = m.pivot("wheel0", (0, 0, 1.12))
        part(m, "hull", lambda q: around(q, 6, .12, 0, (.18, .06, .012), tilt=.0) or ring(q, .23, .012, .03, 36), .003, fan)
        part(m, "paint", lambda q: drum(q, (0, 0, -.05), [(0, .035), (.09, .035), (.11, .01)], 12), 0, fan)

    def ground_gas(m):
        """A town under five balloons. Below it there is only weather."""
        bags = [(0, 0, 1.02, .34)] + [(.44 * math.cos(a), .44 * math.sin(a), .82, .23) for a in [PI / 4 + PI / 2 * i for i in range(4)]]
        part(m, "silk", lambda q: [ball(q, (x, y, z), (r, r, r * 1.15), 3) for x, y, z, r in bags], 0)
        part(m, "dark", lambda q: [rod(q, (x, y, z - r), (x * .6, y * .6, .34), .01, sides=5) for x, y, z, r in bags] + [ring(q, r * 1.005, .012, .03, 36, centre=(x, y, z)) for x, y, z, r in bags] + [rod(q, spot(a, .10, .10), spot(a, .16, -.55), .015, .004) for a in (0, 2.1, 4.2)], .003)
        part(m, "hull", lambda q: [drum(q, (0, 0, .04), [(0, .06), (.10, .30), (.20, .38), (.27, .36), (.31, .22)], 36)] + [drum(q, spot(i * 1.3, .19, .32), [(0, .05), (.08 + .04 * (i % 3), .045), (.13 + .04 * (i % 3), .01)], 10) for i in range(5)], .008)
        part(m, "paint", lambda q: ring(q, .385, .014, .03, 48, centre=(0, 0, .24)), 0)
        part(m, "window", lambda q: [around(q, 30, .355 - .05 * j, .20 - .05 * j, (.02, .03, .022), only=lit(m, .7)) for j in range(3)], 0)
        rotor = m.pivot("wheel0", (0, 0, -.10))
        part(m, "glow", lambda q: [ring(q, .22, .012, .02, 40)] + [box(q, (0, 0, 0), (.42, .03, .012), matrix=R(PI / 3 * i, 4, "Z")) for i in range(3)], 0, rotor)

    return (ground_ocean, ground_jungle, ground_desert, ground_ice, ground_rock, ground_lava, ground_toxic, ground_gas)
