"""Run with Blender in background mode. Units are centimetres in the composition."""

import bpy
from math import pi, cos, sin
from pathlib import Path

out = Path(__file__).resolve().parents[2] / "docs/videos/.cache"
bpy.ops.wm.read_factory_settings(use_empty=True)
colors = {}


def material(key):
    if key not in colors:
        m = bpy.data.materials.new(key)
        m.diffuse_color = [((int(key[i : i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 for i in (0, 2, 4)] + [1]
        m.roughness = 0.42
        colors[key] = m
    return colors[key]


def finish(o, name, color):
    o.name = name
    o.data.materials.append(material(color))
    for p in o.data.polygons:
        p.use_smooth = True
    o.modifiers.new("Soft normals", "WEIGHTED_NORMAL")


def slab(name, x, y, z, w, h, depth, r, color):
    # Rounded corners in the face plane, fine bevel along the edge.
    points = []
    for k, (a, b) in enumerate([(1, 1), (-1, 1), (-1, -1), (1, -1)]):
        for j in range(13):
            t = (k + j / 12) * pi / 2
            points.append((a * (w / 2 - r) + r * cos(t), b * (h / 2 - r) + r * sin(t)))
    n = len(points)
    verts = [(u, v, i * depth / 2) for i in (-1, 1) for u, v in points]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    o.location = x, y, z
    mod = o.modifiers.new("Rolled edge", "BEVEL")
    mod.width = min(depth * 0.32, 0.055, r * 0.42)
    mod.segments = 4
    mod.angle_limit = 0.7
    finish(o, name, color)


def export(name):
    bpy.ops.export_scene.gltf(filepath=str(out / (name + ".glb")), export_apply=True, export_format="GLB")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


ink, paper, sun = "1E2B3C", "FFF8E9", "F0603A"
for name, w, h, radius in [("phone", 3.6, 7.8, 0.32), ("browser", 12.8, 8, 0.18)]:
    slab("Frame", 0, 0, 0, w + 0.34, h + 0.34, 0.36, radius + 0.14, "405369")
    slab("Gasket", 0, 0, 0.165, w + 0.26, h + 0.26, 0.13, radius + 0.11, ink)
    if name == "phone":
        for y in [2.2, 1.35]:
            slab("Volume", -1.977, y, 0, 0.055, 0.52, 0.14, 0.023, "778597")
        slab("Power", 1.977, 1.3, 0, 0.055, 0.92, 0.14, 0.023, "778597")
    export(name)

slab("Binding", 0, 0, 0, 3.42, 3.05, 0.46, 0.34, ink)
slab("Pages", 0, 0, 0.21, 3.28, 2.92, 0.24, 0.3, paper)
slab("Month", 0, 1.02, 0.37, 3.3, 0.94, 0.14, 0.24, sun)
for x in [-1, 0, 1]:
    slab("Spiral", x, 1.42, 0.48, 0.21, 0.7, 0.2, 0.1, ink)
for y in [-0.87, -0.23]:
    for x in [-1.1, -0.37, 0.37, 1.1]:
        slab("Day", x, y, 0.38, 0.46, 0.42, 0.11, 0.15, "2F7A55" if x == 0.37 and y > -0.3 else "E9DCC4")
export("calendar")

bpy.ops.mesh.primitive_torus_add(major_radius=1.25, minor_radius=0.26, major_segments=80, minor_segments=32)
finish(bpy.context.object, "Ring", ink)
bpy.ops.mesh.primitive_uv_sphere_add(segments=56, ring_count=32, radius=0.77)
finish(bpy.context.object, "Sun", sun)
export("mark")
