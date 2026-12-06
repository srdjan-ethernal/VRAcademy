"""Make the editable PPE masters and game-ready FBX files with Blender 5.3."""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


COLORS = {
    "SafetyAmber": (0.94, 0.47, 0.075, 1),
    "AmberEdge": (0.62, 0.25, 0.03, 1),
    "Polymer": (0.052, 0.075, 0.084, 1),
    "Rubber": (0.09, 0.12, 0.13, 1),
    "FormedTeal": (0.1, 0.31, 0.33, 1),
    "BrushedMetal": (0.52, 0.58, 0.59, 1),
    "SignalOrange": (0.9, 0.23, 0.045, 1),
    "Paper": (0.82, 0.86, 0.81, 1),
    "OpticalClear": (0.72, 0.84, 0.88, 0.25),
    "StressLine": (0.17, 0.24, 0.25, 1),
    "StressLight": (0.82, 0.91, 0.92, 1),
    "Webbing": (0.12, 0.13, 0.14, 1),
    "Foam": (0.10, 0.10, 0.10, 1),
    "WarningInk": (0.12, 0.12, 0.10, 1),
    "LabelStock": (0.86, 0.87, 0.83, 1),
}
materials = {}
TAU = math.tau


def point(p):
    """Author in Unity coordinates: X right, Y up, front at negative Z."""
    return p[0], -p[2], p[1]


def material(name):
    if name not in materials:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = COLORS[name]
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Base Color"].default_value = COLORS[name]
        bsdf.inputs["Roughness"].default_value = 0.27 if name in {"SafetyAmber", "BrushedMetal", "OpticalClear"} else 0.53
        if name == "BrushedMetal":
            bsdf.inputs["Metallic"].default_value = 0.86
        if name == "OpticalClear":
            bsdf.inputs["Transmission Weight"].default_value = 0.94
            bsdf.inputs["IOR"].default_value = 1.46
            bsdf.inputs["Roughness"].default_value = 0.12
        materials[name] = mat
    return materials[name]


def mesh(name, vertices, faces, finish, smooth=True, fix_normals=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata([point(v) for v in vertices], [], faces)
    data.update()
    if fix_normals:
        bm = bmesh.new()
        bm.from_mesh(data)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(data)
        bm.free()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    data.materials.append(material(finish))
    for polygon in data.polygons:
        polygon.use_smooth = smooth
    return obj


def bridge(name, rings, finish, cap=True):
    count = len(rings[0])
    vertices = [v for ring in rings for v in ring]
    faces = []
    for level in range(len(rings) - 1):
        a, b = level * count, (level + 1) * count
        for i in range(count):
            j = (i + 1) % count
            faces.append((a + i, a + j, b + j, b + i))
    if cap:
        faces.extend((tuple(reversed(range(count))), tuple(range(len(vertices) - count, len(vertices)))))
    return mesh(name, vertices, faces, finish, fix_normals=cap)


def tube(name, path, widths, finish, hint=(0, 0, 1), loop=False, sides=10):
    pts = [Vector(p) for p in path]
    rings = []
    for i, p in enumerate(pts):
        before = pts[(i - 1) % len(pts)] if loop or i > 0 else p
        after = pts[(i + 1) % len(pts)] if loop or i < len(pts) - 1 else p
        heading = (after - before).normalized()
        up = Vector(hint)
        up = (up - heading * up.dot(heading)).normalized()
        right = heading.cross(up)
        rings.append([
            tuple(p + up * (widths[0] * math.cos(j * TAU / sides))
                  + right * (widths[1] * math.sin(j * TAU / sides)))
            for j in range(sides)
        ])
    if loop:
        rings.append(rings[0])
    return bridge(name, rings, finish, cap=not loop)


def oval(name, center, size, finish):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, location=point(center))
    obj = bpy.context.object
    obj.name = name
    obj.scale = point(tuple(n * 0.5 for n in size))
    obj.scale.y = abs(obj.scale.y)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material(finish))
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def block(name, center, size, finish, bevel=0.018):
    bpy.ops.mesh.primitive_cube_add(size=1, location=point(center))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        edges = obj.modifiers.new("Molded edge radii", "BEVEL")
        edges.width = bevel
        edges.segments = 3
        edges.affect = "EDGES"
        edges.harden_normals = True
        normals = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
    obj.data.materials.append(material(finish))
    return obj


def print_on_paper(label, center, size, finish):
    font = bpy.data.curves.new(label, "FONT")
    font.body = label
    font.size = size
    font.align_x = "CENTER"
    font.space_character = 1.05
    obj = bpy.data.objects.new(label, font)
    bpy.context.collection.objects.link(obj)
    obj.location = point(center)
    font.materials.append(material(finish))
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")


def hard_hat():
    profile = [
        (-0.19, 0.94), (-0.16, 1.0), (-0.10, 1.01), (-0.02, 0.985), (0.08, 0.94),
        (0.18, 0.855), (0.265, 0.73), (0.33, 0.60), (0.38, 0.44), (0.413, 0.25), (0.422, 0.025),
    ]
    angles = [i * TAU / 64 for i in range(64)]
    rings = [[(r * 0.58 * math.cos(a), y, r * 0.66 * math.sin(a) + 0.035) for a in angles] for y, r in profile]
    bridge("Impact shell", rings, "SafetyAmber")
    rim = []
    for y, width, depth in [(-0.231, 0.59, 0.69), (-0.221, 0.638, 0.75), (-0.188, 0.649, 0.77), (-0.165, 0.623, 0.72)]:
        rim.append([
            (width * math.cos(a), y - 0.06 * max(0, -math.sin(a)),
             depth * math.sin(a) - 0.16 * max(0, -math.sin(a)) ** 4 + 0.035) for a in angles
        ])
    bridge("Peak with rolled lip", rim, "SafetyAmber")
    bridge("Suspension seat", [[(x * 0.91, y - 0.026, z * 0.87) for x, y, z in row] for row in rim[:2]], "Rubber")
    for x in (-0.18, 0, 0.18):
        ridge = [(x, 0.43 - (z / 0.68) ** 2 * 0.35 - abs(x) * 0.23, z)
                 for z in (-0.49, -0.36, -0.23, -0.08, 0.09, 0.24, 0.37, 0.50)]
        tube("Crown reinforcement", ridge, (0.025, 0.035), "SafetyAmber", hint=(0, 1, 0))
    for side in (-1, 1):
        for i in range(3):
            oval("Vent recess", (0.532 * side, 0.128, -0.12 + i * 0.118), (0.032, 0.049, 0.086), "AmberEdge")
        block("Accessory socket", (0.588 * side, -0.115, 0.25), (0.09, 0.098, 0.13), "AmberEdge", 0.023)
    block("Front identification mount", (0, -0.069, -0.588), (0.24, 0.083, 0.037), "AmberEdge", 0.014)
    block("Serial label", (0, -0.069, -0.608), (0.184, 0.045, 0.005), "LabelStock", 0.004)
    for i in range(5):
        block("Label print", (-0.066 + 0.031 * i, -0.067, -0.612),
              (0.010 if i % 2 else 0.017, 0.023, 0.001), "WarningInk", 0)
    for side in (-1, 1):
        band = [(side * x, y, z) for x, y, z in [(0.47, -.247, -.42), (.42, -.287, -.24),
                (.31, -.33, .01), (.39, -.285, .32), (.47, -.249, .49)]]
        tube("Textile suspension strap", band, (0.065, 0.011), "Webbing", hint=(1, 0, 0), sides=10)
        block("Suspension clasp", (side * .43, -.256, .45), (.11, .042, .087), "Polymer", .011)


def optical_surface(x, y):
    return -0.412 + 0.144 * (x / 0.68) ** 2 + 0.072 * (y / 0.24) ** 2


def signed_pow(value, exp):
    return math.copysign(abs(value) ** exp, value)


def eyewear(goggles=False, damaged=False):
    count = 64
    for side in (-1, 1):
        center_x = side * 0.345
        half_width, half_height = (0.327, 0.245) if goggles else (0.318, 0.183)
        outline = []
        for i in range(count):
            angle = i * TAU / count
            x = center_x + half_width * signed_pow(math.cos(angle), 0.67)
            y = 0.007 + half_height * signed_pow(math.sin(angle), 0.72)
            if y < 0:
                lift = 0.11 * max(0, 1 - abs(x) / 0.27) ** 2
                y += lift * min(1, -y / 0.15)
            outline.append((x, y))
        lens = [(center_x, 0.01, optical_surface(center_x, 0.01) - 0.014)]
        for level in range(1, 10):
            radius = level / 9
            for x, y in outline:
                ax, ay = center_x + (x - center_x) * radius, 0.01 + (y - 0.01) * radius
                lens.append((ax, ay, optical_surface(ax, ay) - 0.014 * (1 - radius * radius)))
        faces = [(0, 1 + (i + 1) % count, 1 + i) for i in range(count)]
        for level in range(8):
            first = 1 + level * count
            for i in range(count):
                j = (i + 1) % count
                faces.append((first + i, first + j, first + count + j, first + count + i))
        face_count = len(lens)
        back = [(x, y, z + 0.018) for x, y, z in lens]
        back_faces = [tuple(face_count + vertex for vertex in reversed(face)) for face in faces]
        outside = face_count - count
        rim = []
        for i in range(count):
            a, b = outside + i, outside + (i + 1) % count
            rim.append((a, b, b + face_count, a + face_count))
        mesh("Solid formed optical shield", lens + back, faces + back_faces + rim, "OpticalClear")
        tube("Molded frame", [(x, y, optical_surface(x, y)) for x, y in outline],
             (0.037 if goggles else .026, 0.030 if goggles else 0.018), "Polymer", loop=True)
        if goggles:
            tube("Soft face seal", [(x * 1.015, y * 0.96, optical_surface(x, y) + 0.088) for x, y in outline],
                 (0.053, 0.033), "Rubber", loop=True)
            for i in range(3):
                block("Temple vent", (side * (0.52 + i * 0.046), 0.187 - i * 0.024, -0.234 + i * 0.021),
                      (0.037, 0.023, 0.049), "FormedTeal", 0.008)
            block("Strap anchor", (side * 0.655, 0.038, -0.10), (0.086, 0.118, 0.17), "Polymer", 0.024)
            for row in range(3):
                block("Molded side intake", (side * .649, .088 + row * .016, -.108 + row * .018),
                      (.013, .011, .047), "Rubber", .004)
        else:
            arm = [(side * x, y, z) for x, y, z in [
                (0.627, 0.075, -0.272), (0.688, 0.079, -0.119), (0.687, 0.076, 0.11),
                (0.667, 0.051, 0.36), (0.625, -0.035, 0.505), (0.591, -0.101, 0.573),
            ]]
            tube("Wraparound temple", arm, (0.024, 0.041), "FormedTeal", hint=(1, 0, 0))
            oval("Hinge pin", (side * 0.678, 0.076, -0.176), (0.043, 0.041, 0.041), "BrushedMetal")
        oval("Soft nose pad", (side * 0.086, -0.072, -0.36), (0.075, 0.14, 0.07), "Rubber")
    tube("Nose bridge", [(-0.067, 0.053, -0.403), (-0.035, 0.097, -0.39),
                         (0.035, 0.097, -0.39), (0.067, 0.053, -0.403)], (0.036, 0.034), "Polymer")
    if goggles:
        strap = [(0.665 * math.cos(a), 0.033 + 0.032 * math.sin(a), -0.092 + 0.60 * math.sin(a))
                 for a in (i * math.pi / 36 for i in range(37))]
        tube("Woven head strap", strap, (0.045, 0.014), "Webbing", hint=(0, 1, 0), sides=10)
        block("Strap adjuster", (0.45, 0.055, 0.353), (0.12, 0.105, 0.083), "Polymer", 0.018)
        block("Adjuster keeper", (0.456, 0.068, 0.366), (0.128, 0.024, 0.086), "BrushedMetal", 0.006)
    if damaged:
        paths = [
            [(0.201, 0.161), (0.251, 0.108), (0.248, 0.064), (0.319, 0.027), (0.358, -0.046), (0.342, -0.085), (0.425, -0.156)],
            [(0.319, 0.027), (0.386, 0.064), (0.422, 0.058), (0.448, 0.101)],
            [(0.358, -0.046), (0.415, -0.062), (0.457, -0.052), (0.495, -0.098)],
            [(0.251, 0.108), (0.286, 0.145), (0.34, 0.179)],
        ]
        for i, line in enumerate(paths):
            radius = 0.0038 if i == 0 else 0.0023
            positions = [(x, y, optical_surface(x, y) - 0.025) for x, y in line]
            tube("Fracture branch", positions, (radius / 2, radius), "StressLine", sides=6)
            highlight = [(x + 0.004, y + 0.002, z + .001) for x, y, z in positions]
            tube("Stress whitening", highlight, (0.0012, radius * 0.36), "StressLight", sides=6)


def hearing_protectors():
    arc = [(0.60 * math.cos(a), 0.115 + 0.626 * math.sin(a), 0.055)
           for a in (i * math.pi / 48 for i in range(49))]
    tube("One-piece adjustable headband", arc, (0.106, 0.046), "Polymer", sides=16)
    cushion = [(x * 0.94, y - 0.054, z - 0.002) for x, y, z in arc[10:-10]]
    tube("Headband cushion", cushion, (0.090, 0.035), "Webbing", sides=14)
    for side in (-1, 1):
        for z in (-0.123, 0.226):
            tube("Adjustment rod", [(side * 0.59, 0.22, z * 0.7), (side * 0.621, 0.114, z * 0.9),
                                   (side * 0.627, -0.036, z), (side * 0.603, -0.16, z)],
                 (0.021, 0.023), "BrushedMetal", hint=(1, 0, 0))
        block("Adjustment guide", (side * 0.593, 0.196, 0.051), (0.146, 0.167, 0.279), "Polymer", 0.032)
        ring_angles = [i * TAU / 48 for i in range(48)]
        outer = []
        for x, radius in [(0.43, 0.85), (0.47, 0.98), (0.53, 1.0), (0.64, 0.99), (0.70, 0.89), (0.73, 0.61), (0.742, 0.33)]:
            outer.append([(side * x, -0.148 + 0.31 * radius * signed_pow(math.sin(t), 0.90),
                           0.053 + 0.235 * radius * signed_pow(math.cos(t), 0.84)) for t in ring_angles])
        bridge("Injection molded ear cup", outer, "SignalOrange")
        pad = [(side * 0.434, -0.148 + 0.253 * math.sin(t), 0.052 + 0.186 * math.cos(t)) for t in ring_angles]
        tube("Replaceable closed-cell seal", pad, (0.068, 0.052), "Rubber", hint=(1, 0, 0), loop=True, sides=12)
        oval("Acoustic liner", (side * 0.429, -0.146, 0.055), (0.05, 0.372, 0.269), "Foam")
        rim = [(side * .511, -.148 + .301 * math.sin(t), .053 + .230 * math.cos(t)) for t in ring_angles]
        tube("Cup seam and gasket", rim, (.010, .010), "Polymer", hint=(1, 0, 0), loop=True, sides=8)
        block("Cup identification strip", (side * 0.718, -0.165, 0.058), (0.025, 0.132, 0.184), "Polymer", 0.02)
        block("Model marking", (side * 0.733, -0.146, 0.052), (0.012, 0.029, 0.117), "Paper", 0.005)
        for z in (-0.155, 0.244):
            oval("Stainless swivel fastener", (side * 0.655, -0.126, z), (0.081, 0.072, 0.069), "BrushedMetal")


def clipboard():
    block("Molded clipboard", (0, -0.07, 0), (0.99, 0.088, 1.33), "FormedTeal", 0.048)
    for i in range(3):
        block("Inspection sheet stock", (0.009 * i, -0.009 + 0.013 * i, -0.017 * i),
              (0.83, 0.013, 1.14), "Paper", 0.014)
    block("Brushed spring clip", (0, 0.088, 0.488), (0.46, 0.092, 0.184), "BrushedMetal", 0.031)
    tube("Clip wire lever", [(-0.185, 0.113, 0.493), (-0.129, 0.173, 0.559),
                            (0.128, 0.173, 0.559), (0.184, 0.113, 0.493)], (0.019, 0.019), "BrushedMetal")
    block("Form header band", (0, 0.029, 0.297), (0.69, 0.002, 0.122), "FormedTeal", 0)
    print_on_paper("RISK ASSESSMENT", (0, .031, .305), .056, "LabelStock")
    print_on_paper("WORK ORDER   B-04", (0, .031, .234), .029, "WarningInk")
    for row in range(5):
        z = 0.14 - row * 0.123
        block("Form checkbox", (-0.316, 0.027, z), (0.037, 0.006, 0.038), "FormedTeal", 0.002)
        block("Form entry", (-0.029, 0.028, z - .014), (0.39 + row % 2 * 0.12, 0.002, 0.007), "StressLine", 0)
        print_on_paper(("TASK", "HAZARDS", "CONTROLS", "PPE", "SIGN OFF")[row], (-.15, .030, z + .012), .028, "WarningInk")


def tool_case():
    block("Reinforced case body", (0, -0.087, 0), (1.36, 0.47, 0.8), "FormedTeal", 0.072)
    block("Sealed case lid", (0, 0.182, 0), (1.38, 0.16, 0.81), "Polymer", 0.05)
    block("Tongue-and-groove seal", (0, 0.098, 0), (1.374, 0.039, 0.817), "Rubber", 0.019)
    tube("Folding carry handle", [(-0.237, 0.23, -0.045), (-0.222, 0.365, -0.047),
                                 (-0.153, 0.404, -0.048), (0.153, 0.404, -0.048),
                                 (0.222, 0.365, -0.047), (0.237, 0.23, -0.045)], (0.053, 0.056), "Polymer")
    for side in (-1, 1):
        block("Over-center latch", (0.43 * side, 0.011, -0.408), (0.157, 0.162, 0.068), "SafetyAmber", 0.021)
        block("Latch catch", (0.43 * side, 0.105, -0.417), (0.118, 0.044, 0.047), "BrushedMetal", 0.008)
        block("Impact corner", (0.605 * side, -0.225, -0.352), (0.136, 0.15, 0.138), "Rubber", 0.03)
        for x in (-.54, .54):
            block("Anti-slip foot", (x, -.325, side * .259), (.158, .033, .135), "Rubber", .009)
        for z in (-.23, .0, .23):
            block("Case wall ribs", (side * .67, -.09, z), (.048, .28, .055), "FormedTeal", .016)
    for x in (-.51, .51):
        block("Rear pin hinge", (x, .122, .405), (.205, .082, .065), "Polymer", .02)
    block("Recessed case label", (0, -0.069, -0.404), (0.31, 0.102, 0.018), "Polymer", 0.012)
    block("Inventory stripe", (0, -0.069, -0.415), (0.23, 0.025, 0.004), "Paper", 0)


def export_all(folder, masters):
    for name, build in [
        ("Helmet", hard_hat),
        ("SafetyGlasses", eyewear),
        ("Goggles", lambda: eyewear(goggles=True)),
        ("GogglesDamaged", lambda: eyewear(goggles=True, damaged=True)),
        ("Earmuffs", hearing_protectors),
        ("Clipboard", clipboard),
        ("ToolCase", tool_case),
    ]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        build()
        objects = list(bpy.context.scene.objects)
        bpy.context.scene.unit_settings.system = "METRIC"
        bpy.ops.export_scene.fbx(
            filepath=str(folder / (name + ".fbx")),
            object_types={"MESH"},
            axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            apply_scale_options="FBX_SCALE_UNITS",
            use_mesh_modifiers=True, mesh_smooth_type="FACE",
            add_leaf_bones=False,
        )
        if masters:
            bpy.ops.wm.save_as_mainfile(filepath=str(masters / (name + ".blend")), copy=True)
        print(f"PPE {name}: {len(objects)} parts, {sum(len(o.data.vertices) for o in objects)} base vertices")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :]
    output = Path(args[0]).resolve()
    output.mkdir(parents=True, exist_ok=True)
    editable = Path(args[1]).resolve() if len(args) > 1 else None
    if editable:
        editable.mkdir(parents=True, exist_ok=True)
    export_all(output, editable)
