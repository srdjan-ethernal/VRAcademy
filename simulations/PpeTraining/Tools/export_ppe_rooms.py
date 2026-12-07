"""Export the approved Blender review scenes as compact meshes for the Unity stations.

blender -b --factory-startup --python-exit-code 2 -P Tools/export_ppe_rooms.py -- Builds/DesignReview Assets/Resources/PpeRooms
"""
import math
import re
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

GEAR = ("Helmet", "Goggles", "GogglesDamaged", "SafetyGlasses", "Earmuffs", "ToolCase", "Clipboard")
BENCH = "Inspection bench top|Bench leg|Levelling foot|Lower stretcher|Front apron|Lower shelf|Apron bolt|Station ID plate"
OFFICE = "Archived binder|Binder spine label|Document shelf|Office pinboard frame|Pinboard felt|Shift docket|Docket line|Push pin|Timber memo ledge|Task light suspension|Task light diffuser"
WALL = (
    "Oak tool board|Rolled steel column|Column flange|Hanging box wrench|Box end|Open jaw|Driver shaft|Driver handle|Tool rail|Wall parts bin|Surface mounted conduit",
    "Laboratory cabinet|Anodised door pull|Laboratory drawer bank|Drawer face|Drawer pull|Reagent counter|Undercabinet strip",
    "Pressed steel locker|Louvre|Lock plate|Locker ID plate|Roller shutter slat|18|19|20|21|22|23",
)
DESK = "Desk mug|Mug handle|Desk pen|Dispatch work sheet|Ruled entries|DISPATCH  /  B-04|Radio charging dock|Service radio|Whip antenna"
ALIASES = {"Graphite":"Polymer","Bead blasted aluminium":"BrushedMetal","Powder coated steel":"EnamelBlue",
           "Porcelain enamel":"FixtureWhite","Inspection label stock":"LabelStock","Opal diffuser":"LightDiffuser",
           "Bench":"BenchWood","Solid surface worktop":"BenchWood","Pinboard felt":"Webbing",
           "Thrown stoneware":"FixtureWhite"}


def named(names):
    wanted = set(names.split("|"))
    return [o for o in bpy.context.scene.objects if not o.parent and re.sub(r"\.\d+$","",o.name) in wanted]


def asset(folder, label, parts, matrix):
    # Bake modifiers and curves before joining; the transparent lens and fracture retain separate material slots.
    graph = bpy.context.evaluated_depsgraph_get()
    copies = []
    for o in parts:
        if o.type not in {"FONT","CURVE","MESH"}:
            continue
        evaluated = o.evaluated_get(graph)
        data = bpy.data.meshes.new_from_object(evaluated, depsgraph=graph)
        if not len(data.polygons):
            bpy.data.meshes.remove(data)
            continue
        data.transform(matrix @ evaluated.matrix_world)
        for i, m in enumerate(data.materials):
            if m and m.name in ALIASES:
                target = ALIASES[m.name]
                data.materials[i] = bpy.data.materials.get(target) or bpy.data.materials.new(target)
        duplicate = bpy.data.objects.new("Runtime part",data)
        bpy.context.collection.objects.link(duplicate)
        copies.append(duplicate)
    if not copies:
        raise ValueError("Empty room model: "+label)
    bpy.ops.object.select_all(action="DESELECT")
    for o in copies:
        o.select_set(True)
    bpy.context.view_layer.objects.active = copies[0]
    bpy.ops.object.join()
    result = bpy.context.object
    result.name = label
    bpy.ops.export_scene.fbx(filepath=str(folder/(label+".fbx")), use_selection=True, object_types={"MESH"},
                             axis_forward="-Z",axis_up="Y",bake_space_transform=True,apply_scale_options="FBX_SCALE_UNITS",
                             use_mesh_modifiers=True,mesh_smooth_type="FACE",add_leaf_bones=False,path_mode="STRIP")
    bpy.data.objects.remove(result,do_unlink=True)


def front(center, scale=(1,1,1)):
    return Matrix.Diagonal(Vector((*scale,1))) @ Matrix.Rotation(math.pi,4,'Z') @ Matrix.Translation(-Vector(center))


masters, dest = [Path(a).resolve() for a in sys.argv[sys.argv.index("--")+1:]]
for i,(key,room) in enumerate([("A","Foundry"),("B","Precision"),("C","Fieldworks")]):
    bpy.ops.wm.open_mainfile(filepath=str(masters/(key+"-"+room+".blend")))
    folder = dest/room
    folder.mkdir(parents=True,exist_ok=True)
    for item in GEAR:
        root = bpy.data.objects[item+" / "+key]
        asset(folder,item,root.children_recursive,root.matrix_world.inverted())
    asset(folder,"Bench",named(BENCH),front((0,0,0),(1.88,1.32,.94/.927)))
    asset(folder,"WallFittings",named(WALL[i]),front((-1.23,2.58,0)))
    asset(folder,"OfficeBoard",named(OFFICE),front((1.9,2.6,0)))
    desk_z = bpy.data.objects["RealLaptop assembly"].location.z
    asset(folder,"DeskAccents",named(DESK),front((1.63,2.15,desk_z)))
