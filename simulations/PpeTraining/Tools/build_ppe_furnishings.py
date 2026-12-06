"""Export the distinct workshop furnishings with real bevels and hardware."""

import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_ppe_models import COLORS, block, tube

COLORS.update({
    "BenchWood": (0.48, 0.28, 0.12, 1),
    "PowderCoat": (0.19, 0.25, 0.27, 1),
    "EnamelBlue": (0.12, 0.21, 0.34, 1),
    "FixtureWhite": (0.82, 0.86, 0.82, 1),
    "SignalRed": (0.58, 0.055, 0.045, 1),
    "StorageGray": (0.35, 0.38, 0.39, 1),
})


def metal_workstation(width, depth, top, body, drawers=0, open_base=False):
    block("Rounded top", (0, .910, 0), (width, .06, depth), top, .012)
    block("Welded upper frame", (0, .847, .008), (width - .10, .09, depth - .08), body, .013)
    for x in (-(width / 2 - .11), width / 2 - .11):
        for z in (-depth / 2 + .082, depth / 2 - .082):
            block("Square-tube upright", (x, .432, z), (.067, .84, .067), body, .006)
            block("Adjustable rubber foot", (x, .030, z), (.094, .046, .094), "Rubber", .008)
        block("Socketed lower cross member", (x, .158, .008), (.068, .068, depth - .14), body, .007)

    if open_base:
        block("Perforated lower deck", (0, .170, .045), (width - .16, .043, depth - .16), body, .008)
    if drawers:
        for i in range(drawers):
            x = (i - (drawers - 1) / 2) * (width - .16) / drawers
            w = (width - .23) / drawers
            y = .724 if i % 2 == 0 else .706
            block("Drawer housing", (x, y, -.009), (w, .18, depth - .19), body, .011)
            block("Rolled drawer front", (x, y, -depth / 2 + .040), (w - .027, .174, .027), body, .007)
            for dx in (-.095, .095):
                block("Pull offset", (x + dx, y + .039, -depth / 2 + .016), (.029, .028, .035),
                      "BrushedMetal", .006)
            block("Hand pull", (x, y + .039, -depth / 2), (.234, .025, .024), "BrushedMetal", .006)
            block("Inventory card", (x + w * .31, y - .031, -depth / 2 + .024), (.071, .023, .013),
                  "Paper", .003)


def briefing_desk():
    metal_workstation(3.18, .91, "BenchWood", "PowderCoat", 1)
    block("Front modesty panel", (0, .602, .315), (2.89, .44, .031), "PowderCoat", .009)


def issue_counter():
    metal_workstation(3.37, .93, "BenchWood", "EnamelBlue", 3, True)
    block("Rear shelf rail", (0, 1.005, .435), (3.23, .13, .025), "EnamelBlue", .006)


def repair_bench():
    metal_workstation(3.36, 1.08, "BenchWood", "PowderCoat", 2, True)
    block("Rear steel riser", (0, 1.004, .51), (3.23, .13, .038), "PowderCoat", .008)
    for i in range(4):
        block("Bench vise base ribs", (-1.38 + i * .035, .974, .30), (.023, .079, .18), "BrushedMetal", .004)
    block("Bench vise", (-1.329, 1.04, .284), (.177, .134, .22), "EnamelBlue", .018)
    block("Fixed steel jaw", (-1.328, 1.112, .318), (.173, .034, .056), "BrushedMetal", .005)
    block("Moving steel jaw", (-1.328, 1.112, .223), (.173, .034, .062), "BrushedMetal", .005)
    tube("Vise T-bar", [(-1.443, 1.037, .156), (-1.213, 1.037, .156)],
         (.009, .009), "BrushedMetal", hint=(0, 1, 0), sides=12)


def check_counter():
    metal_workstation(3.17, .75, "BenchWood", "StorageGray", 0)
    block("Instrument access panel", (0, .55, .151), (2.91, .49, .056), "StorageGray", .018)


def return_counter():
    metal_workstation(3.35, .93, "BrushedMetal", "StorageGray", 0, True)
    block("Stainless splashback", (0, 1.004, .435), (3.22, .15, .029), "BrushedMetal", .008)


def lockers():
    block("Welded locker bank", (0, .978, 0), (2.46, 1.86, .53), "StorageGray", .023)
    block("Sloped dust cap", (0, 1.94, .014), (2.49, .084, .56), "PowderCoat", .017)
    block("Recessed kick plate", (0, .076, -.009), (2.35, .136, .463), "PowderCoat", .015)
    for i in range(4):
        x = (i - 1.5) * .602
        block("Powder-coated locker door", (x, .999, -.279), (.566, 1.776, .033),
              "EnamelBlue" if i < 3 else "StorageGray", .012)
        for j in range(5):
            block("Louver slot", (x, 1.61 + .040 * j, -.301), (.284, .016, .011), "Polymer", .004)
        block("Stamped steel number plate", (x, 1.422, -.302), (.147, .068, .013), "BrushedMetal", .006)
        block("Pull recess", (x + .19, 1.073, -.303), (.061, .147, .014), "Polymer", .008)
        block("Brushed pull", (x + .19, 1.073, -.326), (.036, .108, .044), "BrushedMetal", .009)
        for y in (.28, 1.67):
            block("Hinge knuckle", (x - .285, y, -.302), (.029, .112, .046), "BrushedMetal", .008)


def stock_bin():
    block("Open bin floor", (0, .025, 0), (.385, .047, .314), "EnamelBlue", .009)
    block("Back wall and stacking lip", (0, .115, .157), (.395, .225, .032), "EnamelBlue", .012)
    for x in (-.184, .184):
        side = block("Tapered side", (x, .107, .005), (.03, .17, .302), "EnamelBlue", .009)
        side.rotation_euler.x = math.radians(13)
    block("Open pick lip", (0, .051, -.158), (.39, .094, .030), "EnamelBlue", .013)
    block("Recessed inventory label", (0, .058, -.177), (.148, .044, .012), "Paper", .004)


def export_many(out):
    models = {
        "BriefingDesk": briefing_desk, "IssueCounter": issue_counter, "RepairBench": repair_bench,
        "CheckCounter": check_counter, "ReturnCounter": return_counter,
        "LockerBank": lockers, "StockBin": stock_bin,
    }
    for name, create in models.items():
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        create()
        bpy.context.scene.unit_settings.system = "METRIC"
        bpy.ops.export_scene.fbx(filepath=str(out / (name + ".fbx")), object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 apply_scale_options="FBX_SCALE_UNITS", use_mesh_modifiers=True, mesh_smooth_type="FACE")
        print(f"{name}: {len(bpy.context.scene.objects)} components")


if __name__ == "__main__":
    target = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
    export_many(target)
