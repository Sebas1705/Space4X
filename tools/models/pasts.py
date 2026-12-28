"""Where a people comes from: one great old thing for each past, about four units wide. It goes round the capital and is the look of its story."""
import math

import bmesh
import bpy
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def pasts(b):
    box, tube, ring = b.box, b.tube, b.ring

    def part(m, material, draw, bevel=.008, parent=None, plates=0.0):
        bm = bmesh.new()
        draw(bm)
        if plates:
            m.armour(bm, .014, 1, plates)
        return m.add(bm, material, bevel, parent=parent)

    def put(bm, at, size, turn=0.0, lean=0.0, taper=1.0):
        box(bm, (0, 0, 0), size, matrix=T(at) @ R(turn, 4, "Z") @ R(lean, 4, "Y"), taper=taper)

    def moved(bm, matrix, draw):
        inner = bmesh.new()
        draw(inner)
        bmesh.ops.transform(inner, matrix=matrix, verts=inner.verts)
        mesh = bpy.data.meshes.new("inner")
        inner.to_mesh(mesh)
        inner.free()
        bm.from_mesh(mesh)
        bpy.data.meshes.remove(mesh)

    def past_hearth(m):
        """A house that has been added to for a thousand years, always upwards, with a fire at the bottom and washing on the lines."""
        floors, z, r = [], -1.35, 1.25
        for i in range(11):
            h = m.rng.uniform(.20, .30)
            floors.append((z, h, r, m.rng.uniform(-.10, .10), m.rng.uniform(-.10, .10), m.rng.uniform(0, 1)))
            z, r = z + h + .05, r * m.rng.uniform(.84, .95)
        part(m, "hull", lambda q: [moved(q, T((x, y, z)) @ R(a, 4, "Z"), lambda p: tube(p, (0, 0, 0), [(0, r), (h * .92, r * .97), (h, r * .90)], 7 + i % 3, axis="Z")) for i, (z, h, r, x, y, a) in enumerate(floors)], .015, plates=.3)
        part(m, "paint", lambda q: [moved(q, T((x, y, z + h)) @ R(a, 4, "Z"), lambda p: tube(p, (0, 0, 0), [(0, r * 1.14), (.03, r * 1.12), (.09, r * .80)], 7 + i % 3, axis="Z")) for i, (z, h, r, x, y, a) in enumerate(floors)], .006)

        def panes(q):
            for i, (z, h, r, x, y, a) in enumerate(floors):
                n = int(r * 44)
                for k in range(n):
                    if m.rng.random() < .62:
                        c = a + 2 * PI * k / n
                        sides = 7 + i % 3
                        part_angle = ((c - a) % (2 * PI / sides)) - PI / sides
                        d = r * .985 * math.cos(PI / sides) / math.cos(part_angle) + .006
                        put(q, (x + math.cos(c) * d, y + math.sin(c) * d, z + h * .45), (.02, .045, .075), c - part_angle)
        part(m, "window", panes, 0)
        # Rooms that did not fit any more, each held up by a prayer and two beams.
        for i in range(16):
            f = floors[m.rng.randrange(1, 9)]
            a, s = m.rng.uniform(0, 2 * PI), m.rng.uniform(.16, .30)
            d = f[2] + s * .55
            at = (f[3] + math.cos(a) * d, f[4] + math.sin(a) * d, f[0] + f[1] * .5)
            part(m, "hull", lambda q: put(q, at, (s * 1.3, s, s * .8), a), .012)
            part(m, "paint", lambda q: put(q, (at[0], at[1], at[2] + s * .46), (s * 1.5, s * 1.2, s * .16), a, taper=.6), .004)
            part(m, "window", lambda q: put(q, (at[0] + math.cos(a) * s * .66, at[1] + math.sin(a) * s * .66, at[2]), (.012, s * .5, s * .32), a), 0)
            part(m, "dark", lambda q: put(q, (at[0] - math.cos(a) * s * .2, at[1] - math.sin(a) * s * .2, at[2] - s * .62), (s * 1.0, .03, .03), a, .8), 0)
        top = floors[-1]
        part(m, "dark", lambda q: [put(q, (top[3] + dx, top[4] + dy, z + h / 2), (.07, .07, h)) for dx, dy, h in ((-.12, .05, .45), (.10, .12, .62), (.06, -.14, .36))], .008)
        part(m, "ember", lambda q: [put(q, (top[3] + dx, top[4] + dy, z + h + .02), (.05, .05, .04)) for dx, dy, h in ((-.12, .05, .45), (.10, .12, .62), (.06, -.14, .36))], 0)
        part(m, "stone", lambda q: tube(q, (0, 0, -2.05), [(0, .10), (.16, .55), (.38, 1.05), (.62, 1.45), (.72, 1.40)], 14, axis="Z"), .02)
        part(m, "ember", lambda q: tube(q, (0, 0, -1.52), [(0, 1.34), (.10, 1.30)], 40, axis="Z", cap=False), 0)
        lines = m.pivot("wheel", (0, 0, -.55))
        part(m, "dark", lambda q: ring(q, 1.85, .012, .012, 96), 0, lines)
        part(m, "hull", lambda q: [put(q, (math.cos(a) * 1.85, math.sin(a) * 1.85, -.08), (.012, .12, .14), a) for a in [2 * PI * i / 44 for i in range(44)] if m.rng.random() < .7], 0, lines)
        part(m, "glow", lambda q: [put(q, (math.cos(a) * 1.85, math.sin(a) * 1.85, .03), (.035, .035, .05), a) for a in [2 * PI * i / 11 for i in range(11)]], 0, lines)

    def past_cradles(m):
        """Two cradles that rock each other, and the thread between them."""
        for s in (-1, 1):
            side = m.pivot(f"wheel{s}", (s * 1.12, 0, 0))
            part(m, "hull", lambda q: [ring(q, .82, .13, .10, 60, centre=(0, 0, z), start=.35, end=2 * PI - .35) for z in (-.34, .34)], .012, side, .3)
            part(m, "paint", lambda q: [ring(q, .90, .012, .13, 60, centre=(0, 0, z), start=.35, end=2 * PI - .35) for z in (-.34, .34)], 0, side)
            part(m, "dark", lambda q: [put(q, (math.cos(a) * .82, math.sin(a) * .82, 0), (.05, .05, .66), a) for a in [.4 + (2 * PI - .8) * i / 17 for i in range(18)]], .006, side)
            part(m, "window", lambda q: [put(q, (math.cos(a) * .895, math.sin(a) * .895, z + dz), (.02, .03, .03), a) for a in [.4 + (2 * PI - .8) * i / 70 for i in range(71)] for z in (-.34, .34) for dz in (-.03, .03) if m.rng.random() < .5], 0, side)
            world = bmesh.new()
            bmesh.ops.create_icosphere(world, subdivisions=4, radius=.50)
            for v in world.verts:
                v.co *= 1 + .035 * math.sin(v.co.x * 9 + s) * math.sin(v.co.y * 11) * math.sin(v.co.z * 8 + s)
            bmesh.ops.transform(world, matrix=T((s * 1.12, 0, 0)), verts=world.verts)
            m.add(world, "stone" if s < 0 else "leaf", 0)
            part(m, "glow", lambda q: moved(q, T((s * 1.12, 0, 0)), lambda p: ring(p, .56, .008, .012, 80)), 0)
            part(m, "hull", lambda q: [tube(q, (s * 1.12, 0, k * .62), [(0, .16), (k * .12, .20), (k * .36, .07), (k * .70, .02)], 14, axis="Z") for k in (-1, 1)], .006)
            part(m, "dark", lambda q: [put(q, (s * 1.12, k * .30, 0), (.05, .05, 1.36), 0) for k in (-1, 1)] + [put(q, (s * 1.12, 0, k * .66), (.10, .66, .05)) for k in (-1, 1)], .008)
            part(m, "glow", lambda q: [tube(q, (s * 1.12, 0, k * 1.32), [(0, .045), (k * .07, .01)], 12, axis="Z") for k in (-1, 1)], 0)
        n = 26
        part(m, "glow", lambda q: [put(q, (-.62 + 1.24 * i / n, 0, -.16 * math.sin(PI * i / n)), (1.24 / n * 1.1, .018, .018), 0, .4 * math.cos(PI * i / n) * .4) for i in range(n + 1)], 0)
        part(m, "paint", lambda q: [put(q, (-.62 + 1.24 * i / 8, 0, -.16 * math.sin(PI * i / 8) - .07), (.05, .008, .09), taper=.2) for i in range(1, 8)], 0)
        bell = m.pivot("dish", (0, 0, .62))
        part(m, "hull", lambda q: ring(q, .30, .02, .03, 48), .004, bell)
        part(m, "glow", lambda q: [put(q, (math.cos(a) * .30, math.sin(a) * .30, 0), (.05, .02, .05), a) for a in [PI * i / 6 for i in range(12)]], 0, bell)
        part(m, "dark", lambda q: put(q, (0, 0, .62), (2.3, .04, .04)), .006)

    def past_convoy(m):
        """What came all the way: a string of old hulls still tied together, and nobody has ever unpacked it all."""
        part(m, "dark", lambda q: tube(q, (0, 0, -.9), [(0, .10), (.2, .22), (1.6, .22), (1.8, .10)], 10, axis="Z"), .01)
        part(m, "glow", lambda q: [tube(q, (0, 0, z), [(0, .232), (.03, .232)], 20, axis="Z", cap=False) for z in (-.55, 0, .52)], 0)
        wheel = m.pivot("wheel", (0, 0, 0))
        n = 9
        for i in range(n):
            a, up = 2 * PI * i / n, m.rng.uniform(-.28, .28)
            long, wide = m.rng.uniform(.75, 1.05), m.rng.uniform(.24, .33)
            place = R(a, 4, "Z") @ T((1.62, 0, up)) @ R(m.rng.uniform(-.12, .12), 4, "Z") @ R(m.rng.uniform(-.10, .10), 4, "X")
            part(m, "hull", lambda q: moved(q, place, lambda p: [tube(p, (0, -long / 2, 0), [(0, wide * .55), (.10, wide), (long * .72, wide), (long * .90, wide * .7), (long, wide * .25)], 8, axis="Y")]), .012, wheel, .45)
            part(m, "paint", lambda q: moved(q, place, lambda p: [tube(p, (0, -long * .05 + d, 0), [(0, wide * 1.03), (.05, wide * 1.03)], 8, axis="Y", cap=False) for d in (0, .12)]), 0, wheel)
            part(m, "dark", lambda q: moved(q, place, lambda p: [tube(p, (x, -long / 2 - .10, z), [(0, .075), (.14, .05)], 10, axis="Y") for x in (-.10, .10) for z in (-.08, .08)]), 0, wheel)
            part(m, "ember" if i % 3 == 0 else "glow", lambda q: moved(q, place, lambda p: [tube(p, (x, -long / 2 - .105, z), [(0, .055), (.02, .055)], 10, axis="Y") for x in (-.10, .10) for z in (-.08, .08)]), 0, wheel)
            part(m, "window", lambda q: moved(q, place, lambda p: [box(p, (sx * wide * .925, -long * .3 + k * .06, z), (.02, .03, .025)) for sx in (-1, 1) for k in range(int(long * .9 / .06)) for z in (-.05, .03) if m.rng.random() < .55]), 0, wheel)
            # Everything that would not go inside.
            for k in range(m.rng.randrange(5, 10)):
                c = m.rng.uniform(.07, .15)
                at = (m.rng.uniform(-.13, .13), m.rng.uniform(-long * .32, long * .28), wide + c * .4 + (.12 if k > 5 else 0))
                part(m, m.rng.choice(("paint", "stone", "hull", "leaf", "dark")), lambda q: moved(q, place, lambda p: put(p, at, (c, c * m.rng.uniform(.8, 1.6), c), m.rng.uniform(-.5, .5))), .008, wheel)
            part(m, "dark", lambda q: moved(q, R(a, 4, "Z"), lambda p: [put(p, (.80, 0, up * .5 + dz), (1.30, .02, .02), 0, -up * .55) for dz in (-.03, .05)]), 0, wheel)
            b0, b1 = a + .30, a + 2 * PI / n - .30
            part(m, "dark", lambda q: [put(q, (math.cos(c) * 1.60, math.sin(c) * 1.60, up * .3 - .06), (.02, .10, .02), c) for c in [b0 + (b1 - b0) * j / 5 for j in range(6)]], 0, wheel)
        part(m, "hull", lambda q: ring(q, .52, .05, .08, 60, centre=(0, 0, .15)), .008, plates=.3)
        part(m, "window", lambda q: [put(q, (math.cos(a) * .575, math.sin(a) * .575, .15), (.02, .03, .05), a) for a in [2 * PI * i / 40 for i in range(40)] if m.rng.random() < .7], 0)
        part(m, "dark", lambda q: put(q, (0, 0, 1.25), (.03, .03, .75)), 0)
        part(m, "paint", lambda q: [put(q, (.16, 0, 1.52 - k * .16), (.30, .012, .10)) for k in range(2)], 0)

    def past_ember(m):
        """A ring that broke nine thousand years ago. One half is stone and dust, the other has been built again, and it is warm."""
        pieces = [(i, 2 * PI * i / 22) for i in range(22)]
        old = [a for i, a in pieces if 5 <= i <= 19 and i not in (9, 14, 15)]
        part(m, "stone", lambda q: [put(q, (math.cos(a) * 1.62, math.sin(a) * 1.62, m.rng.uniform(-.05, .05)), (m.rng.uniform(.30, .44), .43, m.rng.uniform(.34, .52)), a + m.rng.uniform(-.09, .09), m.rng.uniform(-.09, .09), m.rng.uniform(.75, 1)) for a in old], .03)
        part(m, "ember", lambda q: [put(q, (math.cos(a) * 1.60, math.sin(a) * 1.60, 0), (.10, .47, .05), a) for a in old[:-1]], 0)
        part(m, "stone", lambda q: [put(q, (math.cos(a) * 1.62, math.sin(a) * 1.62, z), (.12, .12, h), a, m.rng.uniform(-.2, .2), .6) for a, z, h in ((old[2], .48, .75), (old[5], .40, .45), (old[8], -.45, .6), (old[10], .52, .9))], .015)
        half = PI * .235
        part(m, "hull", lambda q: ring(q, 1.62, .20, .20, 40, start=-half + .10, end=half + .10), .012, plates=.45)
        part(m, "paint", lambda q: [ring(q, 1.62, .215, .02, 40, start=-half + .10, end=half + .10, centre=(0, 0, z)) for z in (-.13, .13)], 0)
        part(m, "window", lambda q: [put(q, (math.cos(a) * r, math.sin(a) * r, z), (.02, .03, .03), a) for a in [-half + .13 + (2 * half - .06) * k / 40 for k in range(41)] for z in (-.05, .03) for r in (1.835, 1.405) if m.rng.random() < .6], 0)
        part(m, "dark", lambda q: [put(q, (math.cos(a) * 1.62, math.sin(a) * 1.62, 0), (.75, .05, .05), a) for a in (half + .14, -half + .06)] + [put(q, (math.cos(a) * 1.85, math.sin(a) * 1.85, .25), (.04, .04, .8), a, .3) for a in (half + .14, -half + .06)], .006)
        part(m, "glow", lambda q: [put(q, (math.cos(a) * 1.97, math.sin(a) * 1.97, .64), (.05, .05, .05), a) for a in (half + .14, -half + .06)], 0)
        core = bmesh.new()
        bmesh.ops.create_icosphere(core, subdivisions=1, radius=.42)
        for v in core.verts:
            v.co *= m.rng.uniform(.8, 1.15)
        m.add(core, "stone", .03)
        part(m, "ember", lambda q: [moved(q, R(t, 4, x), lambda p: ring(p, .43, .015, .03, 40)) for t, x in ((0, "Z"), (1.1, "X"), (1.0, "Y"))], 0)
        dust = m.pivot("wheel", (0, 0, 0))
        part(m, "stone", lambda q: [put(q, (math.cos(a) * d, math.sin(a) * d, z), (s, s * 1.3, s * .8), m.rng.uniform(0, 3), m.rng.uniform(0, 3), .7) for a, d, z, s in [(m.rng.uniform(0, 2 * PI), m.rng.uniform(.75, 1.25), m.rng.uniform(-.25, .25), m.rng.uniform(.03, .11)) for _ in range(46)]], .006, dust)
        part(m, "ember", lambda q: [put(q, (math.cos(a) * d, math.sin(a) * d, z), (.025, .025, .025), a) for a, d, z in [(m.rng.uniform(0, 2 * PI), m.rng.uniform(.65, 1.3), m.rng.uniform(-.3, .3)) for _ in range(26)]], 0, dust)

    def past_closed(m):
        """The largest of the guns. It is older than anybody, it points at the ground, and birds that nobody has seen nest in it."""
        part(m, "basalt", lambda q: tube(q, (0, 0, -.35), [(0, .70), (.10, 1.05), (.55, 1.05), (.72, .80), (.80, .40)], 9, axis="Z"), .02, plates=.4)
        part(m, "dark", lambda q: [tube(q, (math.cos(a) * .30, math.sin(a) * .30, -.30), [(0, .20), (-.55, .19), (-.58, .24), (-.72, .24), (-.75, .16), (-1.75, .13), (-1.78, .19), (-1.98, .19), (-1.99, .10), (-1.80, .09)], 16, axis="Z", cap=False) for a in (PI / 2, PI / 2 + 2 * PI / 3, PI / 2 + 4 * PI / 3)], .004)
        part(m, "ember", lambda q: [tube(q, (math.cos(a) * .30, math.sin(a) * .30, -2.12), [(0, .085), (.02, .085)], 14, axis="Z") for a in (PI / 2, PI / 2 + 2 * PI / 3, PI / 2 + 4 * PI / 3)], 0)
        part(m, "hull", lambda q: [tube(q, (0, 0, z), [(0, .56), (.02, .60), (.10, .60), (.12, .56)], 24, axis="Z", cap=False) for z in (-.80, -1.40)], .006)
        for i in range(3):
            a = 2 * PI * i / 3 + PI / 6
            part(m, "basalt", lambda q: moved(q, R(a, 4, "Z"), lambda p: [put(p, (1.38, 0, .02), (.80, .30, .22), taper=.8), put(p, (1.80, 0, .05), (.22, .56, .60), 0, .15)]), .02, plates=.3)
            part(m, "hull", lambda q: moved(q, R(a, 4, "Z"), lambda p: [put(p, (1.93, 0, .05), (.03, .42, .44), 0, .15)] + [put(p, (1.38, s * .20, .02), (.62, .05, .08)) for s in (-1, 1)]), .006)
            part(m, "ember", lambda q: moved(q, R(a, 4, "Z"), lambda p: put(p, (1.955, 0, .05), (.02, .26, .05), 0, .15)), 0)
            # The nests, and who lives there.
            for k in range(4):
                x, y, z = m.rng.uniform(.75, 1.75), m.rng.uniform(-.10, .10), .16
                part(m, "leaf", lambda q: moved(q, R(a, 4, "Z"), lambda p: [tube(p, (x, y, z), [(0, .05), (.03, .10), (.07, .12), (.05, .08)], 9, axis="Z", cap=False)] + [put(p, (x + math.cos(c) * .10, y + math.sin(c) * .10, z + .05), (.13, .008, .008), c + 1.3, .2) for c in [j * .7 for j in range(9)]]), 0)
                part(m, "window", lambda q: moved(q, R(a, 4, "Z"), lambda p: [put(p, (x + dx, y, z + .06), (.035, .028, .035)) for dx in (-.03, .025)]), 0)
        part(m, "window", lambda q: [put(q, (math.cos(a) * 1.02, math.sin(a) * 1.02, z), (.03, .035, .03), a) for a in [2 * PI * k / 54 for k in range(54)] for z in (-.12, .02) if m.rng.random() < .35], 0)
        part(m, "paint", lambda q: ring(q, 1.04, .02, .05, 54, centre=(0, 0, .14)), 0)
        eye = m.pivot("dish", (0, 0, .50))
        part(m, "dark", lambda q: [tube(q, (0, 0, -.05), [(0, .42), (.10, .46), (.22, .34)], 20, axis="Z"), box(q, (0, .22, .30), (.30, .62, .22)), box(q, (0, -.18, .40), (.08, .50, .06))], .012, eye)
        part(m, "ember", lambda q: tube(q, (0, .54, .30), [(0, .085), (.03, .085)], 20, axis="Y"), 0, eye)
        part(m, "hull", lambda q: [box(q, (s * .20, .10, .30), (.04, .44, .30)) for s in (-1, 1)], .01, eye)
        part(m, "dark", lambda q: box(q, (0, -.36, .75), (.025, .025, .70)), 0, eye)
        part(m, "glow", lambda q: box(q, (0, -.36, 1.12), (.05, .05, .05)), 0, eye)

    return (past_hearth, past_cradles, past_convoy, past_ember, past_closed)
