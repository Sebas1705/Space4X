"""How the galaxy is won: the anchors that hold a Threshold in its place, and the crown of whoever holds most of the stars."""
import math

import bmesh
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def ends(b):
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

    def anchor(m):
        """A spindle longer than a city, with three arms that pull at a thread nobody can see the end of."""
        part(m, "hull", lambda q: tube(q, (0, 0, -2.5), [(0, .03), (.35, .13), (.95, .24), (1.25, .46), (1.55, .58), (2.05, .60), (2.35, .44), (2.7, .30), (3.6, .22), (4.3, .16)], 40, axis="Z"), 0, plates=.35)
        part(m, "dark", lambda q: [ring(q, r, .035, .05, 64, centre=(0, 0, z)) for r, z in ((.47, -1.25), (.61, -.94), (.61, -.46), (.31, .20), (.23, 1.10))] + [around(q, 12, (.60, 0, -.70), (.07, .06, .36))], .006)
        part(m, "paint", lambda q: [ring(q, .615, .012, .06, 64, centre=(0, 0, -.70)), ring(q, .235, .012, .10, 40, centre=(0, 0, .80))], 0)
        part(m, "window", lambda q: [around(q, 30, (.595 - .02 * abs(j - 1.5), 0, -.90 + j * .13), (.02, .022, .045), only=lambda k: m.rng.random() < .62) for j in range(4)] + [around(q, 14, (.255 - .012 * j, 0, .30 + j * .12), (.02, .02, .05), only=lambda k: m.rng.random() < .5) for j in range(9)], 0)
        for i in range(3):  # the arms, open towards the ring like a hand that has let go
            a = 2 * PI * i / 3
            turn = R(a, 4, "Z")
            joints = ((.50, -.15, .95, .62), (1.02, .62, 1.05, .12), (1.24, 1.55, .95, -.22))
            part(m, "hull", lambda q: [box(q, (0, 0, 0), (.20 - .04 * k, .30 - .07 * k, l), matrix=turn @ T((x, 0, z)) @ R(t, 4, "Y")) for k, (x, z, l, t) in enumerate(joints)], .03, plates=.3)
            part(m, "dark", lambda q: [box(q, (0, 0, 0), (.24, .40, .24), matrix=turn @ T((x, 0, z)) @ R(PI / 4, 4, "Y")) for x, z in ((.80, .22), (1.16, 1.10))], .03)
            part(m, "paint", lambda q: box(q, (0, 0, 0), (.03, .20, .55), matrix=turn @ T((1.145, 0, .60)) @ R(.12, 4, "Y")), .004)
            part(m, "glow", lambda q: [box(q, (0, 0, 0), (.05, .11, .50), matrix=turn @ T((1.13, 0, 1.62)) @ R(-.22, 4, "Y")), box(q, (0, 0, 0), (.07, .07, .16), matrix=turn @ T((1.10, 0, 2.10)))], .01)
            part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .03, .05), matrix=turn @ T((.985 + .013 * k, s * .10, .28 + .11 * k)) @ R(.12, 4, "Y")) for k in range(7) for s in (-1, 1)], 0)
        core = m.pivot("wheel0", (0, 0, 2.02))
        part(m, "glow", lambda q: [box(q, (0, 0, 0), (.24, .24, .24), matrix=R(PI / 4, 4, "X") @ R(.6155, 4, "Y")), ring(q, .40, .012, .020, 64)], 0, core)
        part(m, "dark", lambda q: around(q, 8, (.40, 0, 0), (.06, .10, .09)), .01, core)
        band = m.pivot("wheel1", (0, 0, -.10))
        part(m, "hull", lambda q: [ring(q, .80, .045, .07, 96), around(q, 16, (.80, 0, 0), (.12, .16, .13))], .012, band)
        part(m, "paint", lambda q: ring(q, .851, .010, .035, 96), 0, band)
        part(m, "window", lambda q: around(q, 48, (.862, 0, .0), (.012, .028, .045), only=lambda k: m.rng.random() < .7), 0, band)
        part(m, "glow", lambda q: tube(q, (0, 0, -2.62), [(0, .02), (.10, .09), (.16, .10)], 20, axis="Z"), 0)

    def crown(m):
        """Not a thing that anybody wears: nine blades that hang around a star, with a light at the tip of each."""
        whole = m.pivot("wheel0", (0, 0, 0))
        part(m, "stone", lambda q: [ring(q, 1.30, .07, .16, 128, centre=(0, 0, -.55)), ring(q, 1.335, .02, .05, 128, centre=(0, 0, -.42))], .012, whole)
        part(m, "window", lambda q: [ring(q, 1.375, .008, .022, 128, centre=(0, 0, -.55)), ring(q, 1.225, .008, .022, 128, centre=(0, 0, -.55))], 0, whole)

        def blades(q):
            for i in range(9):
                a, tall = 2 * PI * i / 9, 1.25 if i % 3 == 0 else .82
                for k in range(8):
                    t = k / 8
                    w = .34 * (1 - t) ** .8 + .015
                    box(q, (0, 0, 0), (.07 * (1 - .6 * t), w, tall / 8 * 1.04), matrix=R(a, 4, "Z") @ T((1.30 + .16 * t * t, 0, -.40 + tall * (t + 1 / 16))) @ R(.26 * t, 4, "Y"))
        part(m, "hull", blades, .010, whole)
        part(m, "window", lambda q: [box(q, (0, 0, 0), (.012, .03, (1.25 if i % 3 == 0 else .82) * .55), matrix=R(2 * PI * i / 9, 4, "Z") @ T((1.375, 0, -.05 + (.10 if i % 3 == 0 else 0))) @ R(.07, 4, "Y")) for i in range(9)], 0, whole)
        part(m, "crystal", lambda q: [box(q, (0, 0, 0), (s, s, s), matrix=R(2 * PI * i / 9, 4, "Z") @ T((1.48, 0, -.28 + (1.25 if i % 3 == 0 else .82))) @ R(PI / 4, 4, "X") @ R(.6155, 4, "Y")) for i in range(9) for s in ((.17 if i % 3 == 0 else .10),)], 0, whole)
        inner = m.pivot("wheel1", (0, 0, -.55))
        part(m, "dark", lambda q: [ring(q, .98, .025, .03, 96), around(q, 27, (.98, 0, 0), (.07, .035, .07))], .004, inner)
        part(m, "window", lambda q: around(q, 27, (1.02, 0, 0), (.012, .02, .05)), 0, inner)

    return (anchor, crown)
