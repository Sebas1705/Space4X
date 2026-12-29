"""Builds every ship, station and find of the game with Blender, from nothing but this file.

Usage: blender -b --factory-startup -P tools/models/build.py -- <output folder> [name ...]
A model has the parts hull, dark, paint, glow and window as materials; the game replaces them. Objects called turn_* rotate.
The nose points to +Y in Blender, which is -Z in Godot. <name>_far.glb is one light mesh for the galaxy map.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

PI = math.pi
MATERIALS = ("hull", "dark", "paint", "glow", "window", "stone", "crystal", "silk", "leaf", "hide", "basalt", "ember", "visor", "wing", "hind", "moth", "fur", "feast", "husk", "web", "lamp", "rind", "bark", "pelt", "weave", "eye", "gum")
PLATES = ("hull", "dark", "paint")  # their colours carry numbers for hull.gdshader
INKED = ("rind", "bark", "pelt", "weave", "eye", "gum", "silk")  # and these for flesh.gdshader, eye.gdshader and silk.gdshader


class Model:
    def __init__(self, name, seed):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        self.name, self.rng, self.objects = name, random.Random(seed), []
        self.materials = {m: bpy.data.materials.new(m) for m in MATERIALS}
        self.rig = None
        self.worn, self.chance = bpy.data.materials.new("worn"), random.Random(seed * 7 + 1)

    def add(self, bm, material, bevel=0.012, mirror=False, parent=None, name=None):
        """Turns a bmesh into an object. mirror also builds the other side of the ship."""
        if mirror:
            other = bmesh.ops.duplicate(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:])["geom"]
            for v in other:
                if isinstance(v, bmesh.types.BMVert):
                    v.co.x = -v.co.x
            bmesh.ops.reverse_faces(bm, faces=[f for f in other if isinstance(f, bmesh.types.BMFace)])
        mesh = bpy.data.meshes.new(name or material)
        bm.to_mesh(mesh)
        bm.free()
        o = bpy.data.objects.new(name or material, mesh)
        bpy.context.collection.objects.link(o)
        mesh.materials.append(self.materials[material])
        if bevel:
            b = o.modifiers.new("bevel", "BEVEL")
            b.width, b.segments, b.limit_method, b.angle_limit, b.harden_normals = bevel, 2, "ANGLE", 0.6, True
        for p in mesh.polygons:
            p.use_smooth = True
        o.parent = parent
        self.objects.append(o)
        return o

    def pivot(self, name, at, rotation=(0, 0, 0)):
        e = bpy.data.objects.new("turn_" + name, None)
        bpy.context.collection.objects.link(e)
        e.location, e.rotation_euler = at, rotation
        return e

    def skeleton(self, bones):
        """Bones by name: where they begin, where they end, whose they are and how thick the flesh is around them. The game poses them by name."""
        data = bpy.data.armatures.new("rig")
        self.rig = bpy.data.objects.new("rig", data)
        bpy.context.collection.objects.link(self.rig)
        bpy.context.view_layer.objects.active = self.rig
        bpy.ops.object.mode_set(mode="EDIT")
        for name, (head, tail, parent, _) in bones.items():
            one = data.edit_bones.new(name)
            one.head, one.tail = head, tail
            one.parent = data.edit_bones[parent] if parent else None
        bpy.ops.object.mode_set(mode="OBJECT")
        self.bones = bones

    def bind(self, o, names, rounds=6):
        """Hangs an object from one bone, or lets several share it: the nearest pull the most, and what they pull is made smooth along the skin."""
        import numpy as np

        names = [names] if isinstance(names, str) else list(names)
        n = len(o.data.vertices)
        if len(names) == 1:
            o.vertex_groups.new(name=names[0]).add(range(n), 1, "REPLACE")
            return o
        co = np.empty(n * 3)
        o.data.vertices.foreach_get("co", co)
        co, pull = co.reshape(n, 3), np.empty((n, len(names)))
        for k, name in enumerate(names):
            a, b, thick = np.array(self.bones[name][0], float), np.array(self.bones[name][1], float), self.bones[name][3]
            t = np.clip(((co - a) @ (b - a)) / max(1e-9, (b - a) @ (b - a)), 0, 1)
            pull[:, k] = (np.linalg.norm(co - a - t[:, None] * (b - a), axis=1) / thick + .05) ** -5
        pull /= pull.sum(1, keepdims=True)
        edges = np.empty(len(o.data.edges) * 2, int)
        o.data.edges.foreach_get("vertices", edges)
        a, b = edges.reshape(-1, 2).T
        count = np.maximum(1, np.bincount(a, minlength=n) + np.bincount(b, minlength=n))[:, None]
        for _ in range(rounds):
            near = np.zeros_like(pull)
            np.add.at(near, a, pull[b])
            np.add.at(near, b, pull[a])
            pull = .5 * pull + .5 * near / count
        least = np.sort(pull, 1)[:, -min(4, len(names))][:, None]
        pull = np.where(pull >= least, pull, 0)
        pull /= pull.sum(1, keepdims=True)
        for k, name in enumerate(names):
            group = o.vertex_groups.new(name=name)
            for i in np.nonzero(pull[:, k] > .004)[0]:
                group.add([int(i)], float(pull[i, k]), "REPLACE")
        return o

    @staticmethod
    def ink(o, draw):
        """Two numbers for every point of a skin, from its place and its normal: how dark the pattern is and how pale the skin."""
        marks = o.data.attributes.new("ink", "FLOAT_VECTOR", "POINT")
        for v, m in zip(o.data.vertices, marks.data):
            g, p = draw(v.co, v.normal)
            m.vector = (0, min(1, max(0, g)), min(1, max(0, p)))
        return o

    def armour(self, bm, depth=0.02, rounds=2, longest=0.9):
        """Splits large faces into plates and raises or sinks some of them."""
        bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > longest], cuts=1, use_grid_fill=True)
        for _ in range(rounds):
            faces = [f for f in bm.faces if f.calc_area() > 0.05 and len(f.verts) == 4]
            self.rng.shuffle(faces)
            for f in faces[: len(faces) // 2]:
                if f.is_valid:
                    bmesh.ops.inset_individual(bm, faces=[f], thickness=min(0.04, f.calc_area() ** 0.5 * 0.1), depth=0)
                    bmesh.ops.translate(bm, verts=f.verts, vec=f.normal * self.rng.choice([depth, depth, -depth]))
        return bm

    def detail(self, count, span, scale=1.0):
        """Small machinery on the hull, always in line with the ship and the same on both sides."""
        trees, bm = self._hull_trees(), bmesh.new()
        for _ in range(count):
            y = self.rng.uniform(*span)
            side = self.rng.random() < 0.45
            if side:
                start, way = Vector((9, y, self.rng.uniform(-0.8, 0.8))), Vector((-1, 0, 0))
            else:
                up = self.rng.random() < 0.65
                start, way = Vector((self.rng.uniform(0, 1.6), y, 9 if up else -9)), Vector((0, 0, -1 if up else 1))
            hit = self._cast(trees, start, way)
            if hit is None:
                continue
            p, n = hit
            across = Vector((0, 1, 0)).cross(n)
            if across.length < 0.3:
                continue
            across.normalize()
            m = Matrix((across, n.cross(across), n)).transposed().to_4x4()
            for _ in range(self.rng.randint(1, 3)):  # little groups look designed, single boxes look scattered
                s = self.rng.choice([(0.05, 0.16, 0.035), (0.03, 0.26, 0.03), (0.09, 0.09, 0.045), (0.12, 0.05, 0.03), (0.02, 0.34, 0.022)])
                box(bm, (0, 0, 0), [x * scale for x in s], matrix=Matrix.Translation(p) @ m @ Matrix.Translation((self.rng.uniform(-0.1, 0.1) * scale, self.rng.uniform(-0.12, 0.12) * scale, 0)))
        self.add(bm, "hull", 0.004, mirror=True)

    def windows(self, decks, span, step=0.055, size=0.011, fill=0.55):
        """Rows of lights along the decks, seen from the side."""
        trees, bm = self._hull_trees(), bmesh.new()
        for z in decks:
            y, lit = span[0], True
            while y < span[1]:
                if self.rng.random() < 0.14:
                    lit = self.rng.random() < fill
                if lit:
                    hit = self._cast(trees, Vector((9, y, z)), Vector((-1, 0, 0)))
                    if hit is not None and abs(hit[1].x) > 0.5:
                        box(bm, hit[0], (size, size * 2.2, size))
                y += step
        self.add(bm, "window", 0, mirror=True)

    def engine(self, x, y, z, r, length=0.5):
        both = abs(x) > 0.01
        shell = bmesh.new()
        tube(shell, (x, y, z), [(0, r), (-length * 0.5, r * 1.05), (-length, r * 1.22), (-length, r * 1.05), (-length * 0.35, r * 0.82)], cap=False)
        self.add(shell, "dark", 0, mirror=both)
        fire = bmesh.new()
        tube(fire, (x, y, z), [(-length * 0.45, r * 0.84), (-length * 0.3, r * 0.3)], cap=True)
        self.add(fire, "glow", 0, mirror=both)
        for side in ((1, -1) if both else (1,)):  # where the game puts the flame; its size is the radius
            e = bpy.data.objects.new("flame", None)
            bpy.context.collection.objects.link(e)
            e.location, e.scale = (x * side, y - length, z), (r, r, r)

    def turret(self, x, y, z, k, down=False):
        for side in ((1, -1) if abs(x) > 0.01 else (1,)):
            e = self.pivot("gun", (x * side, y, z), (0, PI if down else 0, 0))
            body = loft([(-0.3 * k, 0, 0.13 * k, 0.24 * k, 0.12 * k, 0.6), (0.1 * k, 0, 0.14 * k, 0.26 * k, 0.14 * k, 0.6), (0.33 * k, 0, 0.11 * k, 0.16 * k, 0.08 * k, 0.6)])
            self.add(body, "hull", 0.01, parent=e)
            guns = bmesh.new()
            for s in (-1, 1):
                tube(guns, (s * 0.1 * k, 0.25 * k, 0.15 * k), [(0, 0.045 * k), (0.3 * k, 0.045 * k), (0.3 * k, 0.03 * k), (0.85 * k, 0.026 * k), (0.85 * k, 0.038 * k), (0.95 * k, 0.038 * k)], segments=10)
            self.add(guns, "dark", 0, parent=e)

    def _hull_trees(self):
        graph = bpy.context.evaluated_depsgraph_get()
        return [BVHTree.FromObject(o, graph) for o in self.objects if o.parent is None and o.data.materials[0].name == "hull"]

    @staticmethod
    def _cast(trees, start, way):
        hits = [h for h in (t.ray_cast(start, way) for t in trees) if h[0] is not None]
        if not hits:
            return None
        h = min(hits, key=lambda x: x[3])
        return h[0], h[1]

    def finish(self, folder, far=True, far_triangles=2600):
        """Joins what does not move, darkens the corners and writes the model, and also a light one for the map if it is a ship."""
        select(self.objects)
        for o in self.objects:  # the bevels are marked with a second material, to know later where paint wears off
            if o.data.materials[0].name in PLATES:
                o.data.materials.append(self.worn)
                for b in [x for x in o.modifiers if x.type == "BEVEL"]:
                    b.material = 1
        bpy.ops.object.convert(target="MESH")
        for o in self.objects:
            if o.data.materials[0].name in PLATES:
                self.wear(o)
        fixed = {}
        for o in list(self.objects):
            key = (o.parent.name if o.parent else "", o.data.materials[0].name)
            fixed.setdefault(key, []).append(o)
        self.objects = []
        for group in fixed.values():
            select(group)
            if len(group) > 1:
                bpy.ops.object.join()
            self.objects.append(bpy.context.view_layer.objects.active)
        self.shade()
        if self.rig:
            for o in self.objects:
                if o.vertex_groups:
                    one, two = o.data.uv_layers.new(name="rest"), o.data.uv_layers.new(name="deep")  # where each point was before it moved, so that no pattern slides
                    for loop in o.data.loops:
                        at = o.data.vertices[loop.vertex_index].co
                        one.data[loop.index].uv, two.data[loop.index].uv = (at.x, 1 - at.z), (at.y, 0)
                    o.parent = self.rig
                    o.modifiers.new("rig", "ARMATURE").object = self.rig
        triangles = sum(len(p.vertices) - 2 for o in self.objects for p in o.data.polygons)
        export(f"{folder}/{self.name}.glb", bool(self.rig))
        if not far:
            print(f"MODEL {self.name}: {triangles} triangles")
            return

        for e in [o for o in bpy.context.scene.objects if o.type == "EMPTY" and o.name.startswith("flame")]:
            bpy.data.objects.remove(e)
        for o in self.objects:
            world = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = world
        select(self.objects)
        bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active
        o.name = "far"
        bpy.ops.object.transform_apply()
        self.simplify(o, far_triangles)
        for e in [x for x in bpy.context.scene.objects if x.type == "EMPTY"]:
            bpy.data.objects.remove(e)
        export(f"{folder}/{self.name}_far.glb")
        print(f"MODEL {self.name}: {triangles} triangles")

    @staticmethod
    def simplify(o, triangles):
        """Wraps the ship in one closed skin, so that few triangles keep its outline, and takes the materials from the nearest original faces."""
        graph = bpy.context.evaluated_depsgraph_get()
        tree = BVHTree.FromObject(o, graph)
        names = [o.data.materials[p.material_index].name for p in o.data.polygons]
        colours = o.data.color_attributes["Col"].data
        light = [sum(colours[i].color[0] for i in p.loop_indices) / len(p.loop_indices) for p in o.data.polygons]
        r = o.modifiers.new("skin", "REMESH")
        r.mode, r.voxel_size = "VOXEL", max(o.dimensions) / 110
        bpy.ops.object.modifier_apply(modifier="skin")
        d = o.modifiers.new("fewer", "DECIMATE")
        d.ratio = min(1, triangles / sum(len(p.vertices) - 2 for p in o.data.polygons))
        bpy.ops.object.modifier_apply(modifier="fewer")
        mesh = o.data
        slots = {m.name: i for i, m in enumerate(mesh.materials)}
        for a in list(mesh.color_attributes):
            mesh.color_attributes.remove(a)
        paint = mesh.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        for p in mesh.polygons:
            at = tree.find_nearest(p.center)[2]
            p.material_index = slots["hull" if names[at] == "window" else names[at]]
            p.use_smooth = False
            for i in p.loop_indices:
                paint.data[i].color = (light[at], light[at], light[at], 1)

    def wear(self, o):
        """Marks the ridge of every bevel, where metal shines through, and gives each separate piece a number of its own."""
        mesh = o.data
        ridge = [True] * len(mesh.vertices)
        root = list(range(len(mesh.vertices)))

        def top(i):
            while root[i] != i:
                root[i] = root[root[i]]
                i = root[i]
            return i

        for p in mesh.polygons:
            first = top(p.vertices[0])
            for v in p.vertices:
                root[top(v)] = first
                if p.material_index == 0:
                    ridge[v] = False
            p.material_index = 0
        mesh.materials.pop(index=1)
        edge, piece, number = mesh.attributes.new("edge", "FLOAT", "POINT"), mesh.attributes.new("piece", "FLOAT", "POINT"), {}
        for i in range(len(mesh.vertices)):
            edge.data[i].value = float(ridge[i])
            piece.data[i].value = number.setdefault(top(i), self.chance.random())

    def shade(self):
        """Ambient occlusion in the colours of the corners: it gives depth without any texture."""
        scene = bpy.context.scene
        scene.render.engine, scene.cycles.samples = "CYCLES", 24
        scene.world = scene.world or bpy.data.worlds.new("w")
        scene.world.light_settings.distance = 0.7
        for o in self.objects:
            a = o.data.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
            o.data.color_attributes.active_color = a
        for o in self.objects:
            if o.data.materials[0].name in ("glow", "window"):
                for c in o.data.color_attributes[0].data:
                    c.color = (1, 1, 1, 1)
                continue
            inked = o.data.materials[0].name in INKED and "ink" in o.data.attributes
            if inked and o.data.materials[0].name in ("eye", "silk"):
                for loop in o.data.loops:
                    v = o.data.attributes["ink"].data[loop.vertex_index].vector
                    o.data.color_attributes["Col"].data[loop.index].color = (1, v[1], v[2], 1)
                continue
            select([o])
            bpy.ops.object.bake(type="AO", target="VERTEX_COLORS")
            if inked:
                colours, marks = o.data.color_attributes["Col"].data, o.data.attributes["ink"].data
                for loop in o.data.loops:
                    v = marks[loop.vertex_index].vector
                    colours[loop.index].color = (colours[loop.index].color[0], v[1], v[2], 1)
            if o.data.materials[0].name in PLATES and not self.name.endswith("_far"):  # red: how open the corner is, green: worn edge, blue: which piece
                colours, edge, piece = o.data.color_attributes["Col"].data, o.data.attributes["edge"].data, o.data.attributes["piece"].data
                for i, loop in enumerate(o.data.loops):
                    colours[i].color = (colours[i].color[0], edge[loop.vertex_index].value, piece[loop.vertex_index].value, 1)


def select(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def export(path, rest=False):
    bpy.ops.export_scene.gltf(filepath=path, export_apply=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_texcoords=rest, export_materials="EXPORT")


def box(bm, centre, size, matrix=None, taper=1.0):
    m = matrix if matrix is not None else Matrix.Translation(centre)
    verts = bmesh.ops.create_cube(bm, size=1)["verts"]
    for v in verts:
        k = taper if v.co.y > 0 else 1
        v.co = m @ Vector((v.co.x * size[0] * k, v.co.y * size[1], v.co.z * size[2] * k))


def loft(sections, bm=None):
    """A hull from eight-sided sections: y, centre x, centre z, half width, half height, how square the corners are."""
    bm, rings = bm or bmesh.new(), []
    for y, x, z, w, h, c in sections:
        ring = [(w, -h * c), (w, h * c), (w * c, h), (-w * c, h), (-w, h * c), (-w, -h * c), (-w * c, -h), (w * c, -h)]
        rings.append([bm.verts.new((x + px, y, z + pz)) for px, pz in ring])
    faces = [bm.faces.new((a[i], a[(i + 1) % 8], b[(i + 1) % 8], b[i])) for a, b in zip(rings, rings[1:]) for i in range(8)]
    faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return bm


def tube(bm, at, profile, segments=28, cap=True, axis="Y"):
    """A turned body along +Y (or Z) from pairs of distance and radius."""
    rings = []
    for d, r in profile:
        ring = []
        for i in range(segments):
            a = 2 * PI * i / segments
            p = (math.cos(a) * r, d, math.sin(a) * r) if axis == "Y" else (math.cos(a) * r, math.sin(a) * r, d)
            ring.append(bm.verts.new((at[0] + p[0], at[1] + p[1], at[2] + p[2])))
        rings.append(ring)
    faces = [bm.faces.new((a[i], a[(i + 1) % segments], b[(i + 1) % segments], b[i])) for a, b in zip(rings, rings[1:]) for i in range(segments)]
    if cap:
        faces += [bm.faces.new(rings[0][::-1]), bm.faces.new(rings[-1])]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return bm


def ring(bm, radius, w, h, segments=48, start=0.0, end=2 * PI, axis="Z", centre=(0, 0, 0), taper=0.0):
    """A band with a rectangular section, whole or only an arc of it."""
    whole, sections = end - start > 2 * PI - 0.01, []
    n = segments if whole else segments + 1
    for i in range(n):
        t = i / segments
        a, k = start + (end - start) * t, 1 - taper * abs(2 * t - 1) ** 2
        s = []
        for dr, dz in ((-w, -h), (w, -h), (w, h), (-w, h)):
            r, z = radius + dr * k, dz * k
            p = {"Z": (math.cos(a) * r, math.sin(a) * r, z), "Y": (math.cos(a) * r, z, math.sin(a) * r)}[axis]
            s.append(bm.verts.new([c + q for c, q in zip(centre, p)]))
        sections.append(s)
    faces = []
    for i in range(segments):
        a, b = sections[i], sections[(i + 1) % n]
        faces += [bm.faces.new((a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j])) for j in range(4)]
    if not whole:
        faces += [bm.faces.new(sections[0][::-1]), bm.faces.new(sections[-1])]
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return bm


# ---- warships: each one looks like its name ----------------------------------------------------------------------------------


def needle(m):
    """Fast and thin: a long lance with two drives held away from it."""
    m.add(m.armour(loft([(-2.4, 0, 0, .3, .26, .6), (-1.9, 0, 0, .42, .34, .6), (-.6, 0, .02, .36, .3, .6), (-.4, 0, 0, .26, .22, .6), (.0, 0, 0, .3, .24, .6), (2.2, 0, -.02, .17, .13, .6), (4.4, 0, -.04, .04, .035, .6)])), "hull", mirror=False)
    m.add(m.armour(loft([(-2.7, 1.05, -.05, .17, .22, .55), (-1.2, 1.05, -.05, .21, .26, .55), (-.2, 1.0, -.05, .13, .15, .55), (.5, .95, -.05, .03, .04, .55)])), "hull", mirror=True)
    wing = loft([(-1.9, 0, 0, .7, .05, .8), (-1.0, 0, 0, .72, .06, .8), (-.7, 0, 0, .5, .03, .8)])
    bmesh.ops.translate(wing, verts=wing.verts, vec=(.55, 0, -.02))
    m.add(wing, "hull", .008, mirror=True)
    fins = bmesh.new()
    box(fins, (0, 0, 0), (.035, .9, .75), matrix=Matrix.Translation((1.12, -2.1, .3)) @ Matrix.Rotation(.25, 4, "Y"), taper=.55)
    box(fins, (0, 0, 0), (.03, .6, .5), matrix=Matrix.Translation((1.12, -2.1, -.36)) @ Matrix.Rotation(-.25, 4, "Y"), taper=.55)
    m.add(fins, "paint", .01, mirror=True)
    stripe = bmesh.new()
    box(stripe, (.21, 1.0, .12), (.09, 1.3, .03), taper=.6)
    m.add(stripe, "paint", .006, mirror=True)
    m.add(loft([(-1.7, 0, .36, .16, .1, .6), (-1.0, 0, .4, .18, .12, .6), (-.6, 0, .3, .1, .05, .6)]), "dark", .012)
    guns = bmesh.new()
    tube(guns, (.12, 1.6, -.16), [(0, .035), (1.5, .03), (1.5, .042), (1.75, .042)], segments=12)
    m.add(guns, "dark", 0, mirror=True)
    m.detail(170, (-2.3, 1.8), .75)
    m.windows((.02, .1, -.08), (-1.8, 1.2))
    m.engine(1.05, -2.7, -.05, .19)
    m.engine(0, -2.4, 0, .2, .35)


def arc(m):
    """A bow drawn around one long gun."""
    bow = bmesh.new()
    ring(bow, 2.0, .24, .15, segments=40, start=-.42, end=PI + .42, centre=(0, -1.0, 0), taper=.72)
    m.add(m.armour(bow, .02, 1, .5), "hull")
    edge = bmesh.new()
    ring(edge, 2.2, .045, .07, segments=40, start=-.1, end=PI + .1, centre=(0, -1.0, 0), taper=.5)
    m.add(edge, "paint", .008)
    m.add(m.armour(loft([(-3.0, 0, 0, .42, .36, .6), (-2.3, 0, 0, .56, .46, .6), (-1.0, 0, .02, .5, .42, .6), (-.8, 0, 0, .36, .3, .6), (.3, 0, 0, .34, .28, .6), (.6, 0, 0, .44, .36, .6), (1.3, 0, 0, .3, .26, .6)])), "hull")
    for y, w in ((-1.6, 1.75), (.35, 1.45)):
        spar = loft([(y - .28, w / 2 + .1, 0, w / 2, .07, .7), (y + .22, w / 2 + .1, 0, w / 2, .06, .7)])
        m.add(spar, "hull", .01, mirror=True)
    gun = bmesh.new()
    tube(gun, (0, 1.2, 0), [(0, .2), (.5, .2), (.5, .13), (2.4, .11), (2.4, .17), (2.75, .17), (2.75, .09), (2.3, .08)], segments=20, cap=False)
    m.add(gun, "dark", 0)
    coils = bmesh.new()
    for i in range(6):
        tube(coils, (0, 1.85 + i * .28, 0), [(0, .155), (.07, .155)], segments=20)
    m.add(coils, "hull", .006)
    charge = bmesh.new()
    for i in range(5):
        tube(charge, (0, 1.97 + i * .28, 0), [(0, .13), (.1, .13)], segments=20)
    m.add(charge, "glow", 0)
    m.add(loft([(-2.4, 0, .52, .2, .14, .6), (-1.6, 0, .56, .24, .17, .6), (-1.2, 0, .46, .12, .07, .6)]), "dark", .012)
    m.turret(.0, -.35, .29, .8)
    m.turret(1.62, .2, .14, .55)
    m.detail(240, (-2.9, 1.0), .85)
    m.windows((.0, .12, -.14, .24), (-2.7, 1.1))
    m.engine(.24, -3.0, 0, .2)
    m.engine(1.98, -1.75, 0, .13, .35)


def aegis(m):
    """The wall: a heavy hull behind plates of armour that stand off from it."""
    m.add(m.armour(loft([(-3.3, 0, 0, .8, .55, .6), (-2.5, 0, 0, 1.0, .74, .6), (-.5, 0, 0, 1.02, .76, .6), (-.3, 0, 0, .8, .58, .6), (.2, 0, 0, .8, .58, .6), (.4, 0, 0, .95, .7, .6), (1.9, 0, -.02, .8, .58, .6), (2.7, 0, -.05, .45, .34, .6)]), .03, 1), "hull")
    for y, length, reach in ((-2.0, 1.7, 1.42), (.0, 1.8, 1.5), (1.75, 1.3, 1.24)):  # shields on both sides
        plate = loft([(y - length / 2, 0, 0, .06, .62, .55), (y - length / 2 + .25, 0, 0, .09, .86, .6), (y + length / 2 - .25, 0, 0, .09, .86, .6), (y + length / 2, 0, 0, .06, .56, .55)])
        bmesh.ops.rotate(plate, verts=plate.verts, matrix=Matrix.Rotation(-.12, 3, "Y"))
        bmesh.ops.translate(plate, verts=plate.verts, vec=(reach, 0, .05))
        m.add(m.armour(plate, .018, 1, 1.2), "hull", .014, mirror=True)
        band = bmesh.new()
        box(band, (0, 0, 0), (.03, length * .5, .16), matrix=Matrix.Translation((reach + .13, y, .32)) @ Matrix.Rotation(-.12, 4, "Y"))
        m.add(band, "paint", .008, mirror=True)
        struts = bmesh.new()
        for dy in (-.4, .4):
            tube(struts, (0, 0, 0), [(0, .05), (.7, .05)], segments=10)
            fresh = struts.verts[-20:]
            bmesh.ops.rotate(struts, verts=fresh, matrix=Matrix.Rotation(-PI / 2, 3, "Z"))
            bmesh.ops.translate(struts, verts=fresh, vec=(reach - .75, y + dy * length * .7, 0))
        m.add(struts, "dark", 0, mirror=True)
    prow = loft([(2.75, 0, -.05, .85, .72, .55), (2.95, 0, -.05, .95, .82, .55), (3.15, 0, -.05, .7, .6, .5)])
    m.add(m.armour(prow, .025, 1, .6), "hull", .02)
    emitter = bmesh.new()
    tube(emitter, (0, 3.12, -.05), [(0, .3), (.1, .3), (.14, .22)], segments=28)
    m.add(emitter, "glow", 0)
    m.add(m.armour(loft([(-2.6, 0, .9, .38, .2, .6), (-1.6, 0, .95, .42, .26, .6), (-1.0, 0, .82, .24, .12, .6)]), .02, 1), "hull")
    m.add(loft([(-2.2, 0, 1.22, .24, .08, .7), (-1.6, 0, 1.24, .28, .09, .7), (-1.4, 0, 1.18, .18, .05, .7)]), "dark", .012)
    masts = bmesh.new()
    for x, y, h in ((.12, -2.3, .8), (-.14, -2.4, .55)):
        tube(masts, (x, y, 1.2), [(0, .014), (h, .008)], segments=8, axis="Z")
    m.add(masts, "dark", 0)
    m.turret(0, 1.15, .66, 1.0)
    m.turret(0, .05, .56, .85)
    m.turret(.0, .9, -.68, .95, down=True)
    m.turret(.62, -.9, .7, .6)
    m.detail(330, (-3.2, 2.4))
    m.windows((-.25, -.1, .05, .22, .92, 1.02), (-3.0, 2.4))
    for x, z in ((.4, .18), (.4, -.24)):
        m.engine(x, -3.3, z, .24, .55)


# ---- civilians and structures ------------------------------------------------------------------------------------------------


def explorer(m):
    """A small ship behind large instruments, with a ring that turns."""
    m.add(m.armour(loft([(-1.6, 0, 0, .26, .24, .6), (-1.1, 0, 0, .34, .3, .6), (-.2, 0, 0, .28, .26, .6), (.9, 0, 0, .24, .22, .6), (1.4, 0, 0, .12, .11, .6)])), "hull")
    e = m.pivot("ring", (0, -.1, 0))
    r = bmesh.new()
    ring(r, 1.0, .09, .15, 48, axis="Y")
    m.add(m.armour(r, .012, 1, .5), "hull", .01, parent=e)
    spokes = bmesh.new()
    for i in range(3):
        box(spokes, (0, 0, 0), (1.85, .06, .05), matrix=Matrix.Rotation(i * PI / 3, 4, "Y"))
    m.add(spokes, "dark", .006, parent=e)
    lights = bmesh.new()
    for i in range(48):
        if i % 4:
            box(lights, (0, 0, 0), (.02, .05, .02), matrix=Matrix.Rotation(i * PI / 24, 4, "Y") @ Matrix.Translation((1.095, 0, 0)))
    m.add(lights, "window", 0, parent=e)
    dish = m.pivot("dish", (0, 1.0, .3))
    d = bmesh.new()
    tube(d, (0, .32, .32), [(0, .05), (.03, .22), (.12, .42), (.22, .52), (.2, .5), (.09, .4), (.015, .05)], cap=False)
    m.add(d, "hull", 0, parent=dish)
    horn = bmesh.new()
    tube(horn, (0, .34, .32), [(0, .02), (.34, .015), (.34, .04), (.4, .04)], segments=12)
    m.add(horn, "dark", 0, parent=dish)
    mast = bmesh.new()
    tube(mast, (0, 1.05, .15), [(0, .04), (.38, .03)], segments=10, axis="Z")
    tube(mast, (0, 1.3, 0), [(0, .03), (1.0, .008)], segments=10)
    m.add(mast, "dark", 0)
    panels = bmesh.new()
    for y in (-1.25, -.82):
        box(panels, (1.0, y, 0), (1.3, .36, .02))
    m.add(panels, "dark", .004, mirror=True)
    band = bmesh.new()
    box(band, (.26, .5, .1), (.06, .6, .1))
    m.add(band, "paint", .006, mirror=True)
    m.detail(90, (-1.5, 1.0), .6)
    m.windows((.02, .1), (-1.0, .9))
    m.engine(.12, -1.6, 0, .11, .25)


def freighter(m):
    """A spine full of containers with a small bridge in front."""
    m.add(m.armour(loft([(1.5, 0, .1, .34, .3, .6), (2.0, 0, .12, .4, .36, .6), (2.5, 0, .05, .24, .22, .6)]), .015, 1), "hull")
    m.add(m.armour(loft([(-2.6, 0, 0, .46, .4, .6), (-1.9, 0, 0, .5, .44, .6), (-1.6, 0, 0, .3, .28, .6)]), .02, 1), "hull")
    truss = bmesh.new()
    for x in (-.09, .09):
        for z in (-.09, .09):
            box(truss, (x, 0, z), (.035, 3.4, .035))
    for i in range(12):
        box(truss, (0, -1.6 + i * .28, 0), (.22, .03, .22))
    m.add(truss, "dark", 0)
    boxes = {"hull": bmesh.new(), "paint": bmesh.new(), "dark": bmesh.new()}
    for i in range(5):
        for x in (-.36, .36):
            for z in (-.31, .31):
                if m.rng.random() < .9:
                    box(boxes[m.rng.choice(["hull", "hull", "paint", "dark"])], (x, -1.25 + i * .6, z), (.44, .54, .4))
    for k, b in boxes.items():
        m.add(b, k, .012)
    m.detail(60, (-2.5, 2.3), .6)
    m.windows((.15, .25), (1.55, 2.4), .05)
    m.engine(.22, -2.6, 0, .17, .3)


def station(m):
    """A port in orbit: a turning ring for the people and still arms for the ships."""
    core = bmesh.new()
    tube(core, (0, 0, -1.7), [(0, .12), (.25, .34), (.8, .38), (.9, .3), (1.3, .3), (1.4, .46), (2.1, .46), (2.2, .3), (2.7, .3), (2.85, .42), (3.2, .36), (3.4, .14)], segments=24, axis="Z")
    m.add(m.armour(core, .012, 1, .6), "hull", .008)
    e = m.pivot("ring", (0, 0, .05))
    r = bmesh.new()
    ring(r, 1.9, .16, .2, 72)
    m.add(m.armour(r, .015, 1, .5), "hull", .01, parent=e)
    band = bmesh.new()
    ring(band, 1.9, .175, .045, 72)
    m.add(band, "paint", 0, parent=e)
    spokes = bmesh.new()
    for i in range(3):
        box(spokes, (0, 0, 0), (3.5, .14, .1), matrix=Matrix.Rotation(i * PI / 3, 4, "Z"))
    m.add(spokes, "dark", .01, parent=e)
    lights = bmesh.new()
    for z in (.1, -.1):
        for i in range(180):
            if m.rng.random() < .62:
                box(lights, (0, 0, 0), (.014, .03, .02), matrix=Matrix.Rotation(i * PI / 90, 4, "Z") @ Matrix.Translation((2.068, 0, z)))
    m.add(lights, "window", 0, parent=e)
    arms = bmesh.new()
    for i in range(4):
        q = Matrix.Rotation(i * PI / 2 + PI / 4, 4, "Z") @ Matrix.Translation((0, 0, -1.15))
        box(arms, (0, 0, 0), (1.9, .12, .1), matrix=q @ Matrix.Translation((.95, 0, 0)))
        box(arms, (0, 0, 0), (.3, .5, .16), matrix=q @ Matrix.Translation((1.85, 0, 0)))
    m.add(arms, "hull", .01)
    sails = bmesh.new()
    for i in range(2):
        for k in range(4):
            box(sails, (0, 0, 0), (.6, .5, .015), matrix=Matrix.Rotation(i * PI, 4, "Z") @ Matrix.Translation((.75 + k * .64, 0, 1.45)))
    m.add(sails, "dark", .003)
    beacon = bmesh.new()
    tube(beacon, (0, 0, 1.7), [(0, .03), (.6, .01)], segments=8, axis="Z")
    m.add(beacon, "dark", 0)
    tip = bmesh.new()
    tube(tip, (0, 0, -1.78), [(0, .1), (.1, .13)], segments=16, axis="Z")
    m.add(tip, "glow", 0)


def yard(m):
    """The frame in which ships grow."""
    frame = bmesh.new()
    for x in (-1.5, 1.5):
        for z in (-1.0, 1.0):
            box(frame, (x, 0, z), (.12, 7.2, .12))
    for i in range(7):
        y = -3.5 + i * 7 / 6
        for z in (-1.0, 1.0):
            box(frame, (0, y, z), (3.1, .08, .1))
        for x in (-1.5, 1.5):
            box(frame, (x, y, 0), (.1, .08, 2.1))
    m.add(frame, "hull", .008)
    stripes = bmesh.new()
    for i in range(0, 7, 2):
        for x in (-1.56, 1.56):
            box(stripes, (x, -3.5 + i * 7 / 6, 0), (.03, .16, 1.2))
    m.add(stripes, "paint", 0)
    lamps = bmesh.new()
    for i in range(7):
        for x in (-1.3, 1.3):
            box(lamps, (x, -3.5 + i * 7 / 6 + .06, .93), (.16, .03, .03))
    m.add(lamps, "window", 0)
    for i, z in enumerate((1.0, -1.0)):
        e = m.pivot("crane", (0, 0, z))
        crane = bmesh.new()
        box(crane, (0, 0, 0), (2.9, .22, .16))
        box(crane, (.5, 0, -.3 * z), (.1, .1, .5))
        m.add(crane, "dark", .01, parent=e)


# ---- finds: nobody knows who made them ---------------------------------------------------------------------------------------


def shift(bm, matrix):
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts[:])
    return bm


def wreck(m):
    """A warship broken in two, with its ribs open and its pieces still around it."""
    halves = ((Matrix.Translation((.35, 1.15, .22)) @ Matrix.Rotation(.32, 4, "Z") @ Matrix.Rotation(.5, 4, "Y"), 1), (Matrix.Translation((-.2, -.85, -.1)) @ Matrix.Rotation(-.14, 4, "Z"), -1))
    for at, way in halves:
        body = loft([(.12 * way, 0, 0, .52, .36, .55), (.7 * way, 0, 0, .56, .38, .55), (1.4 * way, 0, 0, .46, .33, .55), (2.0 * way, 0, -.03, .22 if way > 0 else .42, .16 if way > 0 else .32, .55)])
        torn = [f for f in body.faces if all(abs(v.co.y) < .13 for v in f.verts)]
        bmesh.ops.delete(body, geom=torn, context="FACES_ONLY")
        m.armour(body, .03, 2, .5)
        gone = [f for f in body.faces if abs(f.calc_center_median().y) < 1.0 and m.rng.random() < .30]  # plates that flew away
        bmesh.ops.delete(body, geom=gone, context="FACES")
        m.add(shift(body, at), "hull", 0)
        ribs = bmesh.new()
        for i in range(7):
            ring(ribs, .30 + .10 * (i % 2), .02, .02, 20, axis="Y", centre=(0, (.0 + i * .2) * way, 0))
        for i in range(6):
            a = i * PI / 3
            box(ribs, (.36 * math.cos(a), .55 * way, .27 * math.sin(a)), (.03, 1.3 + .5 * m.rng.random(), .03))
        for i in range(9):  # beams that stick out of the wound
            a, l = m.rng.uniform(0, 2 * PI), m.rng.uniform(.2, .6)
            box(ribs, (0, 0, 0), (.025, l, .025), matrix=Matrix.Translation((.33 * math.cos(a), -.05 * way, .24 * math.sin(a))) @ Matrix.Rotation(m.rng.uniform(-.7, .7), 4, "X") @ Matrix.Rotation(m.rng.uniform(-.7, .7), 4, "Z"))
        m.add(shift(ribs, at), "dark", 0)
        core = bmesh.new()
        tube(core, (0, .3 * way, 0), [(0, .07), (.5 * way, .05)], segments=10)
        m.add(shift(core, at), "glow" if way < 0 else "dark", 0)
        stripe = bmesh.new()
        box(stripe, (0, 1.25 * way, .335), (.5, .12, .03))
        m.add(shift(stripe, at), "paint", 0)
    for k in range(5):
        e = m.pivot(f"piece{k}", (m.rng.uniform(-1.1, 1.1), m.rng.uniform(-.6, .7), m.rng.uniform(-.8, .8)), (m.rng.uniform(0, 3), m.rng.uniform(0, 3), 0))
        bits = bmesh.new()
        for _ in range(3):
            box(bits, (0, 0, 0), (m.rng.uniform(.1, .32), m.rng.uniform(.1, .3), .03), matrix=Matrix.Translation((m.rng.uniform(-.15, .15), m.rng.uniform(-.15, .15), m.rng.uniform(-.1, .1))) @ Matrix.Rotation(m.rng.uniform(0, 3), 4, "X"))
        m.add(bits, "hull", .006, parent=e)


def relic(m):
    """Broken rings of stone around a pillar that still has light in its signs."""
    pillar = bmesh.new()
    tube(pillar, (0, 0, -1.5), [(0, .02), (.35, .2), (.6, .26), (.75, .2), (2.25, .2), (2.4, .26), (2.65, .2), (3.0, .02)], segments=6, axis="Z")
    m.add(m.armour(pillar, .02, 1, .4), "stone", .01)
    signs = bmesh.new()
    for i in range(6):
        for k in range(9):
            if m.rng.random() < .75:
                box(signs, (0, 0, 0), (.012, .035 + .07 * m.rng.random(), .02 + .05 * m.rng.random()), matrix=Matrix.Rotation((i + .5) * PI / 3, 4, "Z") @ Matrix.Translation((.178, m.rng.uniform(-.02, .02), -.62 + k * .155)))
    m.add(signs, "glow", 0)
    for k, (radius, arcs, tilt) in enumerate(((1.0, ((.2, 2.6), (3.0, 5.6)), .25), (1.55, ((.6, 2.2), (2.5, 3.6), (4.2, 5.9)), -.35))):
        e = m.pivot(f"ring{k}", (0, 0, 0), (tilt, tilt * .6, 0))
        for a, b in arcs:
            stone = bmesh.new()
            ring(stone, radius, .09, .13, max(8, int((b - a) * 12)), a, b)
            m.add(m.armour(stone, .018, 2, .3), "stone", .008, parent=e)
        lamps = bmesh.new()
        for a, b in arcs:
            for i in range(int((b - a) * 7)):
                if m.rng.random() < .8:
                    box(lamps, (0, 0, 0), (.012, .05, .11), matrix=Matrix.Rotation(a + .1 + i / 7, 4, "Z") @ Matrix.Translation((radius + .098, 0, 0)))
        m.add(lamps, "glow", 0, parent=e)
    e = m.pivot("piece", (0, 0, 0))
    chips = bmesh.new()
    for _ in range(14):
        a, r, s = m.rng.uniform(0, 2 * PI), m.rng.uniform(1.0, 1.9), m.rng.uniform(.03, .11)
        box(chips, (0, 0, 0), (s, s * 1.5, s * .8), matrix=Matrix.Translation((r * math.cos(a), r * math.sin(a), m.rng.uniform(-.5, .5))) @ Matrix.Rotation(a * 3, 4, (1, 1, .3)))
    m.add(chips, "stone", .006, parent=e)


def probe(m):
    """A machine that somebody sent here a very long time ago: a drum, a wide dish and long arms."""
    drum = bmesh.new()
    tube(drum, (0, -.5, 0), [(0, .2), (.08, .42), (.75, .42), (.85, .3), (1.0, .3)], segments=12)
    m.add(m.armour(drum, .02, 2, .3), "hull", .008)
    dish = bmesh.new()
    tube(dish, (0, .5, 0), [(0, .12), (.06, .5), (.2, .86), (.38, 1.1), (.40, 1.1), (.24, .84), (.10, .48), (.05, .1)], segments=40)
    m.add(dish, "hull", 0)
    ribs = bmesh.new()
    for i in range(12):
        box(ribs, (0, 0, 0), (.02, .03, .62), matrix=Matrix.Rotation(i * PI / 6, 4, "Y") @ Matrix.Translation((0, .67, .78)) @ Matrix.Rotation(-.42, 4, "X"))
    for i in range(3):
        box(ribs, (0, 0, 0), (.02, .02, 1.15), matrix=Matrix.Rotation(i * 2 * PI / 3, 4, "Y") @ Matrix.Translation((0, 1.05, .5)) @ Matrix.Rotation(-1.02, 4, "X"))
    m.add(ribs, "dark", 0)
    eye = bmesh.new()
    tube(eye, (0, 1.28, 0), [(0, .03), (.03, .09), (.12, .09), (.16, .04)], segments=16)
    m.add(eye, "glow", 0)
    for i, (a, l) in enumerate(((.4, 2.6), (2.5, 1.9), (4.4, 2.2))):
        arm = bmesh.new()
        q = Matrix.Rotation(a, 4, "Y") @ Matrix.Translation((0, -.1, .4))
        for x, y in ((-.04, -.04), (.04, -.04), (0, .05)):
            box(arm, (0, 0, 0), (.014, .014, l), matrix=q @ Matrix.Translation((x, y, l / 2)))
        for k in range(int(l / .16)):
            box(arm, (0, 0, 0), (.1, .012, .012), matrix=q @ Matrix.Translation((0, 0, k * .16)) @ Matrix.Rotation(k * 1.05, 4, "Z"))
        m.add(arm, "dark", 0)
        head = bmesh.new()
        box(head, (0, 0, 0), (.2, .16, .24), matrix=q @ Matrix.Translation((0, 0, l)))
        m.add(m.armour(head, .012, 1, .2), "paint" if i == 0 else "hull", .008)
    lamps = bmesh.new()
    for i in range(12):
        box(lamps, (0, 0, 0), (.06, .02, .015), matrix=Matrix.Rotation(i * PI / 6 + .26, 4, "Y") @ Matrix.Translation((0, .05, .415)))
    m.add(lamps, "window", 0)


def crystal(m):
    """Crystals that grow out of a rock."""
    rock = bmesh.new()
    bmesh.ops.create_icosphere(rock, subdivisions=4, radius=.8)
    lumps = [(Vector([m.rng.gauss(0, 1) for _ in range(3)]).normalized(), m.rng.uniform(.5, .86)) for _ in range(22)]
    for v in rock.verts:  # flat cuts make a rock out of a ball
        for n, d in lumps:
            over = v.co.dot(n) - d * .8
            if over > 0:
                v.co -= n * over * .92
        v.co.z *= .72
    m.add(rock, "stone", 0)
    big, thin = bmesh.new(), bmesh.new()
    for i in range(46):
        way = Vector((m.rng.gauss(0, .75), m.rng.gauss(0, .75), abs(m.rng.gauss(.7, .5)) * (1 if i % 6 else -1))).normalized()
        l, r = m.rng.uniform(.5, 1.0) * (1.75 if i < 7 else .8), m.rng.uniform(.05, .10) * (1.8 if i < 7 else 1)
        q = Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4()
        at = Matrix.Translation(way * .38) @ q @ Matrix.Rotation(m.rng.uniform(0, 1), 4, "Z")
        shard = bmesh.new()
        tube(shard, (0, 0, 0), [(0, r * .8), (l * .8, r), (l, r * .12)], segments=6, axis="Z")
        shift(shard, at)
        mesh = bpy.data.meshes.new("shard")
        shard.to_mesh(mesh)
        shard.free()
        big.from_mesh(mesh)
        if i < 16:
            tube_at = bmesh.new()
            tube(tube_at, (0, 0, 0), [(.1, r * .16), (l * .72, r * .10)], segments=5, axis="Z")
            shift(tube_at, at)
            tube_at.to_mesh(mesh)
            tube_at.free()
            thin.from_mesh(mesh)
    o = m.add(big, "crystal", 0)
    for p in o.data.polygons:
        p.use_smooth = False
    m.add(thin, "glow", 0)


# ---- the great work ----------------------------------------------------------------------------------------------------------


def threshold(m):
    """One of the forty pieces of the ring around a star. Its origin is the middle of the ring, whose radius is 11, so every piece only needs a turn."""
    r, half = 11.0, PI / 40
    inside = half * .97

    def turned(bm, at, centre, size, tilt=0.0, taper=1.0):
        box(bm, (0, 0, 0), size, matrix=Matrix.Rotation(at, 4, "Z") @ Matrix.Translation(centre) @ Matrix.Rotation(tilt, 4, "Y"), taper=taper)

    keel = bmesh.new()
    ring(keel, r, .34, .15, segments=6, start=-inside, end=inside)
    for z in (-.46, .46):
        ring(keel, r + .12, .16, .07, segments=6, start=-inside, end=inside)
        for v in keel.verts[-28:]:
            v.co.z += z
    m.add(m.armour(keel, .022, 3, .35), "hull", .008)
    ribs = bmesh.new()
    for i in range(7):
        a = -inside + (i + .5) * 2 * inside / 7
        for z in (-1, 1):
            turned(ribs, a, (r + .06, 0, z * .30), (.12, .07, .36))
        turned(ribs, a, (r + .42, 0, 0), (.22, .06, .95))
    for s in (-1, 1):  # the joints between two pieces
        turned(ribs, s * half * .93, (r, 0, 0), (1.05, .16, .52))
    m.add(ribs, "dark", .008)
    towers = bmesh.new()
    for a, z, l in ((-half * .45, 1, 1.5), (half * .5, -1, 1.2)):
        turned(towers, a, (r + .20, 0, z * (.45 + l / 2)), (.26, .30, l), taper=.8)
        turned(towers, a + .012, (r + .20, 0, z * (.45 + l * .35)), (.46, .16, l * .5))
        turned(towers, a, (r + .20, 0, z * (.5 + l)), (.07, .07, .5))
    m.add(m.armour(towers, .015, 2, .5), "hull", .008)
    fins = bmesh.new()  # they drink the light of the star
    for s in (-1, 1):
        for i in range(4):
            turned(fins, (i - 1.5) * half * .46, (r - .62, 0, s * .34), (.62, .30, .025), tilt=s * .5)
    m.add(fins, "dark", .004)
    badge = bmesh.new()
    for a in (-half * .72, 0, half * .72):
        turned(badge, a, (r + .545, 0, 0), (.03, .34, .34))
        turned(badge, a, (r, 0, .165), (.40, .20, .03))
    m.add(badge, "paint", 0)
    thread = bmesh.new()
    ring(thread, r - .37, .035, .05, segments=6, start=-half, end=half)
    for z in (-.12, .12):
        ring(thread, r + .30, .02, .015, segments=6, start=-inside, end=inside, centre=(0, 0, z))
    m.add(thread, "glow", 0)
    lamps = bmesh.new()
    for i in range(15):
        a = -inside + (i + .5) * 2 * inside / 15
        for z in (-.46, .46):
            if m.rng.random() < .75:
                turned(lamps, a, (r + .29, 0, z), (.02, .05, .025))
    for a, z, l in ((-half * .45, 1, 1.5), (half * .5, -1, 1.2)):
        for i in range(int(l / .13)):
            for q in (-.07, .07):
                if m.rng.random() < .7:
                    turned(lamps, a + q / r, (r + .335, 0, z * (.55 + i * .13)), (.015, .05, .03))
    m.add(lamps, "window", 0)


SHIPS = (needle, arc, aegis, explorer, freighter, station, yard, threshold)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
FLEETS = __import__("fleets").fleets(sys.modules[__name__])
MODELS = {f.__name__: f for f in SHIPS + (wreck, relic, probe, crystal) + __import__("schools").schools(sys.modules[__name__]) + __import__("regions").regions(sys.modules[__name__]) + __import__("species").species(sys.modules[__name__]) + __import__("duskwings").duskwings(sys.modules[__name__]) + __import__("states").states(sys.modules[__name__]) + __import__("deals").deals(sys.modules[__name__]) + __import__("stories").stories(sys.modules[__name__]) + __import__("dwellers").dwellers(sys.modules[__name__]) + __import__("ends").ends(sys.modules[__name__]) + __import__("grounds").grounds(sys.modules[__name__]) + __import__("pasts").pasts(sys.modules[__name__]) + __import__("wrecks").wrecks(sys.modules[__name__]) + FLEETS}


def textures(folder):
    """Panels that repeat: a number for each plate, how deep its surface lies and dirt, and their normals."""
    import numpy as np

    n, rng = 1024, np.random.default_rng(3)
    height, tint = np.ones((n, n)), np.zeros((n, n))

    def split(x, y, w, h, depth):
        if depth == 0 or (depth < 4 and rng.random() < 0.18) or min(w, h) < 40:
            height[y : y + h, x : x + 2] = height[y : y + 2, x : x + w] = 0
            height[y + 2 : y + h, x + 2 : x + w] = 0.8 + 0.2 * rng.random()
            tint[y : y + h, x : x + w] = rng.random()
            if rng.random() < 0.35 and w > 50 and h > 50:
                for i in range(x + 10, x + w - 8, 14):
                    for j in (y + 8, y + h - 9):
                        height[j : j + 3, i : i + 3] = 0.5
            if rng.random() < 0.2 and w > 60 and h > 60:
                height[y + h // 3 : y + h * 2 // 3 : 6, x + w // 4 : x + w * 3 // 4] = 0.3
            return
        f = rng.uniform(0.3, 0.7)
        if w > h * rng.uniform(0.7, 1.3):
            c = int(w * f)
            split(x, y, c, h, depth - 1), split(x + c, y, w - c, h, depth - 1)
        else:
            c = int(h * f)
            split(x, y, w, c, depth - 1), split(x, y + c, w, h - c, depth - 1)

    split(0, 0, n, n, 8)
    fy, fx = np.meshgrid(np.fft.fftfreq(n) * n, np.fft.fftfreq(n) * n, indexing="ij")

    def noise(sx, sy):
        r = np.real(np.fft.ifft2(np.fft.fft2(rng.normal(size=(n, n))) * np.exp(-((fx / sx) ** 2) - (fy / sy) ** 2)))
        return r / r.std()

    dirt = np.clip(0.5 + 0.13 * noise(14, 14) + 0.10 * noise(60, 60) + 0.07 * noise(150, 6), 0, 1)
    dx, dy = (np.roll(height, -1, a) - np.roll(height, 1, a) for a in (1, 0))
    nz = 1 / np.sqrt(1 + (dx * 1.6) ** 2 + (dy * 1.6) ** 2)

    def save(name, r, g, b):
        image = bpy.data.images.new(name, n, n)
        image.colorspace_settings.name = "Non-Color"
        pixels = np.ones((n, n, 4), np.float32)
        pixels[..., 0], pixels[..., 1], pixels[..., 2] = r, g, b
        image.pixels = pixels.ravel()
        image.filepath_raw, image.file_format = f"{folder}/{name}.png", "PNG"
        image.save()

    save("panels_data", tint, np.clip(height, 0, 1), dirt)
    save("panels_normal", 0.5 - dx * 0.8 * nz, 0.5 - dy * 0.8 * nz, 0.5 + nz * 0.5)


if __name__ == "__main__":
    folder, *names = sys.argv[sys.argv.index("--") + 1 :]
    if not names or "textures" in names:
        textures(folder)
    for i, (name, build) in enumerate(MODELS.items()):
        if not names or name in names:
            model = Model(name, 11 + i)
            build(model)
            model.finish(folder, far=build in SHIPS + FLEETS, far_triangles=300 if build is threshold else 2600)
