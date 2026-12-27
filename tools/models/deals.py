"""What empires do with words: the scales between two of them, the goods on the scales, and the hall where all of them meet."""
import math

import bmesh
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def deals(b):
    box, tube, ring = b.box, b.tube, b.ring

    def part(m, material, draw, bevel=.008, parent=None, plates=0.0):
        bm = bmesh.new()
        draw(bm)
        if plates:
            m.armour(bm, .014, 1, plates)
        return m.add(bm, material, bevel, parent=parent)

    def around(bm, n, at, size, start=0.0, tilt=None, only=None):
        for i in range(n):
            if only and not only(i):
                continue
            q = R(start + 2 * PI * i / n, 4, "Z") @ T(at)
            box(bm, (0, 0, 0), size, matrix=q @ tilt if tilt is not None else q)

    def turned(draw, q0):
        def inner(q):
            draw(q)
            bmesh.ops.transform(q, matrix=q0, verts=q.verts)
        return inner

    def balance(m):
        """A beam that leans to the side that weighs more. Its pans stay level."""
        part(m, "hull", lambda q: tube(q, (0, 0, -1.7), [(0, 1.05), (.08, 1.12), (.16, 1.08), (.20, .62), (.34, .30), (.60, .17), (2.45, .10), (2.60, .17), (2.82, .17), (2.92, .06)], 32, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 6, (.62, 0, -1.47), (.62, .07, .10)), .01)
        part(m, "paint", lambda q: ring(q, 1.11, .02, .035, 72, centre=(0, 0, -1.60)), 0)
        part(m, "glow", lambda q: [ring(q, .80, .010, .012, 72, centre=(0, 0, -1.51)), ring(q, .185, .012, .02, 32, centre=(0, 0, .84))], 0)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.018, .035, .06), matrix=R(k * PI / 3 + j * .35, 4, "Z") @ T((.150 - j * .0045, 0, -.95 + j * .16))) for j in range(10) for k in range(6)], 0)
        beam = m.pivot("beam", (0, 0, 1.02))
        part(m, "hull", lambda q: [box(q, (s * .86, 0, 0), (1.62, .13, .15)) for s in (-1, 1)] + [box(q, (s * 1.62, 0, .05), (.20, .17, .22)) for s in (-1, 1)], .02, beam, .4)
        part(m, "dark", lambda q: [box(q, (0, 0, .13), (3.0, .05, .05))] + [box(q, (-1.4 + k * .2, 0, .085), (.025, .10, .06)) for k in range(15)], .004, beam)
        part(m, "paint", turned(lambda q: tube(q, (0, 0, -.12), [(0, .24), (.24, .24)], 32, axis="Z"), R(PI / 2, 4, "X")), .02, beam)
        part(m, "glow", lambda q: [box(q, (0, 0, .34), (.035, .035, .40)), box(q, (0, 0, .58), (.09, .09, .09), matrix=T((0, 0, .58)) @ R(PI / 4, 4, "X") @ R(PI / 4, 4, "Y"))] + [box(q, (s * 1.725, 0, .05), (.012, .10, .10)) for s in (-1, 1)], 0, beam)
        for k, s in enumerate((-1, 1)):
            pan = m.pivot(f"pan{k}", (s * 1.62, 0, -.06))
            pan.parent = beam
            part(m, "dark", lambda q: [box(q, (0, 0, 0), (.016, .016, 1.34), matrix=R(a, 4, "Z") @ T((.36, 0, -.62)) @ R(-.60, 4, "Y")) for a in (PI / 6, 5 * PI / 6, 3 * PI / 2)] + [box(q, (0, 0, -.02), (.10, .10, .10))], 0, pan)
            part(m, "hull", lambda q: tube(q, (0, 0, -1.34), [(0, .16), (.03, .46), (.09, .74), (.16, .80), (.16, .75), (.10, .70)], 48, axis="Z", cap=False), 0, pan)
            part(m, "dark", lambda q: tube(q, (0, 0, -1.27), [(0, .60), (.03, .70)], 48, axis="Z"), 0, pan)
            part(m, "paint", lambda q: ring(q, .79, .018, .028, 64, centre=(0, 0, -1.18)), 0, pan)
            part(m, "glow", lambda q: tube(q, (0, 0, -1.44), [(0, .02), (.06, .08), (.11, .10)], 16, axis="Z"), 0, pan)

    def ware_power(m):
        """Cells in a rack, full to the brim."""
        part(m, "dark", lambda q: [box(q, (0, 0, -.62), (1.5, 1.1, .16)), box(q, (0, 0, .58), (1.5, 1.1, .08))] + [box(q, (x, y, 0), (.07, .07, 1.2)) for x in (-.70, .70) for y in (-.50, .50)], .02)
        for i in range(3):
            for j in range(2):
                x, y = -.46 + i * .46, -.25 + j * .5
                part(m, "hull", lambda q: [tube(q, (x, y, -.54), [(0, .18), (.16, .18), (.20, .13)], 20, axis="Z"), tube(q, (x, y, .54), [(0, .18), (-.16, .18), (-.20, .13)], 20, axis="Z")], 0)
                part(m, "glow", lambda q: tube(q, (x, y, -.36), [(0, .125), (.72, .125)], 20, axis="Z"), 0)
                part(m, "dark", lambda q: [ring(q, .15, .02, .02, 20, centre=(x, y, z)) for z in (-.15, .02, .19)], 0)
        part(m, "paint", lambda q: [box(q, (0, s * .56, -.62), (1.3, .02, .10)) for s in (-1, 1)], 0)

    def ware_ore(m):
        """An open skip of ore, and bars of what has been made of it."""
        part(m, "dark", lambda q: [box(q, (0, 0, -.62), (1.7, 1.2, .12)), box(q, (-.82, 0, -.34), (.08, 1.2, .5)), box(q, (.82, 0, -.34), (.08, 1.2, .5)), box(q, (0, -.57, -.34), (1.7, .08, .5)), box(q, (0, .57, -.34), (1.7, .08, .5))], .02)
        part(m, "paint", lambda q: [box(q, (0, s * .62, -.30), (1.2, .02, .14)) for s in (-1, 1)], 0)

        def rocks(q):
            for _ in range(46):
                x, y = m.rng.uniform(-.66, .66), m.rng.uniform(-.42, .42)
                bmesh.ops.create_icosphere(q, subdivisions=2, radius=m.rng.uniform(.11, .24), matrix=T((x, y, -.20 + (.55 - abs(x) * .5 - abs(y) * .5) * m.rng.random())) @ R(m.rng.uniform(0, 6), 4, "X") @ Matrix.Diagonal((1, m.rng.uniform(.6, 1), m.rng.uniform(.6, .9), 1)))
            for v in q.verts:
                v.co += v.normal * m.rng.uniform(-.022, .022)
        part(m, "stone", rocks, 0)
        part(m, "ember", lambda q: [box(q, (0, 0, 0), (.05, .05, .02), matrix=T((m.rng.uniform(-.5, .5), m.rng.uniform(-.3, .3), .12)) @ R(m.rng.uniform(0, 6), 4, "X")) for _ in range(12)], 0)
        part(m, "hull", lambda q: [box(q, (-.30 + i * .30, 0, .44 + j * .15), (.24, .62, .12), taper=.9) for j in range(2) for i in range(3 - j)], .02)

    def ware_food(m):
        """A garden under glass."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.70), [(0, .60), (.08, .86), (.26, .92), (.30, .86)], 48, axis="Z"), 0)
        part(m, "paint", lambda q: ring(q, .92, .015, .05, 64, centre=(0, 0, -.52)), 0)
        part(m, "stone", lambda q: tube(q, (0, 0, -.42), [(0, .84), (.05, .80)], 40, axis="Z"), 0)

        def plants(q):
            for _ in range(60):
                a, r, h = m.rng.uniform(0, 2 * PI), .74 * m.rng.random() ** .5, m.rng.uniform(.18, .70)
                for k in range(5):
                    box(q, (0, 0, 0), (.018, .11, h), matrix=T((math.cos(a) * r, math.sin(a) * r, -.38)) @ R(k * 1.26 + a, 4, "Z") @ R(.34, 4, "X") @ T((0, 0, h * .42)))
        part(m, "leaf", plants, 0)

        def fruit(q):
            for _ in range(26):
                a, r = m.rng.uniform(0, 2 * PI), .70 * m.rng.random() ** .5
                bmesh.ops.create_icosphere(q, subdivisions=2, radius=.055, matrix=T((math.cos(a) * r, math.sin(a) * r, m.rng.uniform(-.15, .22))))
        part(m, "window", fruit, 0)
        part(m, "dark", lambda q: [ring(q, .88, .014, .014, 40, start=0, end=PI, axis="Y", centre=(0, 0, -.38)), ring(q, .50, .012, .012, 48, centre=(0, 0, .34))], 0)
        glass = bmesh.new()
        bmesh.ops.create_uvsphere(glass, u_segments=32, v_segments=20, radius=.88)
        bmesh.ops.delete(glass, geom=[v for v in glass.verts if v.co.z < -.02], context="VERTS")
        bmesh.ops.transform(glass, matrix=T((0, 0, -.38)), verts=glass.verts)
        m.add(glass, "visor", 0)

    def ware_lesson(m):
        """An open book of light."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.80), [(0, .52), (.08, .56), (.14, .30), (.42, .12), (.56, .20)], 32, axis="Z"), 0)
        part(m, "paint", lambda q: ring(q, .56, .015, .03, 48, centre=(0, 0, -.71)), 0)
        for s in (-1, 1):
            q0 = T((0, 0, -.10)) @ R(-s * .42, 4, "Y") @ T((s * .52, 0, 0))
            part(m, "dark", lambda q: box(q, (0, 0, 0), (1.02, 1.30, .05), matrix=q0), .012)
            part(m, "hull", lambda q: [box(q, (0, 0, 0), (.95 - k * .02, 1.22, .010), matrix=q0 @ T((0, 0, .04 + k * .018))) for k in range(5)], 0)
            part(m, "glow", lambda q: [box(q, (0, 0, 0), (m.rng.uniform(.35, .75), .020, .008), matrix=q0 @ T((0, -.46 + k * .115, .125))) for k in range(9)], 0)
        above = m.pivot("wheel", (0, 0, .72))
        part(m, "glow", lambda q: [ring(q, .34, .012, .012, 48), turned(lambda p: ring(p, .34, .012, .012, 48), R(PI / 2, 4, "X"))(q)], 0, above)
        core = bmesh.new()
        bmesh.ops.create_icosphere(core, subdivisions=1, radius=.17)
        m.add(core, "crystal", 0, parent=above)

    def ware_truce(m):
        """Two spears tied together, points down."""
        for s in (-1, 1):
            q0 = R(s * .42, 4, "Y")
            part(m, "dark", turned(lambda q: tube(q, (0, s * .07, -.75), [(0, .035), (1.75, .035)], 12, axis="Z"), q0), 0)
            part(m, "hull", turned(lambda q: tube(q, (0, s * .07, -1.12), [(0, .004), (.30, .12), (.38, .05)], 6, axis="Z"), q0), 0)
            part(m, "paint", turned(lambda q: [box(q, (.17, s * .07, .82), (.30, .015, .26))], q0), 0)
            part(m, "glow", turned(lambda q: tube(q, (0, s * .07, 1.0), [(0, .03), (.05, .06), (.12, .01)], 12, axis="Z"), q0), 0)
        part(m, "window", lambda q: [turned(lambda p: ring(p, .16, .025, .028, 32, centre=(0, 0, z)), R(PI / 2, 4, "X") @ R(.2, 4, "Y"))(q) for z in (-.09, 0, .09)], 0)

    def ware_pact(m):
        """Two rings, neither of which can leave."""
        for k, (material, x, tilt) in enumerate((("paint", -.36, .5), ("hull", .36, -.8))):
            q0 = T((x, 0, 0)) @ R(PI / 2 + tilt, 4, "X")
            part(m, material, turned(lambda q: ring(q, .62, .085, .10, 72), q0), .02)
            part(m, "glow", turned(lambda q: [ring(q, .62, .02, .108, 72)], q0), 0)
            part(m, "dark", turned(lambda q: around(q, 12, (.72, 0, 0), (.05, .10, .12)), q0), .01)

    def ware_peace(m):
        """A light that somebody keeps from the wind."""
        part(m, "stone", lambda q: tube(q, (0, 0, -.85), [(0, .46), (.10, .52), (.18, .30), (.36, .16), (.50, .34), (.58, .40), (.60, .32)], 32, axis="Z"), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -.27), [(0, .20), (.14, .22), (.40, .11), (.70, .01)], 24, axis="Z"), 0)

        def leaves(q):
            for s in (-1, 1):
                for k in range(13):
                    a = -.9 + k * .165
                    for side in (-1, 1):
                        bmesh.ops.create_icosphere(q, subdivisions=2, radius=1, matrix=T((s * math.cos(a) * .82, side * .05, math.sin(a) * .82)) @ R(-s * (a + PI / 2 - side * .55), 4, "Y") @ T((0, 0, .11)) @ Matrix.Diagonal((.055, .022, .15, 1)))
        part(m, "leaf", leaves, 0)
        part(m, "dark", lambda q: [ring(q, .82, .014, .014, 32, start=-.95, end=1.15, axis="Y"), ring(q, .82, .014, .014, 32, start=PI - 1.15, end=PI + .95, axis="Y")], 0)

    def ware_vote(m):
        """A stone that has been given and is not taken back."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.85), [(0, .62), (.08, .68), (.16, .42), (.50, .30), (.62, .58), (.80, .74), (.80, .66), (.66, .46)], 40, axis="Z", cap=False), 0)
        part(m, "dark", lambda q: [tube(q, (0, 0, -.20), [(0, .46), (.03, .50)], 40, axis="Z")] + [box(q, (0, 0, 0), (.03, .05, .24), matrix=R(k * PI / 6, 4, "Z") @ T((.67, 0, -.13)) @ R(.40, 4, "Y")) for k in range(12)], 0)
        part(m, "paint", lambda q: ring(q, .74, .014, .025, 64, centre=(0, 0, -.06)), 0)
        token = m.pivot("wheel", (0, 0, .42))
        part(m, "hull", turned(lambda q: tube(q, (0, 0, -.05), [(0, .30), (.02, .33), (.08, .33), (.10, .30)], 36, axis="Z"), R(PI / 2, 4, "X")), 0, token)
        part(m, "glow", turned(lambda q: [ring(q, .22, .018, .056, 36), tube(q, (0, 0, -.056), [(0, .09), (.112, .09)], 6, axis="Z")], R(PI / 2, 4, "X")), 0, token)

    def assembly(m):
        """The hall of the Moot: eight gates of one size, and in the middle a floor where whoever speaks stands alone."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.50), [(0, .20), (.06, .90), (.22, 1.45), (.38, 1.66), (.46, 1.66), (.42, 1.52), (.28, 1.10), (.20, .60)], 96, axis="Z", cap=False), 0)
        for i in range(4):
            r = .70 + i * .235
            part(m, "stone" if i % 2 else "hull", lambda q: ring(q, r, .10, .03, 96, centre=(0, 0, -.27 + i * .095)), .006)
            part(m, "window", lambda q: around(q, 28 + i * 12, (r, 0, -.21 + i * .095), (.022, .022, .05), only=lambda k: m.rng.random() < .8), 0)
        part(m, "dark", lambda q: tube(q, (0, 0, -.34), [(0, .58), (.05, .58)], 64, axis="Z"), 0)
        part(m, "glow", lambda q: [ring(q, .56, .012, .012, 96, centre=(0, 0, -.285)), tube(q, (0, 0, -.29), [(0, .16), (.02, .16)], 32, axis="Z")], 0)
        for i in range(8):
            q0 = R(2 * PI * (i + .5) / 8, 4, "Z")

            def rib(q, w, out, deep):
                last = None
                for k in range(15):
                    a = -.30 + k * .115
                    p = (1.72 + .34 * math.sin(a * 1.9) + out, -.25 + 1.75 * math.sin(max(0, a)) * 1.0 + min(0, a) * .8)
                    p = (p[0] - .95 * max(0, a - .55) ** 1.35, p[1])
                    if last:
                        dx, dz = p[0] - last[0], p[1] - last[1]
                        box(q, (0, 0, 0), (deep * (1 - k * .035), w * (1 - k * .045), math.hypot(dx, dz) * 1.08), matrix=q0 @ T(((p[0] + last[0]) / 2, 0, (p[1] + last[1]) / 2)) @ R(math.atan2(dx, dz), 4, "Y"))
                    last = p
            part(m, "hull", lambda q: rib(q, .26, 0, .12), .02)
            part(m, "dark", lambda q: rib(q, .12, .055, .10), .008)
            part(m, "glow", lambda q: rib(q, .025, -.062, .014), 0)
            q1 = R(2 * PI * i / 8, 4, "Z")
            part(m, "dark", lambda q: [box(q, (0, 0, 0), (.62, .20, .10), matrix=q1 @ T((1.95, 0, -.20))), box(q, (0, 0, 0), (.10, .52, .42), matrix=q1 @ T((2.22, 0, -.12)))], .014)
            part(m, "paint", lambda q: box(q, (0, 0, 0), (.02, .40, .05), matrix=q1 @ T((2.28, 0, .12))), 0)
            part(m, "glow", lambda q: box(q, (0, 0, 0), (.02, .30, .22), matrix=q1 @ T((2.275, 0, -.12))), 0)
            part(m, "window", lambda q: [box(q, (0, 0, 0), (.05, .012, .035), matrix=q1 @ T((1.76 + k * .075, s * .105, -.18))) for k in range(6) for s in (-1, 1)], 0)
        part(m, "hull", lambda q: tube(q, (0, 0, -1.95), [(0, .04), (.20, .12), (.80, .20), (1.15, .42), (1.40, .80), (1.50, .95)], 32, axis="Z"), 0, plates=0)
        part(m, "window", lambda q: [around(q, 22, (.20 + j * .03, 0, -1.10 + j * .07), (.02, .025, .035), only=lambda k: m.rng.random() < .6) for j in range(4)], 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -2.05), [(0, .03), (.10, .10)], 16, axis="Z"), 0)
        low = m.pivot("wheel0", (0, 0, -1.02))
        part(m, "dark", lambda q: [ring(q, 1.10, .04, .03, 96)] + [around(q, 4, (.68, 0, 0), (.85, .035, .03))], .004, low)
        part(m, "hull", lambda q: around(q, 8, (1.10, 0, 0), (.20, .30, .13)), .014, low)
        part(m, "window", lambda q: around(q, 8, (1.21, 0, 0), (.012, .20, .05)), 0, low)

    return (balance, ware_power, ware_ore, ware_food, ware_lesson, ware_truce, ware_pact, ware_peace, ware_vote, assembly)
