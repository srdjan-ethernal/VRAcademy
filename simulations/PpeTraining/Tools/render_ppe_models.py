"""Render an equipment contact sheet from the editable PPE Blender masters."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def area_light(name, location, power, size, target, color=(1, 1, 1)):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = power
    data.shape = "DISK"
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    aim(obj, target)


def place(master, x, angle):
    with bpy.data.libraries.load(str(master)) as (source, target):
        target.objects = source.objects
    group = bpy.data.objects.new(master.stem, None)
    bpy.context.collection.objects.link(group)
    objects = [part for part in target.objects if part and part.type == "MESH"]
    for part in objects:
        bpy.context.collection.objects.link(part)
        part.parent = group
    bpy.context.view_layer.update()
    bottom = min((part.matrix_world @ Vector(corner)).z for part in objects for corner in part.bound_box)
    group.location = (x, 0, 0.012 - bottom)
    group.rotation_euler.z = math.radians(angle)


args = sys.argv[sys.argv.index("--") + 1 :]
masters, output = Path(args[0]).resolve(), Path(args[1]).resolve()
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for name, x, angle in [("Helmet", 1.93, -21), ("Goggles", 0, 18), ("Earmuffs", -1.93, -13)]:
    place(masters / (name + ".blend"), x, angle)

bpy.ops.mesh.primitive_plane_add(size=200)
floor = bpy.data.materials.new("Studio cyclorama")
floor.use_nodes = True
floor.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (0.24, 0.31, 0.32, 1)
floor.node_tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value = 0.7
bpy.context.object.data.materials.append(floor)

area_light("Large softbox", (1.8, 2.7, 5.7), 920, 4.3, (0, 0, 0), (1, 0.94, 0.84))
area_light("Front fill", (-3.4, 3.7, 2.6), 440, 4.2, (0, 0, 0.4), (0.76, 0.89, 1))
area_light("Edge softbox", (0, -3.2, 3.3), 940, 3.0, (0, 0, 0.3))

camera = bpy.data.objects.new("Equipment camera", bpy.data.cameras.new("Equipment camera"))
bpy.context.collection.objects.link(camera)
camera.location = (0.4, 8.8, 3.6)
camera.data.type = "ORTHO"
camera.data.ortho_scale = 6.1
aim(camera, (0, 0, 0.45))
scene = bpy.context.scene
scene.camera = camera
scene.render.engine = "CYCLES"
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.view_settings.exposure = -0.28
scene.render.threads_mode = "FIXED"
scene.render.threads = 4
scene.render.resolution_x = 1320
scene.render.resolution_y = 650
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(output)
output.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.render.render(write_still=True)
