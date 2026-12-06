"""Convert the downloaded CC0 glTF workshop assets to Unity meshes and UV materials."""

import json
import shutil
import sys
from pathlib import Path

import bpy


ASSETS = {
    "metal_office_desk": "RealDesk",
    "classic_laptop": "RealLaptop",
    "binder_notebook": "RealNotebook",
    "wall_clock": "RealClock",
    "worn_metal_rack": "RealRack",
    "tool_cart": "RealCart",
    "garden_gloves_01": "RealGloves",
    "metal_tool_chest": "RealChest",
    "SchoolChair_01": "RealChair",
}


def copy_map(info, document, folder, output, stem):
    if not info:
        return "", None
    texture_index = info["index"]
    image_index = document["textures"][texture_index]["source"]
    file = (folder / document["images"][image_index]["uri"]).resolve()
    if not file.is_relative_to(folder.resolve()) or file.suffix.lower() not in (".jpg", ".jpeg", ".png"):
        raise ValueError(f"Unexpected workshop texture {file}")
    shutil.copyfile(file, output / (stem + file.suffix.lower()))
    return stem, texture_index


def export_asset(source, models, textures, slug, name):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for material in list(bpy.data.materials):
        if not material.users:
            bpy.data.materials.remove(material)
    folder = source / slug
    gltf = folder / (slug + ".gltf")
    document = json.loads(gltf.read_text(encoding="utf-8"))
    bpy.ops.import_scene.gltf(filepath=str(gltf))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes or any(not o.data.uv_layers for o in meshes):
        raise ValueError(f"Missing UV mapped meshes for {slug}")

    bpy.context.view_layer.update()
    corners = [obj.matrix_world @ v.co for obj in meshes for v in obj.data.vertices]
    low = [min(v[axis] for v in corners) for axis in range(3)]
    high = [max(v[axis] for v in corners) for axis in range(3)]
    origins = [(low[0] + high[0]) / 2, (low[1] + high[1]) / 2, low[2]]
    for obj in bpy.context.scene.objects:
        if obj.parent is None:
            obj.location -= type(obj.location)(origins)

    by_name = {material.get("name"): material for material in document.get("materials", [])}
    converted = {}
    for mesh in meshes:
        for slot in mesh.material_slots:
            material = slot.material
            if material is None or material in converted:
                continue
            info = by_name[material.name]
            pbr = info.get("pbrMetallicRoughness", {})
            key = f"{name}{len(converted)}"
            color, _ = copy_map(pbr.get("baseColorTexture"), document, folder, textures, key + "Color")
            normal, _ = copy_map(info.get("normalTexture"), document, folder, textures, key + "Normal")
            packed, packed_index = copy_map(pbr.get("metallicRoughnessTexture"), document, folder, textures, key + "Arm")
            ao = info.get("occlusionTexture", {})
            if ao and ao["index"] != packed_index:
                ao_tex, _ = copy_map(ao, document, folder, textures, key + "Occlusion")
            else:
                ao_tex = ""
            converted[material] = {
                "name": key, "color": color, "normal": normal, "packed": packed, "occlusion": ao_tex,
                "rgb": pbr.get("baseColorFactor", [1, 1, 1, 1])[:3],
                "metal": pbr.get("metallicFactor", 1), "roughness": pbr.get("roughnessFactor", 1),
                "occlusionStrength": ao.get("strength", 1) if ao else 0,
                "normalScale": info.get("normalTexture", {}).get("scale", 1),
            }
            material.name = key

    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.ops.export_scene.fbx(filepath=str(models / (name + ".fbx")), object_types={"MESH", "EMPTY"},
                             axis_forward="-Z", axis_up="Y", bake_space_transform=False,
                             apply_scale_options="FBX_SCALE_UNITS", use_tspace=True, mesh_smooth_type="FACE")
    print(f"{name}: dims Blender XYZ {[round(hi - lo, 3) for hi, lo in zip(high, low)]}, "
          f"{len(meshes)} meshes, {len(converted)} material sets", flush=True)
    return converted.values()


if __name__ == "__main__":
    source, resources = [Path(value).resolve() for value in sys.argv[sys.argv.index("--") + 1:]]
    models = resources / "PpeModels"
    textures = resources / "RealWorkshopMaterials"
    textures.mkdir(exist_ok=True)
    materials = []
    for slug, name in ASSETS.items():
        materials.extend(export_asset(source, models, textures, slug, name))
    (textures / "Materials.json").write_text(json.dumps({"materials": materials}, indent=2) + "\n", encoding="utf-8")
