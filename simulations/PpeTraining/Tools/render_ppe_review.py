"""Build three editable, offline look-development scenes from the course models.

blender -b --factory-startup -P Tools/render_ppe_review.py -- A Builds/DesignReview
Use B or C for the other rooms. Add --draft for a quick lighting check.
"""
import json
import math
import os
import re
import shutil
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import build_ppe_models as ppe

RES = HERE.parent / "Assets" / "Resources"
args = sys.argv[sys.argv.index("--") + 1:]
key, out = args[0], Path(args[1]).resolve()
designs = {
    "A": ("Foundry", "INDUSTRIAL WORKSHOP", (.85, .32, .018), (.075, .16, .14), (.55, .36, .16)),
    "B": ("Precision", "MATERIALS LABORATORY", (.86, .88, .84), (.10, .36, .49), (.62, .70, .72)),
    "C": ("Fieldworks", "FIELD SERVICE DEPOT", (.79, .075, .016), (.15, .19, .12), (.05, .063, .054)),
}
name, title, shell, accent, surface = designs[key]
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
rad = math.radians


def material(label, rgb, rough=.5, metal=0, grain=0, emission=0):
    m = bpy.data.materials.new(label)
    m.use_nodes = True
    ns = m.node_tree.nodes
    links = m.node_tree.links
    p = ns["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*rgb, 1)
    p.inputs["Roughness"].default_value = rough
    p.inputs["Metallic"].default_value = metal
    if grain:
        noise = ns.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = grain
        uv = ns.new("ShaderNodeTexCoord")
        links.new(uv.outputs["Object"], noise.inputs["Vector"])
        bump = ns.new("ShaderNodeBump")
        bump.inputs["Distance"].default_value = .00065
        bump.inputs["Strength"].default_value = .19
        links.new(noise.outputs["Fac"], bump.inputs["Height"])
        links.new(bump.outputs["Normal"], p.inputs["Normal"])
    if emission:
        p.inputs["Emission Color"].default_value = (*rgb, 1)
        p.inputs["Emission Strength"].default_value = emission
    return m


def tex(m, path, raw=False):
    node = m.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(path), check_existing=True)
    if raw:
        node.image.colorspace_settings.name = "Non-Color"
    return node


def finish(label, repeat):
    m = material(label, (.4, .4, .4))
    ns, link = m.node_tree.nodes, m.node_tree.links.new
    p = ns["Principled BSDF"]
    coord = ns.new("ShaderNodeTexCoord")
    scale = ns.new("ShaderNodeVectorMath")
    scale.operation = "SCALE"
    scale.inputs["Scale"].default_value = repeat
    link(coord.outputs["Object"], scale.inputs[0])
    for suffix, socket in [("", "Base Color"), ("Rough", "Roughness"), ("Normal", "Normal")]:
        t = tex(m, RES / "WorkshopTextures" / (label + suffix + ".jpg"), bool(suffix))
        t.projection = "BOX"
        t.projection_blend = .15
        link(scale.outputs[0], t.inputs["Vector"])
        value = t.outputs["Color"]
        if suffix == "Normal":
            n = ns.new("ShaderNodeNormalMap")
            n.inputs["Strength"].default_value = .28
            link(value, n.inputs["Color"])
            value = n.outputs["Normal"]
        link(value, p.inputs[socket])
    return m


def box(label, pos, dims, mat, bevel=.005):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = bpy.context.object
    o.name = label
    o.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    if bevel:
        b = o.modifiers.new("Rolled edge", "BEVEL")
        b.width = min(bevel, min(dims) * .35)
        b.segments = 3
        b.harden_normals = True
        o.modifiers.new("Face normals", "WEIGHTED_NORMAL")
    return o


def tube(label, points, radius, mat):
    c = bpy.data.curves.new(label, "CURVE")
    c.dimensions = "3D"
    c.bevel_depth = radius
    c.bevel_resolution = 3
    s = c.splines.new("POLY")
    s.points.add(len(points) - 1)
    for p, xyz in zip(s.points, points):
        p.co = (*xyz, 1)
    o = bpy.data.objects.new(label, c)
    scene.collection.objects.link(o)
    o.data.materials.append(mat)
    return o


def letters(txt, xyz, height, mat, vertical=True):
    c = bpy.data.curves.new(txt, "FONT")
    c.body, c.size = txt, height
    c.align_x, c.align_y = "CENTER", "CENTER"
    o = bpy.data.objects.new(txt, c)
    scene.collection.objects.link(o)
    o.location = xyz
    o.rotation_euler.x = rad(90) if vertical else 0
    o.data.materials.append(mat)
    return o


def aim(obj, xyz):
    obj.rotation_euler = (Vector(xyz) - obj.location).to_track_quat("-Z", "Y").to_euler()


def area(label, xyz, target, power, size, color, height=None):
    l = bpy.data.lights.new(label, "AREA")
    l.energy, l.color = power, color
    l.shape, l.size, l.size_y = "RECTANGLE", size, height or size
    o = bpy.data.objects.new(label, l)
    scene.collection.objects.link(o)
    o.location = xyz
    aim(o, target)


ink = material("Graphite", (.032, .039, .044), .37, .42)
steel = material("Bead blasted aluminium", (.53, .57, .59), .31, .86, 240)
cream = material("Porcelain enamel", (.8, .83, .76), .34)
trim = material("Powder coated steel", accent, .39, .32, 180)
white = material("Inspection label stock", (.85, .88, .83), .51)
lightmat = material("Opal diffuser", (.97, .94, .83), .3, emission=4)
wood, concrete, plaster = finish("Bench", .76), finish("Concrete", .53), finish("Plaster", .66)
worktop = wood if key == "A" else material("Solid surface worktop", surface, .37, .13, 250)

# Surface response is different for shell, optical material, foam and woven elastic.
ppe.materials.clear()
for label, rgba in ppe.COLORS.items():
    color = {"SafetyAmber": shell, "AmberEdge": tuple(v * .54 for v in shell),
             "FormedTeal": accent, "SignalOrange": {"A": (.69,.13,.024), "B": (.11,.34,.5),
             "C": (.74,.49,.035)}[key], "Rubber": (.028,.035,.039), "Foam": (.022,.025,.023),
             "Webbing": (.045,.047,.046)}.get(label, rgba[:3])
    m = material(label, color, {"OpticalClear":.024,"BrushedMetal":.24,"SafetyAmber":.28,
                 "Foam":.92,"Webbing":.84}.get(label,.46), .89 if label=="BrushedMetal" else 0,
                 {"Foam":105,"Webbing":175,"Rubber":240,"Polymer":275}.get(label,0))
    p = m.node_tree.nodes["Principled BSDF"]
    if label == "OpticalClear":
        p.inputs["Base Color"].default_value = (.97,.995,1,1)
        p.inputs["Transmission Weight"].default_value = 1
        p.inputs["IOR"].default_value = 1.58
    if label in {"SafetyAmber","SignalOrange","FormedTeal"}:
        p.inputs["Coat Weight"].default_value = .24
    if label == "Webbing":
        p.inputs["Sheen Weight"].default_value = .42
    ppe.materials[label] = m


def custom(kind):
    if kind == "Helmet":
        if key == "B":
            brim = bpy.data.objects["Peak with rolled lip"]
            brim.scale.x, brim.scale.y = 1.085, 1.06
        badge = letters("B04" if key=="A" else "P / 04" if key=="B" else "FS 04",
                        (0,.609,-.076),.042,ink)
        badge.rotation_euler.z = rad(180)
        for side in (-1, 1):
            if key == "A":
                path = [(side*x,y,z) for x,y,z in [(.42,.085,-.38),(.50,.08,-.23),(.54,.075,-.03)]]
                ppe.tube("Retroreflective side strip",path,(.016,.009),"LabelStock",hint=(0,1,0))
            elif key == "B":
                for z in [-.21,-.10,.01,.12]:
                    ppe.oval("Recessed side louvre",(side*.497,.16,z),(.063,.048,.098),"Polymer")
            else:
                ppe.block("Side accessory rail",(side*.557,-.018,.03),(.09,.093,.37),"Polymer",.023)
                for z in [-.09,-.025,.04,.105]:
                    ppe.block("Rail keyway",(side*.603,-.012,z),(.012,.044,.023),"BrushedMetal",.004)
        if key == "C":
            ppe.block("Inspection light housing",(0,.03,-.574),(.32,.14,.105),"Polymer",.036)
            ppe.block("Inspection light lens",(0,.034,-.631),(.235,.078,.012),"LabelStock",.01)
    if kind.startswith("Goggles"):
        # A continuous moulding carries both optical panes and wraps back to the face.
        seal = []
        for i in range(96):
            a = i * math.tau / 96
            x = .688 * ppe.signed_pow(math.cos(a),.68)
            y = .012+.252*ppe.signed_pow(math.sin(a),.67)
            if y < 0:
                y += .167*max(0,1-abs(x)/.245)**1.26
            seal.append((x,y,ppe.optical_surface(x,y)))
        sections = [(1,1,.001),(1.022,1.025,.027),(1.027,1.024,.071),
                    (1.007,1.016,.131),(.995,1.012,.183),(.963,.905,.181),
                    (.969,.895,.129),(.978,.902,.057),(.967,.908,.005)]
        ppe.bridge("Continuous wraparound goggle body",
                   [[(x*s,y*t,z+d) for x,y,z in seal] for s,t,d in sections+[sections[0]]],
                   "FormedTeal" if key=="B" else "Rubber",cap=False)
        ppe.tube("Rolled skin contact seal",[(x,y,z+.181) for x,y,z in seal],
                 (.014,.022),"Rubber",loop=True,sides=12)
        for side in (-1,1):
            if key != "A":
                ppe.block("Quick release tab",(side*.669,.034,-.106),(.042,.071,.116),"SignalOrange",.013)
            if key == "C":
                ppe.tube("Upper dust guard",[(side*.07,.17,-.36),(side*.27,.25,-.33),
                         (side*.51,.23,-.25),(side*.63,.16,-.19)],(.026,.025),"FormedTeal",hint=(0,1,0))
    if kind == "Earmuffs":
        for side in (-1,1):
            for i in range({"A":2,"B":4,"C":3}[key]):
                ppe.block("Cup grip flute",(side*.70,-.28+i*.046,-.034),(.037,.012,.122),"Polymer",.005)
    if kind == "SafetyGlasses" and key != "A":
        for side in (-1,1):
            ppe.tube("Overmoulded temple grip", [(side*.665,.056,.31),(side*.648,.008,.43),
                     (side*.60,-.084,.55)],(.031,.032),"Rubber",hint=(1,0,0))
    if kind == "ToolCase":
        for i in range({"A":4,"B":3,"C":6}[key]):
            x = -.55+i*.98/({"A":4,"B":3,"C":6}[key]-1)
            ppe.block("Lid stacking flute",(x,.265,.20),(.036,.018,.22),"Polymer",.008)
    if kind == "Clipboard":
        ppe.print_on_paper("ISSUE  "+key+"  /  04",(.20,.034,-.49),.024,"WarningInk")


def group(label, objs, pos, scale, angle):
    bpy.context.view_layer.update()
    meshes = [o for o in objs if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    low, high = [Vector(fn(p[i] for p in pts) for i in range(3)) for fn in (min,max)]
    pivot = Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z))
    root = bpy.data.objects.new(label,None)
    scene.collection.objects.link(root)
    for o in objs:
        if o.parent is None:
            o.parent = root
            o.location -= pivot
    root.scale = (scale,)*3
    root.rotation_euler.z = rad(angle)
    root.location = pos
    return high-low


def item(kind, build, x, y, z, scale, angle):
    before = set(scene.objects)
    build()
    custom(kind)
    group(kind+" / "+key, set(scene.objects)-before,(x,y,z),scale,angle)


manifest = {v["name"]:v for v in json.loads((RES/"RealWorkshopMaterials/Materials.json").read_text())["materials"]}


def scanned(label, x, y, z, width, angle=0):
    before = set(scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(RES/"PpeModels"/(label+".fbx")))
    objs = set(scene.objects)-before
    for m in {s.material for o in objs if o.type=="MESH" for s in o.material_slots if s.material}:
        info = manifest[re.sub(r"\.\d+$","",m.name)]
        m.use_nodes = True
        ns, link = m.node_tree.nodes, m.node_tree.links.new
        p = ns.get("Principled BSDF")
        p.inputs["Base Color"].default_value = (*info["rgb"],1)
        p.inputs["Metallic"].default_value = info["metal"]
        p.inputs["Roughness"].default_value = info["roughness"]
        folder = RES/"RealWorkshopMaterials"
        for k in ["color","normal","packed"]:
            if not info[k]:
                continue
            value = tex(m,folder/(info[k]+".jpg"),k!="color").outputs["Color"]
            if k == "color":
                link(value,p.inputs["Base Color"])
            elif k == "normal":
                n = ns.new("ShaderNodeNormalMap")
                n.inputs["Strength"].default_value = info["normalScale"]
                link(value,n.inputs["Color"])
                link(n.outputs["Normal"],p.inputs["Normal"])
            else:
                n = ns.new("ShaderNodeSeparateColor")
                link(value,n.inputs["Color"])
                link(n.outputs["Green"],p.inputs["Roughness"])
                link(n.outputs["Blue"],p.inputs["Metallic"])
    dims = group(label+" assembly",objs,(x,y,z),1,angle)
    root = next(o.parent for o in objs if o.parent not in objs)
    root.scale = (width/dims.x,)*3
    return z + dims.z * root.scale.z


# A common eye line and fixed equipment layout make the three looks comparable.
box("Workshop slab",(0,0,-.06),(7.4,9,.12),concrete)
box("Rear partition",(0,2.68,1.7),(7.3,.16,3.4),plaster if key=="A" else cream)
box("Right wall",(3.60,0,1.7),(.12,6,3.4),plaster)
box("Ceiling",(0,.3,3.48),(7.3,6.5,.12),cream)
for y in [-2.5,-1.3,-.1,1.1,2.3]:
    box("Window mullion",(-3.25,y,1.7),(.11,.055,3.4),ink)
for z in [.12,.85,2.05,3.15]:
    box("Window rail",(-3.25,0,z),(.11,6.2,.065),ink)
for x in [-2.4,0,2.4]:
    box("Linear luminaire",(x,.55,3.25),(.12,1.9,.06),ink)
    box("Diffuser",(x,.55,3.212),(.093,1.85,.012),lightmat)
box("Inspection bench top",(0,0,.90),(1.94,.87,.054),worktop,.018)
for x in [-.85,.85]:
    for y in [-.34,.34]:
        box("Bench leg",(x,y,.44),(.054,.054,.85),trim)
        box("Levelling foot",(x,y,.034),(.076,.076,.06),ink)
    box("Lower stretcher",(x,0,.22),(.044,.71,.046),trim)
box("Front apron",(0,-.34,.838),(1.72,.049,.069),trim)
box("Lower shelf",(0,0,.23),(1.71,.66,.031),worktop)
for x in [-.74,.74]:
    box("Apron bolt",(x,-.367,.837),(.022,.006,.022),steel)
z = .928
item("Helmet",ppe.hard_hat,-.19,.103,z,.25,192)
item("Earmuffs",ppe.hearing_protectors,.29,.10,z,.215,128)
item("Goggles",lambda:ppe.eyewear(True),-.08,-.228,z,.205,161)
item("SafetyGlasses",ppe.eyewear,.43,-.245,z,.183,157)
item("GogglesDamaged",lambda:ppe.eyewear(True,True),-.70,.25,z,.166,165)
item("Clipboard",ppe.clipboard,-.65,-.158,z,.25,185)
item("ToolCase",ppe.tool_case,-.44,.02,.248,.43,163)
scanned("RealGloves",.754,.105,z,.29,-35)

# An enclosed dispatch desk in the same location in each room.
for x in [.75,1.49,2.25,3.08]:
    box("Dispatch window stile",(x,1.63,1.91),(.046,.07,2.81),trim)
for h in [.96,2.43,3.08]:
    box("Dispatch window sill",(1.91,1.63,h),(2.36,.075,.054),trim)
box("Dispatch knee wall",(1.92,1.65,.35),(2.40,.09,.70),plaster if key=="A" else trim)
glass = material("Clear office glazing",(.96,.985,1),.028)
glass.node_tree.nodes["Principled BSDF"].inputs["Transmission Weight"].default_value = 1
gt = glass.node_tree
mix = gt.nodes.new("ShaderNodeMixShader")
mix.inputs[0].default_value = .82
gt.links.new(gt.nodes["Principled BSDF"].outputs[0],mix.inputs[1])
gt.links.new(gt.nodes.new("ShaderNodeBsdfTransparent").outputs[0],mix.inputs[2])
gt.links.new(mix.outputs[0],gt.nodes["Material Output"].inputs["Surface"])
box("Office glass",(1.92,1.65,1.66),(2.37,.008,1.91),glass,0)
desk_z = scanned("RealDesk",1.63,2.15,.004,1.88,0)
scanned("RealLaptop",1.47,2.09,desk_z,.38,-16)
scanned("RealChair",2.53,2.17,.004,.43,173)
scanned("RealNotebook",1.88,2.16,desk_z,.22,14)
box("Dispatch work sheet",(2.075,1.99,desk_z+.001),(.173,.220,.002),white,.001)
letters("DISPATCH  /  B-04",(2.075,2.066,desk_z+.0022),.015,ink,False)
for i in range(7):
    box("Ruled entries",(2.075,2.036-i*.018,desk_z+.0022),(.133,.001,.0002),ink,0)
tube("Desk pen",[(2.183,1.93,desk_z+.004),(2.16,2.055,desk_z+.004)],.004,trim)
def mug(cx,cy):
    seg=48
    verts=[(cx+r*math.cos(i*math.tau/seg),cy+r*math.sin(i*math.tau/seg),desk_z+h)
           for r,h in [(.032,0),(.036,.005),(.044,.084),(.043,.089),(.038,.089),(.037,.083),(.030,.008)]
           for i in range(seg)]
    faces=[(j*seg+i,j*seg+(i+1)%seg,(j+1)*seg+(i+1)%seg,(j+1)*seg+i)
           for j in range(6) for i in range(seg)]
    faces.append(tuple(range(6*seg,7*seg)))
    mesh=bpy.data.meshes.new("Thrown stoneware")
    mesh.from_pydata(verts,[],faces)
    o=bpy.data.objects.new("Desk mug",mesh)
    scene.collection.objects.link(o)
    mesh.materials.append(cream if key!="B" else trim)
    for face in mesh.polygons:
        face.use_smooth=True
    tube("Mug handle",[(cx+.038+.027*math.sin(i*math.pi/20),cy,desk_z+.048+.028*math.cos(i*math.pi/20))
                       for i in range(21)],.006,mesh.materials[0])
mug(1.76,2.03)
box("Office pinboard frame",(1.61,2.57,1.70),(1.22,.045,.65),trim)
box("Pinboard felt",(1.61,2.537,1.70),(1.17,.018,.60),material("Pinboard felt",(.16,.21,.22),.92,170))
for i in range(4):
    x=1.22+i*.24
    box("Shift docket",(x,2.52,1.70+(i%2)*.039),(.17,.004,.24),white)
    for j in range(4):
        box("Docket line",(x,2.515,1.74+(i%2)*.039-j*.027),(.114-(j%2)*.026,.001,.005),ink)
    letters(("ROSTER","BAY LOG","CHECKS","RETURNS")[i],(x,2.513,1.779+(i%2)*.039),.019,ink)
    box("Push pin",(x,2.513,1.802+(i%2)*.039),(.013,.011,.013),trim)
letters("DISPATCH   /   SHIFT BOARD",(1.61,2.526,1.931),.054,white)
box("Document shelf",(2.76,2.47,1.4),(.78,.27,.034),wood)
for i in range(7):
    box("Archived binder",(2.50+i*.07,2.48,1.56),(.057,.19,.29),trim if i%2 else cream)
    box("Binder spine label",(2.50+i*.07,2.382,1.59),(.035,.006,.088),white)
if key=="A":
    box("Timber memo ledge",(1.63,2.48,1.30),(1.26,.18,.031),wood)
elif key=="B":
    box("Task light suspension",(1.67,2.55,1.18),(.73,.09,.042),steel)
    box("Task light diffuser",(1.67,2.53,1.155),(.71,.06,.015),lightmat)
else:
    box("Radio charging dock",(1.08,2.19,desk_z+.022),(.115,.09,.044),ink)
    box("Service radio",(1.08,2.19,desk_z+.104),(.073,.042,.14),trim)
    tube("Whip antenna",[(1.104,2.19,desk_z+.170),(1.110,2.19,desk_z+.264)],.005,ink)
scanned("RealCart",-1.70,1.45,.005,.78,12)
scanned("RealChest",-1.78,2.11,.005,.77,0)

if key=="A":
    # High windows, cast columns and a timber tool wall.
    box("Oak tool board",(-.84,2.51,1.66),(2.64,.09,1.33),wood)
    for x in [-2.52,.55]:
        box("Rolled steel column",(x,2.43,1.69),(.11,.17,3.37),trim)
        box("Column flange",(x,2.32,1.69),(.19,.035,3.37),trim)
    for i in range(7):
        x=-1.98+i*.116
        length=.34-i*.021
        tube("Hanging box wrench",[(x,2.435,1.79),(x,2.435,1.79-length)],.014-i*.0008,steel)
        ring=[(x+.028*math.cos(j*math.tau/12),2.435,1.81+.028*math.sin(j*math.tau/12)) for j in range(13)]
        tube("Box end",ring,.009,steel)
        tube("Open jaw",[(x-.023,2.435,1.77-length),(x-.016,2.435,1.794-length),
             (x+.014,2.435,1.794-length),(x+.027,2.435,1.774-length)],.009,steel)
    for i in range(4):
        x=-.95+i*.13
        tube("Driver shaft",[(x,2.399,1.43),(x,2.399,1.64)],.008,steel)
        box("Driver handle",(x,2.399,1.72),(.043,.048,.16-i*.012),trim,.015)
    box("Tool rail",(-.755,2.423,1.62),(.58,.065,.026),ink)
    for i in range(4):
        box("Wall parts bin",(-1.7+i*.35,2.396,1.12),(.31,.17,.13),trim,.009)
    for i in range(3):
        tube("Surface mounted conduit",[(-3.1,2.46,2.59+.07*i),(.47,2.46,2.59+.07*i)],.016,steel)
elif key=="B":
    # Flush cupboards, shadow gaps and a continuous under-cabinet work light.
    for i in range(6):
        x=-2.56+i*.53
        box("Laboratory cabinet",(x,2.42,1.94),(.51,.32,.69),cream,.014)
        box("Anodised door pull",(x+.17,2.249,1.73),(.085,.022,.014),steel)
        box("Laboratory drawer bank",(x,2.27,.48),(.51,.57,.83),trim)
        for j in range(3):
            box("Drawer face",(x,1.968,.29+j*.23),(.49,.028,.21),cream)
            box("Drawer pull",(x,1.938,.34+j*.23),(.18,.04,.018),steel)
    box("Reagent counter",(-1.25,2.22,.925),(3.23,.75,.04),worktop)
    box("Undercabinet strip",(-1.24,2.23,1.58),(3.13,.045,.02),lightmat)
else:
    for i in range(6):
        x=-2.49+i*.47
        box("Pressed steel locker",(x,2.30,1.08),(.457,.47,2.14),trim,.016)
        for j in range(5):
            box("Louvre",(x,2.047,1.71+j*.042),(.245,.028,.013),ink)
        box("Lock plate",(x+.145,2.048,1.02),(.043,.021,.135),steel)
        box("Locker ID plate",(x,2.052,1.56),(.15,.008,.075),white)
        letters(str(18+i),(x,2.046,1.557),.049,ink)
    for i in range(13):
        box("Roller shutter slat",(-2.3,2.51,2.21+i*.064),(1.9,.07,.053),steel)
    for x in [-1.85,.40]:
        box("Depot ceiling beam",(x,0,3.17),(.095,5.9,.18),trim)

box("Room nameplate",(-.72,2.38,2.54),(1.87,.042,.245),ink)
letters(title,(-.72,2.352,2.555),.113,white)
box("Station ID plate",(0,-.37,.835),(.60,.012,.071),cream)
letters("B-04   /   EQUIPMENT ISSUE",(0,-.378,.835),.032,ink)

world = bpy.data.worlds.new("Workshop daylight")
scene.world = world
world.use_nodes = True
wn = world.node_tree.nodes
env = wn.new("ShaderNodeTexEnvironment")
env.image = bpy.data.images.load(str(RES/"WorkshopTextures/Foundry.hdr"))
world.node_tree.links.new(env.outputs["Color"],wn["Background"].inputs["Color"])
wn["Background"].inputs["Strength"].default_value = .19
area("Window",(-3.1,-.85,2.56),(0,.25,.94),{"A":330,"B":210,"C":165}[key],2.1,
     {"A":(1,.85,.66),"B":(.85,.94,1),"C":(.70,.83,1)}[key],2.6)
area("Overhead bank",(.6,.65,3.12),(0,0,.7),{"A":140,"B":330,"C":160}[key],1.7,
     {"A":(1,.95,.86),"B":(.90,.96,1),"C":(1,.82,.58)}[key],.73)
area("Front bounce",(1.1,-2.5,2.05),(0,0,1),65,1.8,(.92,.95,1))
area("Office practical",(2.04,2.1,2.95),(1.7,2.1,.8),72,1.15,(1,.89,.72))
if key=="C":
    area("Service strip",(-1.75,1.47,2.61),(-1,1.7,1),90,.85,(1,.68,.38),.13)


def camera(label, xyz, target, focal):
    d = bpy.data.cameras.new(label)
    d.lens = focal
    o = bpy.data.objects.new(label,d)
    scene.collection.objects.link(o)
    o.location = xyz
    aim(o,target)
    return o


room = camera("01  Workshop",(1.28,-3.85,1.93),(-.03,.80,1.24),33)
detail = camera("02  Inspection bench",(.76,-1.99,1.81),(.00,-.006,1.007),43)
office = camera("03  Dispatch office",(2.62,1.75,1.55),(1.61,2.15,1.12),24)
scene.camera = room
scene.render.engine = "CYCLES"
scene.cycles.samples = 20
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 6
scene.cycles.transparent_max_bounces = 4
scene.render.threads_mode = "FIXED"
scene.render.threads = min(14, os.cpu_count() or 4)
scene.render.resolution_x, scene.render.resolution_y = 1440,900
scene.render.resolution_percentage = 48 if "--draft" in args else 100
if "--draft" in args:
    scene.cycles.samples = 5
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 93
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"
scene.view_settings.exposure = -.45
prefix = ("draft-" if "--draft" in args else "")+key
if "--draft" not in args:
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(key+"-"+name+".blend")),compress=True)
prefs = bpy.context.preferences.addons["cycles"].preferences
if "--cpu" not in args and "CUDA" in {entry[0] for entry in prefs.get_device_types(bpy.context)}:
    prefs.compute_device_type = "CUDA"
    prefs.refresh_devices()
    if any(device.type == "CUDA" for device in prefs.devices):
        for device in prefs.devices:
            device.use = device.type == "CUDA"
        scene.cycles.device = "GPU"
for suffix, cam in [("room",room),("kit",detail),("office",office)]:
    scene.camera = cam
    scene.render.filepath = str(out/(prefix+"-"+suffix+".jpg"))
    bpy.ops.render.render(write_still=True)
if "--draft" not in args:
    shutil.copyfile(HERE/"ppe_review.html",out/"index.html")
