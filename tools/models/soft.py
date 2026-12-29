"""Soft shapes that grow instead of being built: limbs, balls, bells and skin."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector, noise

PI = math.pi
T = Matrix.Translation


def curve(points, steps):
    """A smooth way through some points; each has a place and a radius."""
    p = [Vector((*q[0], q[1])) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        for k in range(steps):
            t = k / steps
            out.append(.5 * (2 * p[i] + (p[i + 1] - p[i - 1]) * t + (2 * p[i - 1] - 5 * p[i] + 4 * p[i + 1] - p[i + 2]) * t * t + (3 * p[i] - p[i - 1] - 3 * p[i + 1] + p[i + 2]) * t ** 3))
    return out + [p[-2]]


def limb(bm, points, steps=8, segments=12, flat=1.0):
    """A limb along a curve. flat < 1 makes it a ribbon."""
    way, rings, side = curve(points, steps), [], None
    for i, q in enumerate(way):
        along = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).to_3d().normalized()
        side = (side - along * side.dot(along)).normalized() if side else along.orthogonal().normalized()
        up = along.cross(side)
        rings.append([bm.verts.new(q.to_3d() + (side * math.cos(a) + up * math.sin(a) * flat) * max(.002, q[3])) for a in (2 * PI * k / segments for k in range(segments))])
    faces = [bm.faces.new((a[k], a[(k + 1) % segments], c[(k + 1) % segments], c[k])) for a, c in zip(rings, rings[1:]) for k in range(segments)]
    faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def ball(bm, at, size, detail=3, matrix=None):
    q = (matrix or Matrix.Identity(4)).copy()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1, matrix=T(at) @ q @ Matrix.Diagonal((*size, 1)))


def put(bm, matrix, draw):
    """Draws something elsewhere: only what is new is moved."""
    old = set(bm.verts)
    draw(bm)
    bmesh.ops.transform(bm, matrix=matrix, verts=[v for v in bm.verts if v not in old])


def thick(bm, thickness):
    """Gives sheets a thickness, with every face looking out."""
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thickness)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])


def part(m, material, draw, bevel=0.0, parent=None, mirror=False):
    bm = bmesh.new()
    draw(bm)
    return m.add(bm, material, bevel, mirror=mirror, parent=parent)


def flesh(m, material, draw, voxel=.03, smooth=6, bumps=0.0, grain=4.0, parent=None, mirror=False, triangles=9000):
    """Melts simple shapes into one skin."""
    o = part(m, material, draw, parent=None, mirror=mirror)
    bpy.context.view_layer.objects.active = o
    r = o.modifiers.new("skin", "REMESH")
    r.mode, r.voxel_size, r.use_smooth_shade = "VOXEL", voxel, True
    s = o.modifiers.new("soft", "SMOOTH")
    s.factor, s.iterations = .5, smooth
    for name in ("skin", "soft"):
        bpy.ops.object.modifier_apply(modifier=name)
    if bumps:
        normals = [v.normal.copy() for v in o.data.vertices]
        for v, n in zip(o.data.vertices, normals):
            v.co += n * bumps * (noise.noise(v.co * grain) + .5 * noise.noise(v.co * grain * 2.3))
    count = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if count > triangles:
        d = o.modifiers.new("fewer", "DECIMATE")
        d.ratio = triangles / count
        bpy.ops.object.modifier_apply(modifier="fewer")
    for p in o.data.polygons:
        p.use_smooth = True
    o.parent = parent
    return o


def bell(bm, at, r, h, frill=0.0, waves=9, segments=54):
    """The body of a creature that floats: thin, open below, with a wavy edge."""
    rings = []
    inside = [] if frill > .065 else [(.97, -.06), (.90, .04), (.70, .34), (.40, .56), (.02, .66)]
    outside = [(math.sin(t * PI / 32 * 1.02 + .01), math.cos(t * PI / 32)) for t in range(17)] + [(1.01, -.05), (1.02, -.10)]
    for k, z in outside + inside:
        low = max(0, 1 - z * 3)
        rings.append([bm.verts.new((at[0] + math.cos(a) * r * k * (1 + frill * low * math.sin(waves * a)), at[1] + math.sin(a) * r * k * (1 + frill * low * math.sin(waves * a)), at[2] + h * (z - .5 * frill * low * math.cos(waves * a)))) for a in (2 * PI * i / segments for i in range(segments))])
    faces = [bm.faces.new((a[i], a[(i + 1) % segments], c[(i + 1) % segments], c[i])) for a, c in zip(rings, rings[1:]) for i in range(segments)]
    faces += [bm.faces.new(rings[0][::-1])] + ([bm.faces.new(rings[-1])] if inside else [])
    bmesh.ops.recalc_face_normals(bm, faces=faces)
