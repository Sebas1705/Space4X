"""What regions ask for: one object for each demand, about four units wide. The moot is also the seat of a region, over its first world."""
import math

import bmesh
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def regions(b):
    box, loft, tube, ring = b.box, b.loft, b.tube, b.ring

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

    def moot(m):
        """A round hall open to the sky: rows of seats, a place to speak from and the flags of those who came."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.75), [(0, .12), (.10, .75), (.30, 1.55), (.42, 1.92), (.62, 1.98), (.62, 1.80), (.50, 1.72), (.32, 1.10), (.20, .62)], 72, axis="Z", cap=False), 0)
        for i in range(5):
            r = .74 + i * .235
            part(m, "stone" if i % 2 else "hull", lambda q: ring(q, r, .10, .035, 72, start=.35, end=2 * PI - .35, centre=(0, 0, -.50 + i * .105)), .006)

            def crowd(q):
                n = int(26 + i * 13)
                for k in range(n):
                    a = .42 + (2 * PI - .84) * k / n
                    if m.rng.random() < .72:
                        box(q, (0, 0, 0), (.022, .022, .05), matrix=R(a, 4, "Z") @ T((r, 0, -.43 + i * .105)))
            part(m, "window", crowd, 0)
        part(m, "dark", lambda q: tube(q, (0, 0, -.60), [(0, .60), (.06, .60)], 48, axis="Z"), 0)
        part(m, "hull", lambda q: tube(q, (0, 0, -.54), [(0, .24), (.10, .21), (.12, .10), (.34, .07), (.36, .13), (.40, .13)], 24, axis="Z"), 0)
        part(m, "glow", lambda q: ring(q, .40, .015, .012, 48, centre=(0, 0, -.53)), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -.14), [(0, .045), (.05, .07), (.12, .01)], 16, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 12, (1.90, 0, .18), (.05, .05, 1.0), start=PI / 12), .006)
        part(m, "paint", lambda q: around(q, 12, (1.90, .20, .42), (.018, .34, .46), start=PI / 12), 0)
        part(m, "window", lambda q: around(q, 12, (1.90, 0, .71), (.07, .07, .05), start=PI / 12), 0)
        halo = m.pivot("wheel", (0, 0, .95))
        part(m, "dark", lambda q: ring(q, 1.05, .045, .03, 72), .004, halo)
        part(m, "glow", lambda q: ring(q, 1.05, .012, .034, 72), 0, halo)
        part(m, "hull", lambda q: around(q, 6, (1.05, 0, 0), (.20, .16, .10)), .01, halo)
        part(m, "dark", lambda q: around(q, 3, (1.42, 0, .38), (.045, .045, 1.35), start=.3, tilt=R(-.58, 4, "Y")), .005)
        part(m, "hull", lambda q: tube(q, (0, 0, -1.75), [(0, .05), (.16, .22), (.60, .16), (.95, .34), (1.05, .60)], 24, axis="Z"), 0)
        part(m, "paint", lambda q: ring(q, 1.99, .015, .05, 96, centre=(0, 0, -.22)), 0)
        part(m, "window", lambda q: around(q, 72, (1.97, 0, -.33), (.03, .06, .03), only=lambda i: m.rng.random() < .75), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -1.85), [(0, .07), (.10, .12)], 16, axis="Z"), 0)

    def scaffold(m):
        """A tower that stopped halfway, and the crane that waits for ore."""
        part(m, "stone", lambda q: tube(q, (0, 0, -1.7), [(0, 1.2), (.15, 1.9), (.30, 1.85), (.32, 1.6)], 9, axis="Z"), .02)
        for x, y, h, w in ((-.55, .35, 1.9, .62), (.35, .55, 1.25, .55), (.05, -.6, .8, .7)):
            part(m, "hull", lambda q: box(q, (x, y, -1.4 + h / 2), (w, w, h)), .02, plates=.5)
            part(m, "window", lambda q: [box(q, (x + s * (w / 2 + .004), y + (k - 1) * .16, -1.25 + j * .16), (.012, .07, .05)) for s in (-1, 1) for k in range(3) for j in range(int(h / .16) - 1) if m.rng.random() < .55], 0)
            part(m, "paint", lambda q: box(q, (x, y, -1.4 + h + .02), (w * .9, w * .9, .035)), .004)

        def frame(q, x, y, base, w, n):
            for sx in (-1, 1):
                for sy in (-1, 1):
                    box(q, (x + sx * w / 2, y + sy * w / 2, base + n * .13), (.035, .035, n * .26))
            for k in range(n + 1):
                for s in (-1, 1):
                    box(q, (x + s * w / 2, y, base + k * .26), (.025, w, .025))
                    box(q, (x, y + s * w / 2, base + k * .26), (w, .025, .025))
                    if k < n:
                        box(q, (0, 0, 0), (.018, w * 1.12, .018), matrix=T((x + s * w / 2, y, base + k * .26 + .13)) @ R(s * .47, 4, "X"))
        part(m, "dark", lambda q: [frame(q, -.55, .35, .5, .62, 4), frame(q, .35, .55, -.15, .55, 5), frame(q, .05, -.6, -.6, .7, 3), frame(q, 1.05, -.35, -1.4, .30, 12)], 0)
        crane = m.pivot("dish", (1.05, -.35, 1.78))
        part(m, "paint", lambda q: [box(q, (0, 0, .10), (.34, .34, .22)), box(q, (-1.05, 0, .30), (2.6, .07, .07)), box(q, (-1.05, 0, .48), (2.6, .04, .04)), box(q, (.55, 0, .30), (1.0, .09, .09))] + [box(q, (0, 0, 0), (.03, .03, .24), matrix=T((-2.2 + k * .22, 0, .39)) @ R(.55 if k % 2 else -.55, 4, "Y")) for k in range(11)], .004, crane)
        part(m, "dark", lambda q: [box(q, (.85, 0, .12), (.36, .30, .34)), box(q, (-1.75, 0, -.28), (.014, .014, 1.1)), box(q, (0, 0, .42), (.05, .05, .5))], .006, crane)
        part(m, "stone", lambda q: box(q, (-1.75, 0, -.92), (.42, .24, .20)), .01, crane)
        part(m, "glow", lambda q: [box(q, (-2.33, 0, .30), (.05, .08, .08)), box(q, (0, 0, .70), (.06, .06, .06))], 0, crane)

    def watch(m):
        """A small world inside a ring of eyes: nothing passes without being seen."""
        ball = bmesh.new()
        bmesh.ops.create_icosphere(ball, subdivisions=4, radius=.95)
        for v in ball.verts:
            n = math.sin(v.co.x * 5) * math.sin(v.co.y * 6 + 1) * math.sin(v.co.z * 5 + 2)
            v.co += v.normal * (.035 * n + m.rng.uniform(-.008, .008))
        m.add(ball, "stone", 0)

        def towns(q):
            for _ in range(130):
                a, z = m.rng.uniform(0, 2 * PI), m.rng.uniform(-.6, .7)
                if math.sin(a * 3) * math.cos(z * 4) > .1:
                    box(q, (0, 0, 0), (.02, .035, .02), matrix=R(a, 4, "Z") @ R(-math.asin(z), 4, "Y") @ T((.965, 0, 0)))
        part(m, "window", towns, 0)
        for k, (r, tilt) in enumerate(((1.55, .42), (1.80, -.30))):
            e = m.pivot(f"wheel{k}", (0, 0, 0))
            q0 = R(tilt, 4, "X")

            def turned(draw):
                def inner(q):
                    draw(q)
                    bmesh.ops.transform(q, matrix=q0, verts=q.verts)
                return inner
            part(m, "dark", turned(lambda q: ring(q, r, .035, .025, 96)), .003, e)
            part(m, "hull", turned(lambda q: around(q, 4, (r, 0, 0), (.24, .42, .16))), .02, e)
            part(m, "paint", turned(lambda q: around(q, 4, (r + .125, 0, 0), (.012, .34, .10))), 0, e)
            part(m, "glow", turned(lambda q: around(q, 4, (r + .13, 0, .11), (.05, .05, .06))), 0, e)
            part(m, "dark", turned(lambda q: around(q, 4, (r + .22, 0, -.03), (.34, .035, .035), start=.05)), 0, e)
        for s in (-1, 1):
            part(m, "hull", lambda q: tube(q, (0, 0, s * .93), [(0, .22), (s * .16, .16), (s * .40, .06), (s * .75, .02)], 16, axis="Z"), 0)
            part(m, "glow", lambda q: tube(q, (0, 0, s * 1.66), [(0, .02), (s * .04, .045), (s * .09, .01)], 12, axis="Z"), 0)

    def scales(m):
        """What leaves the region against what stays."""
        part(m, "hull", lambda q: tube(q, (0, 0, -1.7), [(0, 1.0), (.10, 1.05), (.16, .55), (.30, .22), (2.7, .11), (2.8, .20), (2.95, .20), (3.1, .04)], 24, axis="Z"), 0)
        part(m, "paint", lambda q: ring(q, 1.04, .02, .03, 64, centre=(0, 0, -1.60)), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, 1.44), [(0, .05), (.10, .09), (.22, .01)], 16, axis="Z"), 0)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .05, .05), matrix=R(k * PI / 2 + .4, 4, "Z") @ T((.165, 0, -1.2 + j * .22))) for j in range(9) for k in range(4) if m.rng.random() < .6], 0)
        beam = m.pivot("dish", (0, 0, 1.08))
        tilt = R(.20, 4, "Y")
        part(m, "hull", lambda q: [box(q, (0, 0, 0), (3.5, .12, .10), matrix=tilt), box(q, (0, 0, 0), (.5, .22, .2), matrix=tilt)], .015, beam)
        part(m, "dark", lambda q: [box(q, (0, 0, 0), (3.1, .05, .05), matrix=tilt @ T((0, 0, .13)))] + [box(q, (0, 0, 0), (.03, .04, .14), matrix=tilt @ T((-1.5 + k * .3, 0, .08))) for k in range(11)], 0, beam)
        for s in (-1, 1):
            end = tilt @ T((s * 1.68, 0, 0))
            x, z = end.translation.x, end.translation.z
            part(m, "dark", lambda q: [box(q, (0, 0, 0), (.014, .014, 1.2), matrix=T((x + math.cos(a) * .30, math.sin(a) * .30, z - .58)) @ R(a, 4, "Z") @ R(-.52, 4, "Y")) for a in (0, PI / 2, PI, 3 * PI / 2)], 0, beam)
            part(m, "hull", lambda q: tube(q, (x, 0, z - 1.16), [(0, .30), (.05, .66), (.11, .68), (.11, .62), (.06, .58)], 40, axis="Z", cap=False), 0, beam)
            part(m, "dark", lambda q: tube(q, (x, 0, z - 1.12), [(0, .58), (.03, .58)], 40, axis="Z"), 0, beam)

            def load(q, wanted):
                for j in range(4 if s > 0 else 1):
                    for i in range(3 - j // 2):
                        for k in range(2):
                            if (i + j + k) % 3 == wanted:
                                box(q, (x - .28 + i * .27 + j * .04, (k - .5) * .30, z - .99 + j * .19), (.24, .27, .17))
            for n, material in enumerate(("paint", "hull", "stone")):
                part(m, material, lambda q: load(q, n), .012, beam)

    return (moot, scaffold, watch, scales)
