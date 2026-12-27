"""People of the open galaxy, their homes and the things they tend."""
import math

import bmesh
from mathutils import Matrix, Vector

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def dwellers(b):
    box, loft, tube, ring = b.box, b.loft, b.tube, b.ring

    def part(m, material, draw, bevel=0, parent=None):
        bm = bmesh.new()
        draw(bm)
        return m.add(bm, material, bevel, parent=parent)

    def spot(a, r, z):
        return Vector((r * math.cos(a), r * math.sin(a), z))

    def ball(q, at, size, level=2):
        bmesh.ops.create_icosphere(q, subdivisions=level, radius=1, matrix=T(at) @ Matrix.Diagonal((*size, 1)))

    def rod(q, start, end, r, tip=None, sides=8):
        way = Vector(end) - Vector(start)
        matrix = T(Vector(start) + way * .5) @ way.to_track_quat("Z", "Y").to_matrix().to_4x4()
        bmesh.ops.create_cone(q, cap_ends=True, segments=sides, radius1=r, radius2=r if tip is None else tip, depth=way.length, matrix=matrix)

    def cable(q, points, r, sides=6):
        for a, c in zip(points, points[1:]):
            rod(q, a, c, r, sides=sides)

    def crane(m, a, r, z, h):
        foot, elbow, end = spot(a, r, z), spot(a, r, z + h), spot(a, r + .78, z + h + .24)
        hook = end - Vector((0, 0, h * .74))
        part(m, "dark", lambda q: [rod(q, foot, elbow, .11, .065), rod(q, elbow, end, .045),
                                   rod(q, foot.lerp(elbow, .55), end, .024), rod(q, end, hook, .012)])
        part(m, "paint", lambda q: [ball(q, elbow, (.13, .13, .12)), ball(q, hook, (.072, .072, .09)),
                                    [cable(q, [hook, hook + spot(t, .14, -.14), hook + spot(t, .055, -.26)], .024) for t in (0, 2.1, 4.2)]])
        part(m, "ember", lambda q: ball(q, end, (.055, .055, .055)))

    def kiln(m):
        """A foundry under a broken crust. The pots skim the equator."""
        core = bmesh.new()
        bmesh.ops.create_icosphere(core, subdivisions=3, radius=1.38)
        for v in core.verts:
            v.co *= m.rng.uniform(.91, 1.04)
            v.co.z *= .81
        crust = bmesh.new()
        for f in core.faces:
            centre = f.calc_center_median()
            if centre.z > .84 or m.rng.random() < .045:
                continue
            lift = m.rng.uniform(1.05, 1.17)
            bottom, top = [[crust.verts.new(centre.lerp(v.co, .94) * k) for v in f.verts] for k in (.97, lift)]
            crust.faces.new(top)
            crust.faces.new(bottom[::-1])
            for i in range(3):
                crust.faces.new((bottom[i - 1], bottom[i], top[i], top[i - 1]))
        m.add(core, "ember", 0)
        shell = m.add(crust, "basalt", 0)
        for p in shell.data.polygons:
            p.use_smooth = False
        for i in range(3):
            z, r = .55 + i * .23, 1.44 - i * .27
            part(m, "stone", lambda q: ring(q, r, .23, .075, 56, .32 + i, 5.96 + i, centre=(0, 0, z)), .012)
            part(m, "dark", lambda q: ring(q, r + .21, .03, .028, 56, .32 + i, 5.96 + i, centre=(0, 0, z + .08)))
        for i in range(9):
            at = spot(i * 2.4, m.rng.uniform(.28, .96), .7)
            h = m.rng.uniform(.54, 1.42)
            part(m, "dark", lambda q: tube(q, at, [(0, .19), (.35, .15), (h - .09, .09), (h, .12), (h, .082), (h - .12, .07)], 16, False, "Z"))
            part(m, "ember", lambda q: tube(q, at, [(h - .11, .08), (h - .05, .079)], 16, axis="Z"))
            part(m, "paint", lambda q: [ring(q, .15 - .055 * j / 3, .016, .023, 16, centre=at + Vector((0, 0, .32 + (h - .4) * j / 3))) for j in range(4)])
        for a in (.6, 3.8):
            crane(m, a, 1.24, .52, .87)
        wheel = m.pivot("wheel0", (0, 0, -.16))
        part(m, "dark", lambda q: [ring(q, 1.84, .026, .035, 80), [tube(q, spot(i * PI / 7, 1.84, 0), [(-.12, .073), (.08, .14), (.1, .12), (.01, .09)], 14, axis="Z") for i in range(14)]], 0, wheel)
        part(m, "ember", lambda q: [tube(q, spot(i * PI / 7, 1.84, .06), [(0, .113), (.01, .112)], 14, axis="Z") for i in range(14)], 0, wheel)

    def tideglass(m):
        """A clear basin, with fishing lights trailing far below the water."""
        profile = [(-.45, .12), (-.41, .56), (-.27, .99), (.02, 1.38), (.44, 1.62), (.96, 1.74), (1.14, 1.76)]
        part(m, "crystal", lambda q: tube(q, (0, 0, 0), profile + [(z, r - .026) for z, r in reversed(profile)], 80, False, "Z"))
        part(m, "dark", lambda q: [ring(q, 1.75, .045, .032, 80, centre=(0, 0, 1.14)), ring(q, .56, .066, .06, centre=(0, 0, -.42)),
                                   [cable(q, [spot(a, r + .025, z) for z, r in profile], .033, 9) for a in (i * PI / 8 for i in range(16))]])
        part(m, "silk", lambda q: tube(q, (0, 0, 0), [(-.39, .15), (-.24, .87), (.08, 1.34), (.36, 1.53), (.39, 1.44), (.32, 1.12), (.37, .82), (.33, .45), (.36, .02)], 72, axis="Z"))
        part(m, "leaf", lambda q: [ball(q, spot(i * 2.4, .26 + .036 * i, .39 + .04 * math.sin(i)), (.18, .13, .055)) for i in range(30)])
        lines, lamps = bmesh.new(), bmesh.new()
        for i in range(32):
            a, length = i * PI / 16, m.rng.uniform(1.25, 2.46)
            path = [spot(a + .48 * t, 1.41 - .74 * t + .18 * t * math.sin(7 * t + i), .06 - length * t) for t in (j / 12 for j in range(13))]
            cable(lines, path, .009)
            for p in path[4::4]:
                ball(lamps, p, (.029, .029, .055))
        m.add(lines, "web", 0)
        m.add(lamps, "lamp", 0)
        floats = m.pivot("wheel0", (0, 0, .54))
        part(m, "silk", lambda q: [ring(q, 1.88, .012, .012, 80), [ball(q, spot(i * PI / 10, 1.88, 0), (.11, .11, .067)) for i in range(20)]], 0, floats)
        part(m, "lamp", lambda q: [ball(q, spot(i * PI / 10, 1.88, .07), (.033, .033, .043)) for i in range(20)], 0, floats)

    def loom(m):
        """The warp follows the bow of the two towers. Finished cloth falls over the breast beam."""
        def mast(s, t, y=0):
            return Vector((s * (1.29 + .48 * math.sin(PI * t)), y, -1.32 + 3.04 * t))

        for i, s in enumerate((-1, 1)):
            part(m, "hull", lambda q: [cable(q, [mast(s, j / 20, y) for j in range(21)], .087, 10) for y in (-.24, .24)])
            part(m, "dark", lambda q: [rod(q, mast(s, j / 20, -.24), mast(s, (j + 1) / 20, .24), .028) for j in range(20)])
            spool = m.pivot("wheel" + str(i), mast(s, 1))
            part(m, "paint", lambda q: tube(q, (0, 0, 0), [(-.22, .29), (-.17, .29), (-.16, .15), (.16, .15), (.17, .29), (.22, .29)], 32, axis="Z"), .006, spool)
            part(m, "silk", lambda q: [ring(q, .195, .04, .015, 32, centre=(0, 0, j * .032)) for j in range(-4, 5)], 0, spool)
            part(m, "lamp", lambda q: [ball(q, spot(a, .21, .225), (.032, .032, .024)) for a in (0, 2, 4)], 0, spool)
        threads, shuttles, lights = bmesh.new(), bmesh.new(), bmesh.new()
        for i in range(224):
            t, y = i / 224, .24 if i % 2 else -.24
            left, right = mast(-1, t, y), mast(1, t, y)
            rod(threads, left, right, .005, sides=5)
            if i % 9 == 0:
                at = left.lerp(right, m.rng.uniform(.12, .88))
                ball(shuttles, at, (.21, .051, .042))
                ball(lights, at + Vector((.1, 0, .029)), (.04, .023, .017))
        m.add(threads, "web", 0)
        m.add(shuttles, "paint", 0)
        m.add(lights, "window", 0)
        part(m, "dark", lambda q: rod(q, (-1.36, -.24, -1.23), (1.36, -.24, -1.23), .091, sides=20))
        cloth = bmesh.new()
        for x in (-.85, 0, .85):
            length = m.rng.uniform(.61, 1.16)
            for j in range(24):
                u = j / 23
                box(cloth, (x + .03 * math.sin(8 * u), -.33 - .09 * math.sin(10 * u + x), -1.24 - length * u), (.76, .027, .06))
        m.add(cloth, "silk", 0)

    def choir(m):
        """Eight keels following the same bend, with bridges slung between them."""
        bands, glass, stays, lights = [bmesh.new() for _ in range(4)]
        last = None
        for i in range(8):
            a, z = (i - 3.5) * .49, .14 * math.sin(i * 1.8)
            frame = T(spot(a, 2.08, z) - Vector((.9, 0, 0))) @ R(a, 4, "Z")
            w, h = m.rng.uniform(.19, .36), m.rng.uniform(.15, .31)
            body = loft([(-.41, 0, 0, .66 * w, .71 * h, .6), (-.32, 0, 0, w, h, .65),
                         (.08, 0, 0, w, h, .65), (.31, 0, .02, w * .68, h * .75, .52), (.43, 0, .04, .07, .065, .52)])
            bmesh.ops.transform(body, matrix=frame, verts=body.verts[:])
            m.add(body, "hull" if i % 3 else "stone", .009)
            for y in (-.27, -.12, .04):
                box(bands, (0, 0, 0), (2 * w + .03, .034, 2 * h + .025), matrix=frame @ T((0, y, 0)))
            for s in (-1, 1):
                for j in range(12):
                    if m.rng.random() < .83:
                        box(lights, (0, 0, 0), (.019, .025, .032), matrix=frame @ T((s * w, -.30 + j * .034, h * .32)))
            height = h + m.rng.uniform(.36, .86)
            rod(stays, frame @ Vector((0, 0, h)), frame @ Vector((0, 0, height)), .022, .013)
            ball(lights, frame @ Vector((0, 0, height)), (.035, .035, .04))
            if i % 2:
                for j in range(12):
                    t = j / 12
                    box(glass, (0, 0, 0), (.68 * (1 - .68 * t), .026, .067), matrix=frame @ T((0, .11 * math.sin(PI * t), height - .04 - .052 * j)))
            else:
                for j in range(5):
                    rod(stays, frame @ Vector((-.25, 0, height - j * .06)), frame @ Vector((.25, 0, height - j * .06)), .013)
            if last is not None:
                for j in range(-3, 4):
                    p, c = last @ Vector((j * .042, .33, .02)), frame @ Vector((j * .042, -.35, 0))
                    cable(stays, [p, p.lerp(c, .5) - Vector((0, 0, .065)), c], .012 if abs(j) == 3 else .018)
                for s in (-1, 1):
                    rod(stays, last @ Vector((s * .12, .32, .12)), frame @ Vector((s * .12, -.32, .12)), .009)
            last = frame
        m.add(bands, "dark", .004)
        m.add(glass, "silk", 0)
        m.add(stays, "paint", 0)
        m.add(lights, "window", 0)
        beacon = m.pivot("wheel0", last @ Vector((0, 0, height + .05)))
        part(m, "dark", lambda q: ring(q, .27, .019, .026, 32, .2, 5.2), 0, beacon)
        part(m, "lamp", lambda q: [ball(q, spot(a, .27, 0), (.047, .047, .04)) for a in (.2, 5.2)], 0, beacon)

    def lair(m):
        """The stern of a battleship, run aground. The catch hangs under the pier."""
        rock = bmesh.new()
        ball(rock, (-.55, .4, 0), (1.34, 1.19, 1.12), 4)
        for v in rock.verts:
            v.co *= m.rng.uniform(.92, 1.06)
        m.add(rock, "basalt", 0)
        m.add(m.armour(loft([(-1.78, 0, 0, .65, .42, .65), (-1.47, 0, 0, .82, .5, .65), (-.64, 0, .04, .83, .53, .65),
                             (.13, -.15, .15, .58, .36, .52)])), "hull", .014)
        for x in (-.43, 0, .43):
            part(m, "dark", lambda q: tube(q, (x, -1.7, 0), [(-.32, .2), (-.28, .22), (-.08, .15), (0, .21)], 20, False))
            part(m, "ember", lambda q: tube(q, (x, -1.89, 0), [(0, .15), (.02, .16)], 18))
        part(m, "paint", lambda q: [box(q, (.83, -1.43 + j * .11, .04), (.065, .085, .57), taper=.78) for j in range(9)], .006)
        part(m, "ember", lambda q: [box(q, (.87, -1.43 + j * .11, .15), (.02, .046, .032)) for j in range(9)])
        for a in (2.43, .63):
            crane(m, a, .99, .42, 1.06)
        part(m, "stone", lambda q: [rod(q, spot(i * 2.4, .72, .12), spot(i * 2.4, m.rng.uniform(1.46, 1.97), m.rng.uniform(.45, 1.24)), .12, .008) for i in range(19)])

        def pier(t, y=0):
            return Vector((.51 + 1.64 * t, -.64 + .48 * t + y, -.21 + .21 * t))

        part(m, "dark", lambda q: [rod(q, pier(0, y), pier(1, y), .054) for y in (-.32, .32)])
        part(m, "hull", lambda q: [box(q, (0, 0, 0), (.082, .8, .065), matrix=T(pier(j / 18)) @ R(.29 + m.rng.uniform(-.08, .08), 4, "Z")) for j in range(19)], .005)
        net, cargo = bmesh.new(), bmesh.new()
        for i in range(15):
            a = 2 * PI * i / 15
            for s in (-1, 1):
                cable(net, [pier(.65) + spot(a + s * t * 2, .38 * math.sin(PI * (.22 + .76 * t)), -.89 * t) for t in (j / 9 for j in range(10))], .009)
        for j in range(1, 9):
            ring(net, .38 * math.sin(PI * (.22 + .76 * j / 9)), .009, .009, 20, centre=pier(.65) - Vector((0, 0, .89 * j / 9)))
        for j in range(14):
            box(cargo, pier(.65) + spot(j * 2.4, .18, -.22 - .037 * j), (.21, .19, .22))
        m.add(net, "web", 0)
        m.add(cargo, "paint", .009)
        wheel = m.pivot("wheel0", (0, -1.12, .84), (PI / 2, 0, 0))
        part(m, "dark", lambda q: [ring(q, .56, .055, .074), [rod(q, (0, 0, 0), spot(i * PI / 6, .65, 0), .024) for i in range(12)],
                                   tube(q, (0, 0, 0), [(-.42, .11), (.13, .15)], axis="Z")], .004, wheel)
        part(m, "ember", lambda q: [ball(q, spot(i * PI / 6, .65, 0), (.046, .046, .046)) for i in range(12)], 0, wheel)

    def cutter(q):
        """The same bent jaws and off-centre spine at both distances."""
        loft([(-.74, 0, 0, .34, .18, .64), (-.46, 0, .04, .43, .23, .62), (.19, -.04, 0, .31, .17, .53),
              (.54, -.13, -.04, .18, .12, .55), (.76, -.18, -.06, .04, .05, .6)], q)
        for s in (-1, 1):
            loft([(.06, .22, 0, .14, .12, .7), (.49, .33 + s * .18, 0, .087, .094, .57),
                  (.88, .33 + s * .22, -.04, .064, .071, .52), (1.16, .33 + s * .07, -.08, .013, .018, .5)], q)

    def raider_far(m):
        body = bmesh.new()
        cutter(body)
        for s in (-1, 1):
            tube(body, (s * .24, -.69, 0), [(-.33, .15), (.03, .13)], 6)
        box(body, (-.21, -.31, .28), (.35, .48, .23))
        m.add(body, "hull", 0)

    def raider(m):
        """A stolen tug with a crab claw instead of a tow bar."""
        part(m, "hull", cutter, .007)
        m.engine(.24, -.69, 0, .124, .33)
        for s in (-1, 1):
            part(m, "dark", lambda q: [ring(q, .136, .008, .009, 20, axis="Y", centre=(s * .24, -.78 - j * .019, 0)) for j in range(11)])
            part(m, "paint", lambda q: [rod(q, (s * .29, -.44, .12), (s * .33, -.87, .09), .022), rod(q, (.23, .12, .08), (.33 + s * .19, .57, .07), .032)])
            part(m, "dark", lambda q: [rod(q, (.33 + s * (.18 + .01 * j), .53 + .06 * j, 0), (.33 + s * .09, .61 + .06 * j, -.02), .034, .003) for j in range(7)])
        part(m, "visor", lambda q: loft([(-.07, -.12, .15, .16, .075, .5), (.14, -.14, .16, .14, .082, .6), (.36, -.17, .1, .06, .042, .6)], q), .005)
        part(m, "ember", lambda q: [box(q, (-.17 + .031 * j, .295, .159), (.02, .027, .015)) for j in range(3)])
        for material, s in (("paint", -1), ("dark", 1)):
            part(m, material, lambda q: [box(q, (0, 0, 0), (.13, .098, .24), matrix=T((s * (.38 - .012 * j), -.54 + j * .114, .01)) @ R(m.rng.uniform(-.2, .2), 4, "Y"), taper=.78) for j in range(7)], .005)
        part(m, "stone", lambda q: [box(q, (-.23 + j * .22, -.36, .31), (.2, .39, .21), taper=.91) for j in range(2)], .012)
        part(m, "web", lambda q: [cable(q, [(-.4, y, .1), (-.32, y, .43), (.09, y, .43), (.28, y, .12)], .012) for y in (-.51, -.4, -.26, -.19)])
        part(m, "dark", lambda q: [tube(q, (.33 + s * .18, .49, -.11), [(0, .107), (.22, .107), (.24, .085)], 20, axis="Z") for s in (-1, 1)])
        winch = m.pivot("wheel0", (.51, .49, .13))
        part(m, "paint", lambda q: [ring(q, .081, .016, .018, 24), [rod(q, (0, 0, 0), spot(a, .087, 0), .012) for a in (0, 2, 4)]], 0, winch)
        part(m, "ember", lambda q: ball(q, (.058, 0, .022), (.018, .018, .014)), 0, winch)

    def well(m):
        """A sleeping keeper, curled so tightly that its chin rests on its tail."""
        part(m, "hide", lambda q: tube(q, (0, 0, 0), [(-.51, 1.15), (-.4, 1.61), (-.15, 1.76), (.21, 1.68), (.51, 1.36),
                                                     (.46, .97), (.12, .74), (-.21, .77), (-.51, 1.15)], 80, False, "Z"))
        plates, moss, studs = bmesh.new(), bmesh.new(), bmesh.new()
        for i in range(19):
            a = PI / 2 + (i + 1) * PI / 10
            z = m.rng.uniform(-.035, .035)
            for r, h, width in ((.91, .39, .24), (1.32, .56, .28), (1.68, .25, .23)):
                ring(plates, r, width, .135, 9, a - .19, a + .18, centre=(0, 0, h + z), taper=.46)
                ball(studs, spot(a, r, h + z + .14), (.032, .032, .023))
                for j in range(m.rng.randrange(2, 8)):
                    p = spot(a + m.rng.uniform(-.096, .096), r + m.rng.uniform(-.1, .1), h + z + .13)
                    rod(moss, p, p + spot(a + j, .067, m.rng.uniform(.035, .15)), .041, .003, 5)
        m.add(plates, "stone", .016)
        m.add(moss, "leaf", 0)
        m.add(studs, "paint", 0)
        for a in (.54, 2.69, 3.68, 5.79):
            part(m, "hide", lambda q: [rod(q, spot(a, 1.32, 0), spot(a + .24, 2.04, -.44), .28, .15, 16),
                                       [ball(q, spot(a + .24, 2.01, -.43 + j * .066), (.18, .18, .061)) for j in range(-2, 3)]])
            part(m, "stone", lambda q: [rod(q, spot(a + .24 + j * .058, 2.08, -.5), spot(a + .31 + j * .088, 2.27, -.61), .066, .009) for j in (-1, 0, 1)])
        part(m, "hide", lambda q: [ball(q, (0, 1.66, .16), (.56, .64, .43), 4), ball(q, (0, 1.92, -.02), (.42, .43, .22), 3)])
        part(m, "stone", lambda q: [ball(q, (0, 1.64, .44), (.54, .52, .23), 3), ball(q, (0, 2.21, .08), (.21, .23, .17))])
        for s in (-1, 1):
            part(m, "lamp", lambda q: ball(q, (s * .36, 2.05, .26), (.146, .105, .035), 3))
            part(m, "basalt", lambda q: [ball(q, (s * .36, 2.04, .26 + k * .084), (.17, .124, .071)) for k in (-1, 1)])
        part(m, "dark", lambda q: [ring(q, .69, .064, .052, 64, centre=(0, 0, j * .24)) for j in range(-2, 3)])
        part(m, "glow", lambda q: tube(q, (0, 0, 0), [(-1.48, .04), (-.61, .38), (0, .58), (.61, .38), (1.48, .04)], 48, axis="Z"))
        halo = m.pivot("wheel0", (0, 0, .72))
        part(m, "crystal", lambda q: [ring(q, .57, .025, .04, 24, a, a + 1.45, taper=.87) for a in (0, 2, 4)], 0, halo)
        part(m, "lamp", lambda q: [ball(q, spot(a, .57, 0), (.06, .06, .06)) for a in (0, 2, 4)], 0, halo)

    def bell(m):
        """A split mouth. The writing stops at the fault and resumes on the other lip."""
        profile = [(-1.34, 1.55), (-1.24, 1.54), (-1.14, 1.41), (-.95, 1.28), (-.76, 1.19), (-.59, 1.13),
                   (-.42, 1.06), (-.24, 1.03), (-.06, .98), (.14, .96), (.34, .94), (.56, .91), (.77, .87), (.94, .72), (1.06, .38)]
        shell, shards = bmesh.new(), bmesh.new()
        rows = []
        for i, (z, r) in enumerate(profile):
            a, gap = m.rng.uniform(-.12, .12), .012 + .13 * max(0, 1 - i / 11)
            rows.append([shell.verts.new(spot(a + gap + (2 * PI - 2 * gap) * j / 80, r, z)) for j in range(81)])
            for j in range(4):
                p = spot(a + m.rng.uniform(-gap, gap), r - .065, z)
                rod(shards, p, p + spot(a + m.rng.uniform(-.57, .57), m.rng.uniform(.14, .4), m.rng.uniform(.04, .29)), .085, .004, 5)
        faces = [shell.faces.new((x[j], x[j + 1], y[j + 1], y[j])) for x, y in zip(rows, rows[1:]) for j in range(80)]
        bmesh.ops.solidify(shell, geom=faces, thickness=-.089)
        m.add(shell, "dark", 0)
        m.add(shards, "crystal", 0)
        part(m, "stone", lambda q: [ring(q, r, .034, .028, 72, .24, 2 * PI - .24, centre=(0, 0, z)) for z, r in (profile[0], profile[2], profile[5], profile[8], profile[11], profile[12])])
        signs = bmesh.new()
        for z, r in ((-.85, 1.24), (.45, .93)):
            for i in range(48):
                a = .29 + i * .12
                for j in range(3):
                    if j == 0 or m.rng.random() < .76:
                        box(signs, (0, 0, 0), (.032, .023, .16 - .036 * j), matrix=R(a + .031 * j, 4, "Z") @ T((r, 0, z)) @ R(m.rng.choice((-.53, 0, .53)), 4, "X"))
        m.add(signs, "paint", 0)
        part(m, "hull", lambda q: [tube(q, (0, 0, 1), [(0, .43), (.14, .31), (.16, .17), (.58, .17)], 28, axis="Z"),
                                   rod(q, (-1.83, 0, 1.5), (1.83, 0, 1.5), .154, sides=24),
                                   [cable(q, [(s * 1.75, 0, 1.5), (s * 1.89, 0, 1.19), (s * 1.89, 0, -.54)], .107, 16) for s in (-1, 1)]], .007)
        part(m, "lamp", lambda q: [ball(q, (s * 1.89, 0, -.55), (.098, .098, .13)) for s in (-1, 1)])
        tongue = m.pivot("wheel0", (0, 0, .96))
        part(m, "stone", lambda q: [rod(q, (0, 0, 0), (.24, 0, -2.37), .068, .093, 16), ball(q, (.24, 0, -2.38), (.31, .31, .39), 3)], 0, tongue)
        part(m, "ember", lambda q: ring(q, .306, .012, .023, 40, centre=(.24, 0, -2.38)), 0, tongue)

    def gardener(m):
        """A keeper leaning over a little orchard, pruning, watering and gathering."""
        part(m, "stone", lambda q: tube(q, (0, 0, -1.32), [(-.48, .08), (-.32, .46), (-.07, .81), (.03, .94), (.09, .88)], 40, axis="Z"), .013)
        part(m, "leaf", lambda q: [ball(q, spot(i * 2.4, .076 * math.sqrt(i), -1.21 + m.rng.uniform(-.04, .05)), (.134, .111, m.rng.uniform(.08, .27))) for i in range(110)])
        part(m, "lamp", lambda q: [ball(q, spot(i * 2.4, .14 * math.sqrt(i), -.997), (.032, .032, .06)) for i in range(30)])
        glass, rails = bmesh.new(), bmesh.new()
        for i in range(16):
            a, stop = i * PI / 8, m.rng.uniform(.36, 1.36) if i % 5 else .17
            rows = []
            for j in range(13):
                t = stop * j / 12
                rows.append([glass.verts.new(spot(a + k * PI / 48, .96 * math.cos(t), -1.24 + .96 * math.sin(t))) for k in range(7)])
            cable(rails, [row[0].co.copy() for row in rows], .016)
            faces = [glass.faces.new((x[k], x[k + 1], y[k + 1], y[k])) for x, y in zip(rows, rows[1:]) for k in range(6)]
            bmesh.ops.solidify(glass, geom=faces, thickness=-.014)
        m.add(glass, "crystal", 0)
        m.add(rails, "paint", 0)
        spine = [Vector(p) for p in ((0, -1.28, -1.63), (0, -1.56, -.62), (0, -1.49, .62), (0, -1.19, 1.34), (0, -.52, 1.72), (0, .04, 1.55))]
        part(m, "dark", lambda q: [cable(q, spine, .084, 14), [ball(q, p, (.16, .16, .16)) for p in spine]])
        part(m, "hull", lambda q: [rod(q, p.lerp(c, .18), p.lerp(c, .81), .14, .095, 14) for p, c in zip(spine, spine[1:])], .009)
        head = (0, .04, 1.08)
        part(m, "lamp", lambda q: tube(q, head, [(0, .08), (.11, .26), (.34, .26), (.47, .12)], 24, axis="Z"))
        part(m, "paint", lambda q: [ring(q, .26, .028, .023, 32, centre=(0, .04, z)) for z in (1.19, 1.42)] +
             [rod(q, spot(i * PI / 5, .26, 1.19) + Vector((0, .04, 0)), spot(i * PI / 5, .26, 1.42) + Vector((0, .04, 0)), .014) for i in range(10)])
        arms, joints, tools = bmesh.new(), bmesh.new(), bmesh.new()
        for s in (-1, 1):
            for i in range(3):
                root = spine[i + 1]
                elbow = Vector((s * (1.26 + .31 * i), -.72 + .41 * i, root.z + m.rng.uniform(-.27, .32)))
                hand = Vector((s * (.83 - .16 * i), -.53 + .49 * i, -.62 + .18 * i))
                for p, c in ((root, elbow), (elbow, hand)):
                    rod(arms, p, c, .055, .034, 12)
                    rod(arms, p + Vector((0, 0, .082)), c + Vector((0, 0, .082)), .017)
                    ball(joints, c, (.097, .097, .097))
                end = hand + Vector((-.14 * s, .05, -.39 - .13 * i))
                rod(tools, hand, end, .023)
                for j in range(-i - 1, i + 2):
                    rod(tools, end, end + Vector((.054 * j, .02, -.14)), .018, .005)
        m.add(arms, "hull", 0)
        m.add(joints, "dark", 0)
        m.add(tools, "paint", 0)
        air = m.pivot("wheel0", (0, 0, -.36))
        seeds = [spot(i * 2.4, m.rng.uniform(.96, 1.5), m.rng.uniform(-.9, .92)) for i in range(38)]
        part(m, "leaf", lambda q: [ball(q, p, (.044, .044, .089)) for p in seeds], 0, air)
        part(m, "glow", lambda q: [ball(q, p + Vector((0, 0, .079)), (.023, .023, .032)) for p in seeds], 0, air)

    return (kiln, tideglass, loom, choir, lair, raider, raider_far, well, bell, gardener)
