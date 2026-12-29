"""What is left where fleets have fought: two halves of warships and the scrap between them. One mesh each, for fields with hundreds of them."""
import math

import bmesh
from mathutils import Matrix

from soft import limb, part, thick

PI = math.pi
R, T = Matrix.Rotation, Matrix.Translation


def wrecks(b):
    box, tube, ring, loft, shift = b.box, b.tube, b.ring, b.loft, b.shift

    def torn(m, body, share):
        """Opens the hull: the end where it broke, and plates that flew away."""
        m.armour(body, .03, 2, .45)
        gone = [f for f in body.faces if f.calc_center_median().y > 1.25 or (f.calc_center_median().y > -.3 and m.rng.random() < share)]
        bmesh.ops.delete(body, geom=gone, context="FACES")
        return body

    def bones(m, wide, tall, start, end, count):
        """The ribs and beams that the plates hid, bent at the end where it broke."""
        q = bmesh.new()
        for i in range(count):
            y = start + (end - start) * i / (count - 1)
            ring(q, .5, .022, .03, 20, m.rng.uniform(0, .6), 2 * PI - m.rng.uniform(.1, 1.6 if i > count // 2 else .3), axis="Y")
            for v in [v for v in q.verts if v.tag is False]:
                v.co.x, v.co.z, v.co.y, v.tag = v.co.x * wide * 2, v.co.z * tall * 2, v.co.y + y, True
        for i in range(8):
            a, long = i * PI / 4 + .2, (end - start) * m.rng.uniform(.6, 1.25)
            box(q, (0, 0, 0), (.028, long, .028), matrix=T((wide * .96 * math.cos(a), start + long / 2, tall * .96 * math.sin(a))) @ R(m.rng.uniform(-.09, .09), 4, "X") @ R(m.rng.uniform(-.09, .09), 4, "Z"))
        for _ in range(12):
            a, long = m.rng.uniform(0, 2 * PI), m.rng.uniform(.2, .7)
            box(q, (0, 0, 0), (.02, long, .02), matrix=T((wide * .8 * math.cos(a), end + .1, tall * .8 * math.sin(a))) @ R(m.rng.uniform(-.9, .9), 4, "X") @ R(m.rng.uniform(-.9, .9), 4, "Z"))
        m.add(q, "dark", 0)

    def hulk_stern(m):
        """The back half of a warship, with cold engines and an open wound where the bow was."""
        m.add(torn(m, loft([(-1.9, 0, 0, .46, .34, .55), (-1.2, 0, 0, .60, .42, .55), (-.2, 0, .02, .56, .40, .55), (.7, 0, 0, .50, .36, .55), (1.5, 0, 0, .44, .32, .55)]), .34), "hull", 0)
        bones(m, .50, .36, -.6, 1.35, 8)
        for x, z in ((-.30, 0), (.30, 0), (0, .20)):
            cone = bmesh.new()
            tube(cone, (x, -1.8, z), [(0, .13), (-.3, .15), (-.55, .19), (-.55, .16), (-.2, .10)], cap=False)
            m.add(cone, "dark", 0)
        fin = bmesh.new()
        box(fin, (0, 0, 0), (.05, .9, .85), matrix=T((.12, -1.2, .72)) @ R(.35, 4, "Y") @ R(.2, 4, "X"), taper=.5)
        box(fin, (0, 0, 0), (.7, .6, .05), matrix=T((-.78, -1.1, -.1)) @ R(-.5, 4, "Y"), taper=.6)
        m.add(m.armour(fin, .012, 1, .3), "paint", .006)
        core = bmesh.new()
        tube(core, (0, .2, 0), [(0, .10), (.5, .09), (.9, .03)], segments=10)
        m.add(core, "ember", 0)

    def hulk_bow(m):
        """The front half, with its guns pointing at nothing."""
        body = loft([(-2.0, 0, -.02, .10, .08, .6), (-1.2, 0, 0, .30, .22, .55), (-.2, 0, 0, .46, .32, .55), (.7, 0, 0, .52, .36, .55), (1.5, 0, 0, .50, .34, .55)])
        m.add(torn(m, body, .28), "hull", 0)
        bones(m, .48, .33, -.3, 1.4, 7)
        guns = bmesh.new()
        for s in (-1, 1):
            tube(guns, (s * .13, -.9, .36), [(0, .05), (-.5, .05), (-.5, .035), (-1.1 + .3 * (s > 0), .03)], segments=10)
        box(guns, (0, -.7, .33), (.42, .5, .16), taper=.7)
        m.add(guns, "dark", 0)
        stripe = bmesh.new()
        box(stripe, (.32, -.5, .19), (.10, 1.1, .03), matrix=R(.2, 4, "Y"), taper=.6)
        m.add(stripe, "paint", 0)
        core = bmesh.new()
        for _ in range(9):
            a = m.rng.uniform(0, 2 * PI)
            box(core, (.30 * math.cos(a), m.rng.uniform(.7, 1.3), .22 * math.sin(a)), (.05, .12, .05))
        m.add(core, "ember", 0)

    def scrap(m):
        """A corner of a deck: bent plates, the ribs that held them, a pipe and wires that hold nothing. Hundreds of them drift together, so it is light."""
        def bend(x, y):
            return .26 * x * x + .30 * y * x - .10 * y * y

        def plates(q, layer):
            for i in range(5):
                for j in range(4):
                    if (i, j) in ((0, 0), (0, 3), (4, 0), (3, 2)) if layer == 0 else m.rng.random() < .45:
                        continue
                    x0, y0, w, d = -.55 + i * .22, -.40 + j * .20, .215, .195
                    curl = .13 * m.rng.random() ** 2 if i in (0, 4) or j in (0, 3) else 0
                    corners = [(x0 + m.rng.uniform(-.05, .02) * (i == 0), y0), (x0 + w, y0 + m.rng.uniform(-.06, .02) * (j == 0)), (x0 + w + m.rng.uniform(-.02, .07) * (i == 4), y0 + d), (x0, y0 + d + m.rng.uniform(-.02, .07) * (j == 3))]
                    q.faces.new([q.verts.new((x, y, bend(x, y) + (.02 if layer == 0 else -.115) + curl * k)) for k, (x, y) in zip((0, .4, 1, .6), corners)])
            thick(q, .028 if layer == 0 else .014)
        part(m, "hull", lambda q: plates(q, 0))
        part(m, "paint", lambda q: plates(q, 1))

        def ribs(q):
            for i in range(4):
                x = -.42 + i * .27
                limb(q, [((x + .03 * i, -.62 + .12 * (i % 2), bend(x, -.55) - .10), .020), ((x, 0, bend(x, 0) - .06), .026), ((x - .04, .48 + .10 * ((i + 1) % 2), bend(x, .45) - .02 + .10 * (i == 2)), .018)], 3, 4)
            for y in (-.22, .20):
                limb(q, [((-.62, y, bend(-.6, y) - .075), .016), ((0, y, -.075), .020), ((.60, y + .04, bend(.6, y) - .05), .014)], 3, 4)
        part(m, "dark", ribs)

        def wall(q):  # a bulkhead that still stands, with its door
            for i, (x, tall) in enumerate(((-.36, .30), (-.22, .44), (.06, .40), (.20, .26), (.34, .14))):
                box(q, (0, 0, 0), (.125, .026, tall), matrix=T((x, .06 + .02 * (i % 2), bend(x, .06) + tall / 2)) @ R(.05 * (i - 2), 4, "X"))
            box(q, (-.08, .06, bend(-.08, .06) + .405), (.17, .026, .07))
        part(m, "hull", wall)
        part(m, "paint", lambda q: [box(q, (x, .035, bend(x, .06) + z), (.10, .012, .035)) for x, z in ((-.36, .20), (-.22, .20), (.06, .20), (.20, .20))])
        part(m, "window", lambda q: [box(q, (x, .036, bend(x, .06) + .30), (.028, .012, .028)) for x in (-.25, -.19, .03, .09)])
        part(m, "dark", lambda q: [box(q, (x, y, bend(x, y) + .042), (.17, .022, .016)) for x in (-.44, -.22, 0, .22, .44) for y in (-.21, .20)])
        part(m, "hull", lambda q: limb(q, [((-.74, -.06, .02), .040), ((-.35, .02, -.11), .040), ((.12, -.04, -.14), .040), ((.42, -.30, -.10), .040), ((.55, -.56, -.20), .036)], 3, 7))
        part(m, "web", lambda q: [limb(q, [((x, y, z), .011), ((x + a, y - .12, z - .14), .010), ((x + a * .4, y - .26, z - .30), .009), ((x + a * 1.3, y - .30, z - .33), .008)], 3, 4) for x, y, z, a in ((.10, -.36, -.06, .12), (.24, -.34, -.04, -.10), (-.30, -.38, -.02, .08))])
        part(m, "ember", lambda q: [box(q, (0, 0, 0), (.030, .055, .018), matrix=T((x, y, bend(x, y) - .02)) @ R(m.rng.uniform(0, 3), 4, "Z")) for x, y in ((-.57, -.22), (.57, .18), (.20, -.43), (-.16, .42), (.54, -.30))])

    return hulk_stern, hulk_bow, scrap
