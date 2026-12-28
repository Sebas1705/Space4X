"""What is left where fleets have fought: two halves of warships and the scrap between them. One mesh each, for fields with hundreds of them."""
import math

import bmesh
from mathutils import Matrix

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
        """A bent plate with what was behind it."""
        plate = bmesh.new()
        bmesh.ops.create_grid(plate, x_segments=5, y_segments=4, size=.5)
        for v in plate.verts:
            v.co.z = .28 * v.co.x * v.co.x + .22 * v.co.y * v.co.x + m.rng.uniform(-.03, .03)
            v.co.x += m.rng.uniform(-.06, .06)
            v.co.y = v.co.y * .8 + m.rng.uniform(-.06, .06)
        bmesh.ops.delete(plate, geom=[f for f in plate.faces if m.rng.random() < .22], context="FACES")
        bmesh.ops.solidify(plate, geom=plate.faces[:], thickness=.05)
        m.add(plate, "hull", 0)
        back = bmesh.new()
        for i in range(3):
            box(back, (0, 0, 0), (.04, .9, .05), matrix=T((-.3 + .3 * i, 0, -.05)) @ R(m.rng.uniform(-.3, .3), 4, "Z") @ R(m.rng.uniform(-.2, .2), 4, "X"))
        m.add(back, "dark", 0)

    return hulk_stern, hulk_bow, scrap
