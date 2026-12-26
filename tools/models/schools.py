"""The schools of thought: one machine for each, seen on the research page and in the systems of whoever follows it. Every one is about four units wide.

build.py passes itself in, so that both files share the same tools. Objects called turn_wheel_* turn around the vertical axis, turn_ring_* around the nose.
"""
import math

import bmesh
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def schools(b):
    box, loft, tube, ring = b.box, b.loft, b.tube, b.ring

    def part(m, material, draw, bevel=.008, parent=None, plates=0.0):
        bm = bmesh.new()
        draw(bm)
        if plates:
            m.armour(bm, .014, 1, plates)
        return m.add(bm, material, bevel, parent=parent)

    def around(bm, n, at, size, axis="Z", start=0.0, tilt=None):
        """The same box n times around an axis."""
        for i in range(n):
            q = R(start + 2 * PI * i / n, 4, axis) @ T(at)
            box(bm, (0, 0, 0), size, matrix=q @ tilt if tilt is not None else q)

    def lamps(m, n, radius, z, size=(.02, .05, .03), fill=.75, parent=None):
        def draw(bm):
            for i in range(n):
                if m.rng.random() < fill:
                    box(bm, (0, 0, 0), size, matrix=R(2 * PI * i / n, 4, "Z") @ T((radius, 0, z)))
        part(m, "window", draw, 0, parent)

    def seed_fleets(m):
        """An ark: pods for the settlers around a long spine."""
        part(m, "hull", lambda q: loft([(-1.9, 0, 0, .3, .28, .6), (-1.3, 0, 0, .34, .3, .6), (1.3, 0, 0, .24, .22, .6), (1.9, 0, 0, .36, .32, .6), (2.4, 0, 0, .12, .1, .6)], q), plates=.5)
        for i in range(3):
            y = -.95 + i * .95
            e = m.pivot(f"ring{i}", (0, y, 0))
            part(m, "dark", lambda q: around(q, 3, (.45, 0, 0), (.7, .08, .08), "Y"), parent=e)
            for k in range(6):
                a = k * PI / 3
                at = (math.cos(a) * .92, -.32, math.sin(a) * .92)
                part(m, "paint" if k % 3 == 0 else "hull", lambda q: tube(q, at, [(0, .06), (.08, .24), (.56, .24), (.64, .06)], 16), .004, e)
                part(m, "window", lambda q: ring(q, .245, .006, .02, 16, axis="Y", centre=(at[0], 0, at[2])), 0, e)
        m.windows((.1,), (-1.6, 2.1), .06)
        m.engine(0, -1.95, 0, .24, .35)

    def deep_gardens(m):
        """Terraces of green under glass, one above the other."""
        for i, (z, r) in enumerate(((-.75, 1.75), (0, 1.35), (.7, .92))):
            part(m, "hull", lambda q: tube(q, (0, 0, z - .16), [(0, r * .55), (.12, r), (.2, r * 1.02), (.2, r * .9), (.14, r * .88)], 48, axis="Z"), 0)
            part(m, "stone", lambda q: tube(q, (0, 0, z - .02), [(0, r * .87), (.03, r * .87)], 40, axis="Z"), 0)
            part(m, "paint", lambda q: ring(q, r * 1.02, .02, .035, 64, centre=(0, 0, z)), 0)

            def grove(q):
                for _ in range(int(60 * r)):
                    a, d, h = m.rng.uniform(0, 2 * PI), r * .84 * m.rng.random() ** .5, m.rng.uniform(.06, .2)
                    if d > .24:
                        tube(q, (math.cos(a) * d, math.sin(a) * d, z), [(0, h * .3), (h * .5, h * .55), (h * 1.4, .004)], 6, axis="Z")
            part(m, "crystal", grove, 0)
            part(m, "dark", lambda q: ring(q, r * .98, .012, .012, 24, 0, PI, "Y", (0, 0, z)), 0)
            part(m, "dark", lambda q: around(q, 8, (r * .93, 0, z + .16), (.02, .02, .34), tilt=R(-.35, 4, "Y")), 0)
            lamps(m, 60, r * 1.03, z - .06)
        part(m, "hull", lambda q: tube(q, (0, 0, -1.7), [(0, .05), (.3, .3), (.9, .2), (2.8, .16), (3.1, .24), (3.3, .05)], 20, axis="Z"), .006)
        part(m, "glow", lambda q: tube(q, (0, 0, -1.78), [(0, .1), (.08, .16)], 16, axis="Z"), 0)

    def roaming_drills(m):
        """A walker of the belts: three arms that hold a rock and a drill that eats it."""
        rock = bmesh.new()
        bmesh.ops.create_icosphere(rock, subdivisions=3, radius=.8, matrix=T((0, 1.6, 0)))
        for v in rock.verts:
            v.co += v.normal * m.rng.uniform(-.09, .09)
        m.add(rock, "stone", 0)
        part(m, "hull", lambda q: loft([(-1.7, 0, 0, .3, .3, .6), (-1.3, 0, 0, .62, .5, .6), (-.4, 0, 0, .66, .52, .6), (0, 0, 0, .4, .4, .6)], q), plates=.4)
        e = m.pivot("ring", (0, .1, 0))
        part(m, "dark", lambda q: tube(q, (0, 0, 0), [(0, .34), (.2, .36), (.75, .04)], 12), 0, e)
        part(m, "paint", lambda q: [box(q, (0, 0, 0), (.05, .34, .07), matrix=R(i * PI / 4, 4, "Y") @ T((.24 - i % 2 * .06, .22 + i % 2 * .16, 0)) @ R(.55, 4, "Z")) for i in range(8)], 0, e)
        for i in range(3):
            q0 = R(i * 2 * PI / 3 + PI / 2, 4, "Y")
            part(m, "hull", lambda q: box(q, (0, 0, 0), (.13, 1.25, .13), matrix=q0 @ T((.95, .1, 0)) @ R(-.32, 4, "Z")), .02)
            part(m, "dark", lambda q: box(q, (0, 0, 0), (.09, 1.0, .09), matrix=q0 @ T((1.05, 1.15, 0)) @ R(.35, 4, "Z")), .01)
            part(m, "paint", lambda q: box(q, (0, 0, 0), (.24, .2, .24), matrix=q0 @ T((1.16, .68, 0))), .02)
        part(m, "window", lambda q: [box(q, (x, -.2, .53), (.12, .04, .02)) for x in (-.3, -.1, .1, .3)], 0)
        m.detail(40, (-1.6, -.1), .7)
        m.engine(.28, -1.7, 0, .16, .25)

    def core_taps(m):
        """A tower over a shaft of fire that goes down to the core."""
        def legs(q):
            for i in range(4):
                a = R(i * PI / 2 + PI / 4, 4, "Z")
                box(q, (0, 0, 0), (.12, .12, 3.0), matrix=a @ T((.72, 0, .3)) @ R(-.32, 4, "Y"))
                for k in range(5):
                    w = 1.05 - k * .17
                    box(q, (0, 0, 0), (.05, 1.62 * w, .05), matrix=R(i * PI / 2, 4, "Z") @ T((.86 * w, 0, -.9 + k * .55)))
        part(m, "hull", legs, .01)
        part(m, "dark", lambda q: tube(q, (0, 0, -1.6), [(0, 1.5), (.18, 1.62), (.36, 1.5), (.36, .5), (.1, .45)], 40, axis="Z", cap=False), 0)
        part(m, "paint", lambda q: ring(q, 1.6, .04, .05, 64, centre=(0, 0, -1.42)), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -1.75), [(0, .1), (.3, .2), (3.2, .07)], 16, axis="Z"), 0)
        part(m, "hull", lambda q: tube(q, (0, 0, 1.45), [(0, .3), (.12, .5), (.5, .5), (.7, .22), (1.0, .2), (1.05, .05)], 24, axis="Z"), 0)
        e = m.pivot("wheel", (0, 0, .5))
        part(m, "dark", lambda q: ring(q, .5, .05, .1, 32), .006, e)
        part(m, "paint", lambda q: around(q, 6, (.5, 0, 0), (.22, .16, .3)), .01, e)
        lamps(m, 90, 1.63, -1.5)
        lamps(m, 24, .505, 1.75)

    def beacon_grid(m):
        """A light on a needle with three hoops that carry power across the dark."""
        part(m, "hull", lambda q: tube(q, (0, 0, -2.3), [(0, .03), (1.2, .16), (1.6, .34), (1.9, .34), (2.2, .14), (3.6, .08), (3.7, .2), (3.9, .2)], 20, axis="Z"), 0)
        part(m, "glow", lambda q: bmesh.ops.create_icosphere(q, subdivisions=3, radius=.32, matrix=T((0, 0, 1.9))), 0)
        for i, (z, r) in enumerate(((-.5, 1.7), (.3, 1.3), (1.0, .9))):
            e = m.pivot(f"wheel{i}", (0, 0, z), (0, .12 * (-1) ** i, 0))
            part(m, "hull", lambda q: ring(q, r, .05, .07, 72), .008, e)
            part(m, "paint", lambda q: ring(q, r, .056, .02, 72), 0, e)
            part(m, "dark", lambda q: around(q, 3, (r / 2, 0, 0), (r, .035, .035)), 0, e)
            part(m, "glow", lambda q: around(q, 6, (r + .07, 0, 0), (.03, .16, .06)), 0, e)
        part(m, "dark", lambda q: around(q, 4, (.75, 0, -.55), (1.1, .5, .015), start=.4), .003)
        lamps(m, 16, .345, -.55)

    def lance_batteries(m):
        """Three long lances around a store of charge."""
        part(m, "hull", lambda q: loft([(-1.6, 0, 0, .34, .34, .5), (-1.1, 0, 0, .6, .6, .5), (.2, 0, 0, .55, .55, .5), (.7, 0, 0, .25, .25, .5)], q), plates=.4)
        for i in range(3):
            q0 = R(i * 2 * PI / 3 + PI / 2, 4, "Y") @ T((.72, 0, 0))

            def lance(q):
                n = bmesh.new()
                tube(n, (0, -.7, 0), [(0, .2), (.3, .24), (.9, .22), (1.0, .11), (2.7, .08), (2.7, .13), (3.05, .13), (3.05, .05)], 16)
                b.shift(n, q0)
                mesh = b.bpy.data.meshes.new("lance")
                n.to_mesh(mesh)
                n.free()
                q.from_mesh(mesh)
            part(m, "dark", lance, 0)
            part(m, "glow", lambda q: [box(q, (0, 0, 0), (.27, .05, .27), matrix=q0 @ T((0, -.3 + k * .16, 0))) for k in range(3)], 0)
            part(m, "paint", lambda q: box(q, (0, 0, 0), (.34, .5, .4), matrix=q0 @ T((-.1, -.55, 0))), .02)
        part(m, "glow", lambda q: tube(q, (0, .7, 0), [(0, .22), (.12, .12)], 16), 0)
        m.detail(50, (-1.5, .5), .7)
        m.windows((.2, -.2), (-1.3, .2), .06)

    def open_libraries(m):
        """Leaves that open to every side and tell what they know."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.9), [(0, .1), (.2, .42), (1.5, .42), (1.8, .1)], 8, axis="Z"), .01)
        part(m, "glow", lambda q: [ring(q, .43, .008, .03, 8, centre=(0, 0, -.5 + k * .3)) for k in range(4)], 0)
        for layer, (z, n, r, tilt) in enumerate(((-.35, 8, 1.15, .5), (.35, 8, 1.15, -.5), (0, 6, 1.65, 0))):
            e = m.pivot(f"wheel{layer}", (0, 0, z))
            t = R(tilt, 4, "Y")
            part(m, "dark", lambda q: around(q, n, (r * .5, 0, 0), (r * .8, .03, .03), start=layer * .3, tilt=t), 0, e)
            part(m, "hull", lambda q: around(q, n, (r, 0, -.24 * (1 if tilt > 0 else -1 if tilt < 0 else 0)), (.62, .5, .03), start=layer * .3, tilt=t), .006, e)
            part(m, "window", lambda q: [box(q, (0, 0, 0), (.44, .018, .036), matrix=R(layer * .3 + 2 * PI * i / n, 4, "Z") @ T((r, 0, -.24 * (1 if tilt > 0 else -1 if tilt < 0 else 0))) @ t @ T((0, -.17 + k * .085, 0))) for i in range(n) for k in range(5) if m.rng.random() < .8], 0, e)
        part(m, "paint", lambda q: tube(q, (0, 0, .85), [(0, .3), (.12, .3), (.5, .02)], 8, axis="Z"), 0)

    def sealed_vaults(m):
        """A ball of plates with a light inside that nobody else may see."""
        part(m, "glow", lambda q: bmesh.ops.create_icosphere(q, subdivisions=3, radius=.95), 0)

        def plates(q):
            bmesh.ops.create_icosphere(q, subdivisions=2, radius=1.4)
            out = bmesh.ops.inset_individual(q, faces=q.faces[:], thickness=.035, depth=0)
            bmesh.ops.delete(q, geom=out["faces"], context="FACES")
            bmesh.ops.solidify(q, geom=q.faces[:], thickness=.16)
        part(m, "hull", plates, .012)
        e = m.pivot("wheel", (0, 0, 0), (.35, 0, 0))
        part(m, "dark", lambda q: ring(q, 1.78, .05, .16, 80), .01, e)
        part(m, "paint", lambda q: around(q, 6, (1.78, 0, 0), (.18, .42, .42)), .03, e)
        lamps(m, 100, 1.835, .08, (.012, .04, .025), parent=e)
        part(m, "dark", lambda q: [tube(q, (0, 0, s * 1.35 - (.4 if s < 0 else 0)), [(0, .3), (.4, .16)] if s > 0 else [(0, .16), (.4, .3)], 16, axis="Z") for s in (1, -1)], 0)

    def mass_yards(m):
        """Three slips side by side, with a hull in each."""
        for k in range(3):
            z = (k - 1) * .95
            part(m, "hull", lambda q: [box(q, (x, 0, z - .42), (.08, 3.8, .08)) for x in (-.62, .62)] + [box(q, (0, -1.8 + i * .6, z - .42), (1.3, .06, .06)) for i in range(7)], .006)
            part(m, "dark" if k != 1 else "paint", lambda q: loft([(-1.2 + k * .15, 0, z, .12, .1, .6), (-.8, 0, z, .3, .2, .6), (.6, 0, z, .24, .17, .6), (1.4 - k * .15, 0, z, .05, .04, .6)], q), plates=.4)
            e = m.pivot(f"crane{k}", (0, 0, z + .3))
            part(m, "paint", lambda q: (box(q, (0, 0, 0), (1.5, .14, .1)), box(q, (.4, 0, -.14), (.06, .06, .25))), .006, e)
            part(m, "glow", lambda q: box(q, (.4, 0, -.28), (.05, .05, .05)), 0, e)
            part(m, "window", lambda q: [box(q, (s * .665, -1.7 + i * .2, z - .42), (.015, .05, .03)) for s in (-1, 1) for i in range(18) if m.rng.random() < .7], 0)
        part(m, "hull", lambda q: [box(q, (s * .72, y, 0), (.1, .16, 2.9)) for s in (-1, 1) for y in (-1.5, 1.5)], .01)

    def master_builders(m):
        """A tower that raises itself: two cranes over floors without walls."""
        part(m, "hull", lambda q: [box(q, (0, 0, -1.5 + i * .36), (1.5 - i * .06, 1.5 - i * .06, .06)) for i in range(8)], .008)
        part(m, "dark", lambda q: [box(q, (x, y, -.25), (.07, .07, 2.6)) for x in (-.55, 0, .55) for y in (-.55, 0, .55)], 0)
        part(m, "paint", lambda q: [box(q, (0, -.72 + i * .03, -1.32 + i * .36), (1.2 - i * .05, .03, .26)) for i in range(5)], .004)
        part(m, "window", lambda q: [box(q, (-.6 + k * .15, s * (.66 - i * .03), -1.32 + i * .36), (.07, .015, .08)) for s in (-1, 1) for i in range(6) for k in range(9) if m.rng.random() < .5], 0)
        for i, (x, z) in enumerate(((-.4, 1.15), (.4, 1.5))):
            part(m, "hull", lambda q: box(q, (x, 0, z - .1), (.13, .13, 1.0)), .006)
            e = m.pivot(f"wheel{i}", (x, 0, z + .42))
            part(m, "paint", lambda q: (box(q, (.55, 0, 0), (1.9, .1, .1)), box(q, (-.5, 0, -.08), (.3, .26, .26))), .01, e)
            part(m, "dark", lambda q: (box(q, (1.3, 0, -.45), (.015, .015, .9)), box(q, (1.3, 0, -.95), (.34, .34, .06))), 0, e)
            part(m, "glow", lambda q: box(q, (1.5, 0, .07), (.05, .05, .05)), 0, e)

    def salvage_crews(m):
        """A tug with two claws and a piece of somebody's hull between them."""
        part(m, "hull", lambda q: loft([(-1.8, 0, .05, .4, .3, .6), (-1.2, 0, .05, .6, .42, .6), (-.3, 0, .1, .5, .4, .6), (.1, 0, .2, .3, .2, .6)], q), plates=.4)

        def claw(q):
            for s in (-1, 1):
                box(q, (0, 0, 0), (.16, 1.1, .16), matrix=T((s * .86, .15, 0)) @ R(-s * .45, 4, "Z"))
                box(q, (0, 0, 0), (.13, .95, .13), matrix=T((s * .98, 1.05, 0)) @ R(s * .3, 4, "Z"))
                for z in (-.16, .16):
                    box(q, (0, 0, 0), (.07, .5, .07), matrix=T((s * .68, 1.6, z)) @ R(s * .8, 4, "Z"))
        part(m, "paint", claw, .015)
        part(m, "dark", lambda q: [tube(q, (s * 1.1, .6, -.13), [(0, .15), (.26, .15)], 16, axis="Z") for s in (-1, 1)], 0)
        part(m, "dark", lambda q: loft([(1.1, .05, 0, .3, .2, .6), (1.7, 0, .06, .42, .26, .6), (2.2, -.05, .1, .22, .12, .6)], q), plates=.3)
        part(m, "glow", lambda q: [box(q, (s * .52, 1.62, z), (.05, .05, .05)) for s in (-1, 1) for z in (-.16, .16)], 0)
        m.windows((.2,), (-1.0, 0), .05)
        m.detail(50, (-1.7, 0), .8)
        m.engine(.24, -1.8, .05, .2, .35)

    def bastions(m):
        """A fort: six walls around a heavy gun."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.55), [(0, .7), (.2, 1.15), (.9, 1.15), (1.1, .8)], 6, axis="Z"), .02, plates=.6)
        part(m, "hull", lambda q: around(q, 6, (1.62, 0, 0), (.16, 1.35, 1.15), tilt=R(.16, 4, "Y")), .03, plates=.45)
        part(m, "paint", lambda q: around(q, 6, (1.71, 0, .3), (.03, 1.0, .1), tilt=R(.16, 4, "Y")), 0)
        part(m, "dark", lambda q: around(q, 6, (1.32, 0, 0), (.5, .16, .16)), .01)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .06, .03), matrix=R(i * PI / 3, 4, "Z") @ T((1.7, -.55 + k * .11, -.2))) for i in range(6) for k in range(11) if m.rng.random() < .6], 0)
        m.turret(0, 0, .55, 1.5)
        m.turret(0, 0, -.55, 1.1, down=True)
        part(m, "glow", lambda q: ring(q, .86, .02, .02, 6, centre=(0, 0, .55)), 0)

    def common_voice(m):
        """An assembly in the round: seats for everyone and an open sky."""
        for k in range(6):
            r, z = .55 + k * .24, -.5 + k * .16
            part(m, "hull" if k % 2 else "stone", lambda q: ring(q, r, .12, .06, 60, .35, 2 * PI - .35, centre=(0, 0, z)), .005)
            part(m, "window", lambda q: [box(q, (math.cos(a) * r, math.sin(a) * r, z + .085), (.03, .03, .05)) for a in [.42 + i * .13 / (r * .8) for i in range(int(5.4 * r * .8 / .13))] if m.rng.random() < .55], 0)
        part(m, "dark", lambda q: tube(q, (0, 0, -1.2), [(0, .2), (.3, .8), (.62, 1.4), (.7, .5)], 48, axis="Z"), 0)
        part(m, "paint", lambda q: ring(q, 1.92, .03, .1, 72, .3, 2 * PI - .3, centre=(0, 0, .42)), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -.5), [(0, .1), (.5, .05), (1.5, .02)], 12, axis="Z"), 0)
        e = m.pivot("wheel", (0, 0, 1.15))
        part(m, "hull", lambda q: ring(q, 1.1, .04, .04, 64), 0, e)
        part(m, "paint", lambda q: around(q, 8, (1.1, 0, -.1), (.03, .28, .3)), .004, e)

    def strong_centre(m):
        """One tower above everything, with a crown that looks everywhere."""
        part(m, "hull", lambda q: tube(q, (0, 0, -2.0), [(0, .9), (.2, .95), (.35, .6), (1.2, .4), (2.8, .24), (3.0, .5), (3.2, .5), (3.35, .2), (4.3, .02)], 12, axis="Z"), .006, plates=.7)
        part(m, "paint", lambda q: around(q, 6, (.62, 0, -1.0), (.5, .06, 1.6), tilt=R(-.2, 4, "Y")), .01)
        part(m, "dark", lambda q: ring(q, 1.15, .06, .06, 48, centre=(0, 0, -1.75)), 0)
        part(m, "dark", lambda q: around(q, 6, (.9, 0, -1.8), (.5, .1, .08)), 0)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.03, .03, .05), matrix=R(i * PI / 6 + .26, 4, "Z") @ T(((.6 - .22 * (k / 18)) * .8, 0, -1.5 + k * .12))) for i in range(12) for k in range(18) if m.rng.random() < .55], 0)
        e = m.pivot("wheel", (0, 0, 1.1))
        part(m, "hull", lambda q: ring(q, .95, .05, .05, 48), .006, e)
        part(m, "dark", lambda q: around(q, 4, (.7, 0, 0), (.5, .05, .05)), 0, e)
        part(m, "glow", lambda q: around(q, 8, (1.02, 0, 0), (.03, .1, .06)), 0, e)

    def far_scouts(m):
        """All eyes: three dishes and long booms on a very small body."""
        part(m, "hull", lambda q: loft([(-.9, 0, 0, .2, .2, .5), (-.6, 0, 0, .32, .32, .5), (.5, 0, 0, .28, .28, .5), (.8, 0, 0, .14, .14, .5)], q), plates=.3)
        for i in range(3):
            q0 = R(i * 2 * PI / 3 + PI / 2, 4, "Y")
            part(m, "dark", lambda q: [box(q, (0, 0, 0), (1.5, .025, .025), matrix=q0 @ T((.95, y, 0))) for y in (-.05, .05)], 0)
            e = m.pivot(f"wheel{i}", (q0 @ T((1.7, 0, 0))).translation)

            def dish(q):
                tube(q, (0, 0, 0), [(0, .08), (.05, .3), (.16, .52), (.3, .66), (.32, .66), (.19, .5), (.08, .28), (.04, .06)], 32)
            part(m, "hull", dish, 0, e)
            part(m, "glow", lambda q: tube(q, (0, .42, 0), [(0, .03), (.05, .06), (.1, .02)], 10), 0, e)
            part(m, "dark", lambda q: around(q, 3, (.2, .28, 0), (.012, .5, .012), "Y", tilt=R(.6, 4, "Z")), 0, e)
        part(m, "dark", lambda q: tube(q, (0, .8, 0), [(0, .05), (1.8, .015)], 8), 0)
        part(m, "glow", lambda q: tube(q, (0, 2.6, 0), [(0, .02), (.06, .06), (.12, .02)], 10), 0)
        part(m, "paint", lambda q: ring(q, .34, .03, .1, 8, axis="Y"), .004)
        m.engine(0, -.9, 0, .14, .25)

    def war_couriers(m):
        """More engine than ship."""
        part(m, "hull", lambda q: loft([(-1.5, 0, 0, .2, .16, .6), (-.6, 0, 0, .3, .22, .6), (1.2, 0, 0, .16, .12, .6), (2.4, 0, 0, .02, .02, .6)], q), plates=.5)
        m.add(loft([(-1.8, .85, 0, .2, .2, .7), (-1.0, .85, 0, .27, .27, .7), (.3, .8, 0, .2, .2, .7), (.8, .78, 0, .05, .05, .7)]), "paint", .01, mirror=True)
        wing = bmesh.new()
        box(wing, (0, 0, 0), (.75, .8, .06), matrix=T((.5, -.8, 0)) @ R(-.25, 4, "Z"))
        m.add(wing, "hull", .01, mirror=True)
        fin = bmesh.new()
        box(fin, (0, 0, 0), (.05, .8, .5), matrix=T((.85, -1.3, .32)) @ R(.35, 4, "X"))
        m.add(fin, "dark", .006, mirror=True)
        m.windows((.05,), (.3, 1.5), .05)
        m.detail(40, (-1.4, 1.2), .6)
        m.engine(.85, -1.8, 0, .24, .5)
        m.engine(0, -1.5, 0, .15, .3)

    return (seed_fleets, deep_gardens, roaming_drills, core_taps, beacon_grid, lance_batteries, open_libraries, sealed_vaults, mass_yards, master_builders, salvage_crews, bastions, common_voice, strong_centre, far_scouts, war_couriers)
