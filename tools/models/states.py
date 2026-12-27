"""Where an empire is ruled from: one seat for each state, about four units wide. It stands over the capital."""
import math

import bmesh
from mathutils import Matrix

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def states(b):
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

    def lights(m, r, z0, z1, n, rows, share=.6):
        part(m, "window", lambda q: [around(q, n, (r(z0 + (z1 - z0) * j / rows), 0, z0 + (z1 - z0) * j / rows), (.03, .035, .05), only=lambda i: m.rng.random() < share) for j in range(rows)], 0)

    def helm(m):
        """One tower, one light, and a wheel that only one pair of hands can hold."""
        part(m, "hull", lambda q: tube(q, (0, 0, -1.9), [(0, .05), (.35, .30), (.60, .95), (.72, 1.15), (.90, 1.10), (.98, .62), (1.5, .42), (2.7, .26), (3.2, .20), (3.3, .34), (3.5, .34), (3.6, .16)], 10, axis="Z"), .012)
        part(m, "dark", lambda q: around(q, 5, (.36, 0, .15), (.10, .07, 2.2), tilt=R(-.075, 4, "Y")), .012)
        part(m, "paint", lambda q: around(q, 5, (.98, 0, -1.02), (.30, .34, .05), start=PI / 5), .008)
        part(m, "paint", lambda q: tube(q, (0, 0, 1.42), [(0, .36), (.14, .36)], 10, axis="Z", cap=False), 0)
        lights(m, lambda z: .47 - .10 * (z + .4), -.6, 1.1, 20, 13)
        lights(m, lambda z: 1.13, -1.16, -1.02, 60, 2, .7)
        part(m, "glow", lambda q: tube(q, (0, 0, 1.76), [(0, .10), (.12, .17), (.30, .10), (.62, .01)], 16, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 5, (.20, 0, 1.95), (.03, .03, .50), start=.3, tilt=R(-.30, 4, "Y")), .004)
        wheel = m.pivot("wheel", (0, 0, .35))
        part(m, "dark", lambda q: ring(q, 1.45, .075, .05, 96), .006, wheel)
        part(m, "paint", lambda q: ring(q, 1.45, .035, .058, 96), 0, wheel)
        part(m, "glow", lambda q: ring(q, 1.36, .012, .03, 96), 0, wheel)
        part(m, "dark", lambda q: around(q, 8, (.95, 0, 0), (1.0, .045, .045)), .006, wheel)
        part(m, "hull", lambda q: around(q, 8, (1.68, 0, 0), (.42, .09, .09)), .02, wheel)
        part(m, "glow", lambda q: around(q, 8, (1.90, 0, 0), (.04, .05, .05)), 0, wheel)
        part(m, "glow", lambda q: tube(q, (0, 0, -2.0), [(0, .04), (.12, .12)], 12, axis="Z"), 0)

    def round(m):
        """Nine towers of one height around a fire. None of them is the first."""
        part(m, "hull", lambda q: ring(q, 1.55, .26, .07, 90, centre=(0, 0, -.42)), .012, plates=.35)
        part(m, "dark", lambda q: ring(q, 1.55, .17, .12, 90, centre=(0, 0, -.52)), .008)
        part(m, "paint", lambda q: ring(q, 1.82, .012, .05, 96, centre=(0, 0, -.42)), 0)
        part(m, "glow", lambda q: ring(q, 1.27, .010, .03, 96, centre=(0, 0, -.40)), 0)
        for i in range(9):
            at = R(2 * PI * i / 9, 4, "Z") @ T((1.55, 0, 0))
            x, y = at.translation.x, at.translation.y
            part(m, "hull", lambda q: tube(q, (x, y, -.36), [(0, .21), (.08, .17), (.80, .125), (.86, .19), (1.0, .19), (1.10, .08)], 12, axis="Z"), .006)
            part(m, "window", lambda q: [box(q, (0, 0, 0), (.02, .03, .045), matrix=T((x, y, -.20 + j * .085)) @ R(k * PI / 4, 4, "Z") @ T((.166 - j * .0045, 0, 0))) for j in range(8) for k in range(8) if m.rng.random() < .62], 0)
            part(m, "glow", lambda q: tube(q, (x, y, .74), [(0, .05), (.06, .075), (.16, .01)], 12, axis="Z"), 0)
            part(m, "paint", lambda q: ring(q, .20, .012, .045, 24, centre=(x, y, .57)), 0)
            part(m, "dark", lambda q: tube(q, (x, y, -1.05), [(0, .02), (.25, .07), (.50, .11)], 10, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 9, (.92, 0, -.42), (1.05, .05, .04), start=PI / 9), .004)
        part(m, "hull", lambda q: tube(q, (0, 0, -.80), [(0, .05), (.20, .30), (.34, .50), (.42, .52), (.42, .40), (.34, .30)], 36, axis="Z", cap=False), 0)
        part(m, "glow", lambda q: tube(q, (0, 0, -.44), [(0, .30), (.10, .24), (.30, .12), (.62, .01)], 20, axis="Z"), 0)
        crown = m.pivot("wheel", (0, 0, .60))
        part(m, "dark", lambda q: ring(q, .74, .025, .025, 72), .003, crown)
        part(m, "paint", lambda q: around(q, 9, (.74, 0, 0), (.05, .16, .10)), .008, crown)
        part(m, "glow", lambda q: around(q, 9, (.79, 0, 0), (.012, .09, .04)), 0, crown)

    def ledger(m):
        """A vault that is never quite shut, and what it holds going round it to be counted."""
        ball = bmesh.new()
        bmesh.ops.create_uvsphere(ball, u_segments=20, v_segments=12, radius=.86)
        bmesh.ops.delete(ball, geom=[f for f in ball.faces if f.calc_center_median().y < -.62], context="FACES")
        m.armour(ball, .02, 1, .3)
        m.add(ball, "hull", .006)
        core = bmesh.new()
        bmesh.ops.create_icosphere(core, subdivisions=3, radius=.50)
        m.add(core, "window", 0)
        part(m, "dark", lambda q: [box(q, (0, 0, 0), (.05, .05, .05), matrix=R(k * PI / 10, 4, "Z") @ R(j * PI / 9 - PI / 2.25, 4, "Y") @ T((.89, 0, 0))) for k in range(20) for j in range(8) if m.rng.random() < .5], .004)
        part(m, "paint", lambda q: ring(q, .885, .03, .05, 72), .004)
        frame = R(PI / 2, 4, "X")
        door = bmesh.new()
        ring(door, .60, .07, .06, 48)
        bmesh.ops.transform(door, matrix=T((0, -.66, 0)) @ frame, verts=door.verts)
        m.add(door, "dark", .006)
        leaf = bmesh.new()
        tube(leaf, (0, 0, -.05), [(0, .52), (.10, .52), (.10, .36), (.14, .34), (.14, .10), (.22, .08)], 36, axis="Z")
        bmesh.ops.transform(leaf, matrix=T((.62, -1.02, 0)) @ R(1.15, 4, "Z") @ frame, verts=leaf.verts)
        m.add(leaf, "hull", 0)
        part(m, "hull", lambda q: tube(q, (0, 0, -1.75), [(0, .04), (.30, .12), (.70, .20), (.92, .46)], 16, axis="Z"), 0)
        part(m, "hull", lambda q: tube(q, (0, 0, .80), [(0, .46), (.16, .22), (.40, .13), (.75, .05)], 16, axis="Z"), 0)
        part(m, "glow", lambda q: [tube(q, (0, 0, 1.54), [(0, .04), (.06, .08), (.16, .01)], 12, axis="Z"), tube(q, (0, 0, -1.86), [(0, .03), (.12, .07)], 12, axis="Z")], 0)
        for k, (r, tilt, n, size) in enumerate(((1.28, .16, 14, .17), (1.62, -.12, 20, .19), (1.95, .05, 26, .15))):
            rail = m.pivot(f"wheel{k}", (0, 0, 0))
            q0 = R(tilt, 4, "X")

            def turned(draw):
                def inner(q):
                    draw(q)
                    bmesh.ops.transform(q, matrix=q0, verts=q.verts)
                return inner
            kinds = [m.rng.choice(("paint", "stone", "crystal", "hull", "")) for _ in range(n)]
            part(m, "dark", turned(lambda q: ring(q, r, .016, .016, 96)), 0, rail)
            for material in ("paint", "stone", "crystal", "hull"):
                part(m, material, turned(lambda q: around(q, n, (r, 0, 0), (size, size * 1.1, size), only=lambda i: kinds[i] == material)), .014, rail)
            part(m, "glow", turned(lambda q: around(q, n, (r + size * .52, 0, 0), (.008, .05, .05), only=lambda i: kinds[i] == "hull")), 0, rail)

    def watch_fort(m):
        """A star of walls with a spear on every point. Something always looks out."""
        part(m, "hull", lambda q: tube(q, (0, 0, -.45), [(0, .55), (.12, .95), (.62, .88), (.80, .55), (1.05, .42), (1.10, .20)], 6, axis="Z"), .02, plates=.4)
        part(m, "dark", lambda q: around(q, 6, (1.18, 0, -.10), (.95, .30, .34), start=PI / 6), .02)
        part(m, "hull", lambda q: around(q, 6, (1.60, 0, -.10), (.34, .52, .56), start=PI / 6), .03, plates=.25)
        part(m, "paint", lambda q: around(q, 6, (1.78, 0, -.10), (.02, .42, .20), start=PI / 6), .004)
        for i in range(6):
            q0 = R(PI / 6 + i * PI / 3, 4, "Z") @ T((1.60, 0, 0))
            x, y = q0.translation.x, q0.translation.y
            for s in (-1, 1):
                part(m, "dark", lambda q: tube(q, (x, y, -.10 + s * .28), [(0, .10), (s * .45, .055), (s * 1.05, .035)], 8, axis="Z"), 0)
                part(m, "hull", lambda q: tube(q, (x, y, -.10 + s * 1.22), [(0, .03), (s * .06, .075), (s * .42, .004)], 6, axis="Z"), 0)
                part(m, "glow", lambda q: tube(q, (x, y, -.10 + s * 1.17), [(0, .045), (s * .05, .045)], 8, axis="Z"), 0)
        part(m, "dark", lambda q: around(q, 6, (1.44, 0, -.10), (.09, 1.35, .22)), .012)
        part(m, "hull", lambda q: around(q, 6, (1.50, 0, -.10), (.05, 1.10, .30)), .01, plates=.3)
        part(m, "window", lambda q: [around(q, 6, (1.535, -.45 + k * .10, -.18 + j * .12), (.012, .05, .035), only=lambda i: m.rng.random() < .6) for k in range(10) for j in range(2)], 0)
        lights(m, lambda z: .87 - .05 * z, -.20, .12, 48, 4, .55)
        part(m, "glow", lambda q: tube(q, (0, 0, -.85), [(0, .10), (.20, .34), (.38, .50)], 6, axis="Z"), 0)
        eye = m.pivot("dish", (0, 0, .92))
        part(m, "dark", lambda q: [tube(q, (0, 0, -.25), [(0, .24), (.18, .30), (.30, .16)], 24, axis="Z"), box(q, (0, 0, .16), (.95, .10, .10)), box(q, (0, 0, .30), (.05, .05, .5))], .01, eye)
        part(m, "paint", lambda q: [box(q, (s * .52, 0, .16), (.14, .34, .30)) for s in (-1, 1)], .02, eye)
        part(m, "glow", lambda q: [box(q, (s * .60, 0, .16), (.012, .24, .20)) for s in (-1, 1)] + [box(q, (0, 0, .58), (.06, .06, .06))], 0, eye)

    watch_fort.__name__ = "watch_seat"
    helm.__name__, round.__name__, ledger.__name__ = "helm_seat", "round_seat", "ledger_seat"
    return (helm, round, ledger, watch_fort)
