"""What empires do with words: the scales between two of them, the goods on the scales, and the hall where all of them meet."""
import math

import bmesh
from mathutils import Matrix, Vector

from soft import ball, limb, put, thick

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
        """Two spears driven into one stone and tied together, for as long as the sand runs."""
        def rock(q):
            for x, y, z, s in ((0, 0, -1.02, (.80, .62, .26)), (.42, .24, -.95, (.36, .30, .22)), (-.46, -.20, -.94, (.34, .32, .24)), (.10, -.44, -1.02, (.34, .22, .18)), (-.30, .38, -1.04, (.30, .24, .16)), (.74, -.10, -1.08, (.26, .24, .15)), (-.80, .10, -1.08, (.24, .26, .14)), (.30, .56, -1.08, (.24, .18, .12)), (-.20, -.62, -1.10, (.20, .16, .10))):
                ball(q, (x, y, z), s, 2)
            for v in q.verts:
                v.co += v.co.normalized() * m.rng.uniform(-.045, .045)
        part(m, "stone", rock, 0)
        part(m, "leaf", lambda q: [limb(q, [((x + a * .02, y, -.92), .012), ((x + a * .06, y + .02 * a, -.80), .011), ((x + a * .14, y + .03 * a, -.72 + .02 * a), .002)], 4, 5, flat=.35) for x, y in ((.56, .02), (.62, .22), (-.60, -.02), (-.52, .28), (.36, -.36), (-.40, -.42)) for a in (-1.6, -.9, -.2, .5, 1.2)], 0)  # it has stood here a while
        for s in (-1, 1):  # the shields, laid down
            t = T((s * .58, -.36, -.74)) @ R(s * .55, 4, "Z") @ R(PI / 2 - .42, 4, "X")
            part(m, "paint" if s < 0 else "hull", lambda q: put(q, t, lambda p: tube(p, (0, 0, 0), [(0, .27), (.03, .28), (.05, .24), (.09, .13), (.10, .10)], 28, axis="Z")), 0)
            part(m, "dark", lambda q: put(q, t, lambda p: (ring(p, .275, .016, .026, 40, centre=(0, 0, .018)), around(p, 10, (.235, 0, .055), (.028, .028, .020)))), .003)
            part(m, "glow" if s > 0 else "crystal", lambda q: put(q, t, lambda p: ball(p, (0, 0, .10), (.075, .075, .045), 2)), 0)
        for s in (-1, 1):
            q0 = T((0, s * .09, 0)) @ R(s * .40, 4, "Y")
            part(m, "dark", lambda q: put(q, q0, lambda p: (tube(p, (0, 0, -1.02), [(0, .036), (1.70, .030)], 12, axis="Z"), [ring(p, .036, .012, .05, 14, centre=(0, 0, z)) for z in (-.62, -.50, .30, .40)], [box(p, (0, 0, 0), (.012, .10, .012), matrix=T((0, 0, .32 + k * .028)) @ R(k * .8, 4, "Z")) for k in range(4)])), 0)
            part(m, "hull", lambda q: put(q, q0, lambda p: (tube(p, (0, 0, .64), [(0, .045), (.05, .075), (.09, .045), (.12, .050)], 12, axis="Z"), [box(p, (0, 0, 0), (.17 - k * .026, .050 - k * .006, .07), matrix=T((0, 0, .78 + k * .066))) for k in range(6)])), .006)
            part(m, "glow", lambda q: put(q, q0, lambda p: box(p, (0, 0, .95), (.018, .060, .30))), 0)

            def pennant(q):  # cloth that hangs, torn at its end
                rows = []
                for k in range(15):
                    t = k / 14
                    drop, wave = -.10 * t - .20 * t * t, .09 * math.sin(t * 7 + s) * (.3 + t)
                    rows.append([q.verts.new((s * (.03 + .78 * t), wave + s * .02, .60 + drop - h * (.46 - .12 * t) - (.05 * (k % 3 == 0) if h == 1 and k > 7 else 0))) for h in (0, .34, .67, 1)])
                for a, c in zip(rows, rows[1:]):
                    for i in range(3):
                        q.faces.new((a[i], c[i], c[i + 1], a[i + 1]))
                thick(q, .012)
            part(m, "paint", lambda q: put(q, q0, pennant), 0)
            # what was shot before the truce still stands in the ground
            part(m, "dark", lambda q: [limb(q, [((s * x, y, -.95), .013), ((s * (x + .10 * lean), y, -.95 + tall), .011)], 2, 6) for x, y, tall, lean in ((.74, .10, .62, 1), (.60, .34, .74, .4), (.80, -.12, .48, 1.6))], 0)
            part(m, "web", lambda q: [put(q, T((s * (x + .10 * lean), y, -.95 + tall)) @ R(k * PI / 3, 4, "Z"), lambda p: box(p, (0, 0, -.05), (.10, .006, .13))) for x, y, tall, lean in ((.74, .10, .62, 1), (.60, .34, .74, .4), (.80, -.12, .48, 1.6)) for k in range(3)], 0)

        def rope(q):
            for k in range(6):
                put(q, T((0, 0, (k - 2.5) * .042)) @ R(.30 * (-1) ** k, 4, "Y") @ R(.18, 4, "X"), lambda p: limb(p, [((.115 * math.cos(a), .165 * math.sin(a), 0), .024) for a in [2 * PI * i / 8 for i in range(9)]], 3, 6))
            limb(q, [((.08, -.17, -.02), .024), ((.15, -.22, -.20), .024), ((.10, -.20, -.38), .022), ((.17, -.21, -.52), .036)], 6, 7)
            limb(q, [((-.06, -.17, -.02), .024), ((-.10, -.24, -.16), .024), ((-.16, -.22, -.32), .036)], 6, 7)
        part(m, "web", rope, 0)
        # behind: the terms, carved in a slab that both have sealed
        slab = T((0, .46, -.42)) @ R(-.16, 4, "X")
        part(m, "stone", lambda q: put(q, slab, lambda p: (box(p, (0, 0, 0), (.92, .13, .98)), box(p, (0, .01, .53), (.70, .12, .12)), box(p, (0, .02, -.52), (1.12, .24, .14)))), .022)
        part(m, "dark", lambda q: put(q, slab, lambda p: [box(p, (-.36 + .045 + k * .09, y, .36 - j * .115), (.055 if (j * 5 + k * 3) % 4 else .02, .014, .040)) for y in (-.066, .066) for j in range(6) for k in range(9) if (j * 7 + k) % 5]), 0)
        part(m, "glow", lambda q: put(q, slab, lambda p: [box(p, (0, y, .455), (.66, .012, .016)) for y in (-.066, .066)]), 0)
        for s, material in ((-1, "paint"), (1, "hull")):
            seal = slab @ T((s * .24, .075, -.36)) @ R(-PI / 2, 4, "X")
            part(m, material, lambda q: put(q, seal, lambda p: (tube(p, (0, 0, 0), [(0, .125), (.03, .120), (.04, .09)], 20, axis="Z"), around(p, 10, (.125, 0, .012), (.04, .035, .022)))), .003)
            part(m, "crystal" if s < 0 else "glow", lambda q: put(q, seal, lambda p: around(p, 3 if s < 0 else 4, (.045, 0, .045), (.07, .022, .016))), 0)
            part(m, "web", lambda q: put(q, seal, lambda p: [limb(p, [((x, .10, .01), .024), ((x * 1.6, .20, .03), .026), ((x * 1.4, .31, .02), .022)], 4, 6, flat=.25) for x in (-.05, .05)]), 0)
        # the sand: in front, under the knot
        q1 = T((0, -.40, -.44)) @ Matrix.Scale(1.55, 4)
        part(m, "hull", lambda q: put(q, q1, lambda p: [tube(p, (0, 0, z), [(0, .20), (.02, .23), (.05, .23), (.07, .20)], 24, axis="Z") for z in (-.33, .26)]), 0)
        part(m, "paint", lambda q: put(q, q1, lambda p: [tube(p, (.175 * math.cos(a), .175 * math.sin(a), -.28), [(0, .018), (.09, .014), (.27, .024), (.45, .014), (.56, .018)], 10, axis="Z") for a in (PI / 4, 3 * PI / 4, 5 * PI / 4, 7 * PI / 4)]), 0)
        part(m, "visor", lambda q: put(q, q1, lambda p: tube(p, (0, 0, -.26), [(0, .13), (.08, .145), (.17, .10), (.255, .022), (.27, .022), (.355, .10), (.44, .145), (.52, .13)], 24, axis="Z")), 0)
        part(m, "glow", lambda q: put(q, q1, lambda p: (tube(p, (0, 0, -.255), [(0, .115), (.05, .12), (.15, .02)], 20, axis="Z"), tube(p, (0, 0, -.12), [(0, .007), (.16, .007)], 6, axis="Z"), tube(p, (0, 0, .03), [(0, .012), (.07, .075), (.09, .06)], 20, axis="Z"))), 0)

    def ware_pact(m):
        """Two rings made by two peoples, neither of which can leave, and the seal that both have pressed."""
        for k, (material, x, tilt) in enumerate((("paint", -.38, .5), ("hull", .38, -.8))):
            q0 = T((x, 0, 0)) @ R(PI / 2 + tilt, 4, "X")
            part(m, "hull" if k == 0 else "dark", lambda q: put(q, q0, lambda p: (ring(p, .62, .060, .075, 72), [ring(p, .62, .080, .014, 72, centre=(0, 0, z)) for z in ((-.085, .085) if k == 0 else ())])), .004)
            if k == 0:
                part(m, "dark", lambda q: put(q, q0, lambda p: [box(p, (0, 0, 0), (.09, .035, .012), matrix=R(2 * PI * i / 36, 4, "Z") @ T((.62, 0, z))) for i in range(36) for z in (-.101, .101)]), 0)
                part(m, "glow", lambda q: put(q, q0, lambda p: [ring(p, .556, .004, .012, 72, centre=(0, 0, z)) for z in (-.045, .045)]), 0)
            n = 18
            if k == 0:  # plates, bolted
                part(m, material, lambda q: put(q, q0, lambda p: [ring(p, .62, .092, .066, 4, 2 * PI * i / n + .03, 2 * PI * (i + 1) / n - .03) for i in range(n)]), .008)
                part(m, "hull", lambda q: put(q, q0, lambda p: [box(p, (0, 0, 0), (.028, .028, .028), matrix=R(2 * PI * (i + .5 + d) / n, 4, "Z") @ T((.716, 0, z))) for i in range(n) for d in (-.25, .25) for z in (-.035, .035)]), .004)
                part(m, "window", lambda q: put(q, q0, lambda p: [box(p, (0, 0, 0), (.012, .05, .018), matrix=R(2 * PI * (i + .5) / n, 4, "Z") @ T((.526, 0, 0))) for i in range(n)]), 0)
            else:  # a braid that winds round its core
                part(m, material, lambda q: put(q, q0, lambda p: [limb(p, [(((.62 + .085 * math.cos(9 * a + f)) * math.cos(a), (.62 + .085 * math.cos(9 * a + f)) * math.sin(a), .10 * math.sin(9 * a + f)), .036) for a in [2 * PI * i / 72 for i in range(73)]], 2, 8) for f in (0, 2 * PI / 3, 4 * PI / 3)]), 0)
                part(m, "crystal", lambda q: put(q, q0, lambda p: [ball(p, (.745 * math.cos(a), .745 * math.sin(a), 0), (.040, .040, .040), 1) for a in [2 * PI * i / 9 for i in range(9)]]), 0)
        # the seal, that turns where they meet
        e = m.pivot("wheel", (0, 0, 0), (.25, 0, 0))
        part(m, "glow", lambda q: ball(q, (0, 0, 0), (.115, .115, .115), 2), 0, e)
        part(m, "hull", lambda q: [put(q, R(t, 4, a), lambda p: ring(p, .19, .016, .030, 40)) for t, a in ((0, "Z"), (PI / 2, "X"), (PI / 2, "Y"))], .004, e)
        part(m, "paint", lambda q: around(q, 4, (.215, 0, 0), (.035, .09, .09), start=PI / 4), .010, e)
        for s in (-1, 1):  # what was signed hangs from it
            part(m, "web", lambda q: limb(q, [((s * .03, -.16, -.12), .030), ((s * .12, -.22, -.42), .040), ((s * .06, -.18, -.66), .044), ((s * .17, -.22, -.92), .050)], 7, 8, flat=.22), 0)

    def ware_peace(m):
        """A light in a lantern of glass that somebody keeps from the wind, between two branches."""
        part(m, "stone", lambda q: tube(q, (0, 0, -.88), [(0, .50), (.05, .54), (.10, .52), (.13, .42), (.20, .36), (.22, .22), (.40, .15), (.48, .20), (.54, .36), (.60, .40), (.62, .34)], 40, axis="Z"), 0)
        part(m, "stone", lambda q: around(q, 16, (.17, 0, -.60), (.035, .034, .20)) or around(q, 20, (.455, 0, -.725), (.05, .07, .045)), .008)
        part(m, "paint", lambda q: [ring(q, .405, .012, .018, 48, centre=(0, 0, -.30)), ring(q, .225, .014, .018, 32, centre=(0, 0, -.665))], 0)
        part(m, "dark", lambda q: (tube(q, (0, 0, -.27), [(0, .30), (.03, .31), (.05, .27)], 32, axis="Z"), [limb(q, [((.27 * math.cos(a), .27 * math.sin(a), -.24), .013), ((.315 * math.cos(a), .315 * math.sin(a), .02), .012), ((.25 * math.cos(a), .25 * math.sin(a), .28), .012), ((.06 * math.cos(a), .06 * math.sin(a), .45), .013)], 6, 7) for a in [2 * PI * i / 8 for i in range(8)]], ring(q, .318, .009, .012, 40, centre=(0, 0, .03))), 0)
        part(m, "hull", lambda q: tube(q, (0, 0, .42), [(0, .10), (.03, .115), (.07, .06), (.11, .035), (.13, .055), (.17, .055), (.20, .01)], 20, axis="Z"), 0)
        part(m, "visor", lambda q: tube(q, (0, 0, -.23), [(0, .255), (.24, .300), (.48, .240), (.64, .075)], 32, axis="Z", cap=False), 0)

        def flame(q):
            for i, (x, y, tall, r) in enumerate(((0, 0, .50, .095), (.075, .02, .34, .062), (-.065, .035, .30, .060), (.01, -.075, .27, .055), (-.02, .07, .22, .05))):
                lean = .05 * math.sin(i * 2.4)
                limb(q, [((x, y, -.20), r * .55), ((x * 1.15, y * 1.15, -.20 + tall * .28), r), ((x * .8 + lean, y * .8, -.20 + tall * .62), r * .55), ((x * .4 + lean * .3, y * .5, -.20 + tall), .003)], 6, 12)
        part(m, "ember", flame, 0)
        part(m, "glow", lambda q: ball(q, (0, 0, -.10), (.055, .055, .10), 2), 0)

        def leaf(q, matrix, long, wide):
            rows = []
            for k in range(7):
                t = k / 6
                w = wide * math.sin(PI * min(1, t * .92 + .08)) ** .8 * (1 - .25 * t)
                rows.append([q.verts.new(matrix @ Vector((x * w, long * t, .20 * long * t * t + .35 * abs(x) * w))) for x in (-1, -.5, 0, .5, 1)])
            for a, c in zip(rows, rows[1:]):
                for i in range(4):
                    q.faces.new((a[i], a[i + 1], c[i + 1], c[i]))

        def branches(q):
            for s in (-1, 1):
                for k in range(17):
                    a = -1.02 + k * .128
                    for side in (-1, 1):
                        out = Vector((s * math.cos(a), 0, math.sin(a)))
                        along = Vector((-s * math.sin(a), 0, math.cos(a)))
                        way = (along * .75 + out * side * .55 + Vector((0, m.rng.uniform(-.45, .45), 0))).normalized()
                        across = way.cross(Vector((0, 1, 0))).normalized()
                        up = across.cross(way)
                        w = Matrix((across, way, up)).transposed().to_4x4()
                        leaf(q, T(out * .84) @ w, m.rng.uniform(.19, .25) * (1 - .25 * k / 16), .058)
            thick(q, .010)
        part(m, "leaf", branches, 0)
        part(m, "dark", lambda q: [limb(q, [((s * math.cos(a) * .84, 0, math.sin(a) * .84), .024 - .013 * k / 6) for k, a in enumerate([-1.15 + .37 * i for i in range(7)])], 5, 8) for s in (-1, 1)], 0)
        part(m, "ember", lambda q: [ball(q, (s * math.cos(a) * .90, y, math.sin(a) * .90), (.030, .030, .030), 2) for s in (-1, 1) for a, y in ((-.72, .06), (-.30, -.07), (.05, .06), (.42, -.06), (.70, .05))], 0)
        part(m, "web", lambda q: [ring(q, .84, .028, .040, 6, start=PI * 1.5 + s * .52 - .05, end=PI * 1.5 + s * .52 + .05, axis="Y") for s in (-1, 1)], .004)

    def ware_vote(m):
        """An urn of glass with the stones that have been given. None of them is taken back."""
        part(m, "stone", lambda q: tube(q, (0, 0, -.98), [(0, .72), (.05, .74), (.09, .72), (.09, .62), (.15, .60), (.18, .52)], 8, axis="Z"), .012)
        part(m, "hull", lambda q: tube(q, (0, 0, -.80), [(0, .50), (.05, .44), (.10, .22), (.20, .17), (.30, .24), (.36, .46), (.40, .52), (.44, .50)], 40, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 20, (.215, 0, -.60), (.035, .030, .17)), .006)
        # the eight gates of the hall, that carry the lid
        for i in range(8):
            a = 2 * PI * i / 8
            c, s = math.cos(a), math.sin(a)
            part(m, "hull", lambda q: limb(q, [((c * .50, s * .50, -.40), .036), ((c * .60, s * .60, -.16), .032), ((c * .575, s * .575, .10), .030), ((c * .44, s * .44, .33), .034)], 6, 8), 0)
            part(m, "dark", lambda q: box(q, (0, 0, 0), (.09, .11, .07), matrix=R(a, 4, "Z") @ T((.52, 0, -.40))), .010)
            part(m, "glow", lambda q: box(q, (0, 0, 0), (.012, .045, .10), matrix=R(a, 4, "Z") @ T((.640, 0, -.10)) @ R(-.10, 4, "Y")), 0)
        part(m, "visor", lambda q: tube(q, (0, 0, -.37), [(0, .47), (.10, .53), (.24, .555), (.45, .52), (.66, .41)], 40, axis="Z", cap=False), 0)

        def stones(q, mine):
            for k in range(120):
                r, a = .42 * math.sqrt(m.rng.random()), m.rng.uniform(0, 2 * PI)
                z = -.33 + .50 * (k / 120) * (1.10 - r)
                if (k % 3 == 0) == mine:
                    put(q, T((r * math.cos(a), r * math.sin(a), z)) @ R(m.rng.uniform(-.7, .7), 4, "X") @ R(m.rng.uniform(-.7, .7), 4, "Y"), lambda p: tube(p, (0, 0, -.018), [(0, .070), (.010, .082), (.026, .082), (.036, .070)], 14, axis="Z"))
        part(m, "paint", lambda q: stones(q, True), 0)
        part(m, "crystal", lambda q: stones(q, False), 0)
        part(m, "hull", lambda q: tube(q, (0, 0, .29), [(0, .43), (.04, .47), (.09, .46), (.13, .36), (.17, .24), (.20, .22), (.20, .17), (.10, .15)], 40, axis="Z", cap=False), 0)
        part(m, "paint", lambda q: ring(q, .475, .012, .020, 56, centre=(0, 0, .345)), 0)
        part(m, "window", lambda q: around(q, 24, (.355, 0, .435), (.035, .020, .012), tilt=R(.75, 4, "Y")), 0)
        part(m, "dark", lambda q: around(q, 8, (.30, 0, .475), (.13, .05, .05), start=PI / 8, tilt=R(.65, 4, "Y")), .008)
        part(m, "glow", lambda q: ring(q, .185, .010, .014, 40, centre=(0, 0, .495)), 0)
        part(m, "paint", lambda q: around(q, 8, (.625, 0, -.86), (.02, .26, .045), start=PI / 8), .004)
        part(m, "crystal", lambda q: [put(q, R(2 * PI * k / 8 + PI / 8, 4, "Z"), lambda p: ball(p, (.585, 0, -.815), (.030, .030, .030), 2)) for k in range(8)], 0)
        part(m, "glow", lambda q: ring(q, .455, .010, .008, 48, centre=(0, 0, -.752)), 0)
        part(m, "window", lambda q: around(q, 32, (.505, 0, -.385), (.02, .03, .016), start=.05), 0)
        token = m.pivot("wheel", (0, 0, .76))
        flat = R(PI / 2, 4, "X")
        part(m, "paint", lambda q: put(q, flat, lambda p: (ring(p, .185, .030, .032, 40), around(p, 16, (.185, 0, 0), (.022, .022, .078)))), 0, token)
        part(m, "crystal", lambda q: put(q, flat, lambda p: tube(p, (0, 0, -.022), [(0, .150), (.044, .150)], 32, axis="Z")), 0, token)
        part(m, "glow", lambda q: put(q, flat, lambda p: [box(p, (0, 0, 0), (.020, .17, .064), matrix=R(k * PI / 4, 4, "Z")) for k in range(4)]), 0, token)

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
