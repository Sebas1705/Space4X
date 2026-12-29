"""The station that each of the four species builds over its worlds, about three units wide. Their bodies are in bodies.py."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

from soft import ball, bell, curve, flesh, limb, part

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def species(b):
    box, tube, ring = b.box, b.tube, b.ring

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

    return __import__("bodies").bodies(b) + (port_sedari, port_okhul, port_velim, port_tarrow)
