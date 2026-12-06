"""Author the workshop's static fixtures as meter-scale Blender meshes."""

import math
import sys
from pathlib import Path

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_ppe_models import COLORS, block, bridge, oval, tube

COLORS.update({
    "FixtureWhite": (0.82, 0.86, 0.82, 1),
    "SignalRed": (0.58, 0.055, 0.045, 1),
    "Headform": (0.69, 0.67, 0.60, 1),
    "ScreenTeal": (0.09, 0.26, 0.27, 1),
    "LightDiffuser": (0.98, 0.93, 0.77, 1),
})


def revolve(name, profile, finish, axis="y", center=(0, 0, 0)):
    rings = []
    for height, radius in profile:
        ring = []
        for i in range(48):
            a = math.tau * i / 48
            c, s = math.cos(a) * radius, math.sin(a) * radius
            v = (c, height, s) if axis == "y" else (c, s, height)
            ring.append(tuple(p + q for p, q in zip(v, center)))
        rings.append(ring)
    return bridge(name, rings, finish)


def lamp():
    revolve("Weighted steel mounting plate", [(0.008, 0.135), (0.021, 0.142), (0.038, 0.128), (0.045, 0.12)], "Polymer")
    block("Pivot foot", (0, 0.072, 0.026), (0.108, 0.095, 0.102), "FormedTeal", 0.015)
    for x in (-0.023, 0.023):
        tube("Twin tension arm", [(x, 0.08, 0.027), (x, 0.26, 0.069), (x, 0.462, 0.089)],
             (0.012, 0.012), "BrushedMetal")
        tube("Articulated extension", [(x, 0.46, 0.088), (x, 0.53, -0.058), (x, 0.494, -0.217)],
             (0.013, 0.014), "BrushedMetal")
    oval("Shoulder pin", (0, 0.457, 0.089), (0.08, 0.065, 0.064), "Polymer")
    oval("Head pivot", (0, 0.484, -0.222), (0.09, 0.071, 0.073), "Polymer")
    revolve("Powder-coated lamp shade", [(0.404, 0.134), (0.418, 0.141), (0.432, 0.133), (0.482, 0.075)],
            "FormedTeal", center=(0, 0, -0.235))
    revolve("Sealed lamp diffuser", [(0.401, 0.115), (0.405, 0.118), (0.41, 0.116)],
            "LightDiffuser", center=(0, 0, -0.235))
    tube("Covered supply lead", [(0, .07, .06), (0.068, .04, .132), (0.095, .017, .222), (0.108, .015, .295)],
         (.008, .008), "Rubber", hint=(1, 0, 0))


def headform():
    revolve("Headform foot", [(0.005, 0.127), (0.018, 0.13), (0.031, 0.109)], "Polymer")
    oval("Mounting neck", (0, 0.095, 0.012), (0.122, 0.155, 0.128), "Headform")
    profile = [(0.16, 0.030, 0.053, -0.031), (0.19, 0.064, 0.077, -0.014),
               (0.23, 0.09, 0.097, 0), (0.29, 0.099, 0.105, 0.007),
               (0.355, 0.099, 0.105, 0.014), (0.408, 0.087, 0.093, 0.017),
               (0.449, 0.064, 0.06, 0.019), (0.464, 0.005, 0.007, 0.02)]
    rings = [[(x * math.cos(i * math.tau / 48), y, z * math.sin(i * math.tau / 48) + rear)
              for i in range(48)] for y, x, z, rear in profile]
    bridge("Standard adult sizing head", rings, "Headform")
    oval("Nose bridge", (0, 0.296, -0.097), (0.029, 0.064, 0.05), "Headform")
    for x in (-0.10, 0.10):
        oval("Ear profile", (x, 0.272, 0.016), (0.031, 0.071, 0.046), "Headform")


def guarded_machine():
    block("Sheet steel pedestal", (0, 0.338, 0), (1.40, 0.66, 0.81), "FormedTeal", 0.027)
    block("Recessed maintenance panel", (-0.205, 0.335, -0.416), (0.85, 0.46, 0.032), "FixtureWhite", 0.016)
    block("Panel pull handle", (-0.54, 0.333, -0.447), (0.042, 0.113, 0.049), "Polymer", 0.012)
    for i in range(6):
        block("Grille slot", (0.453, 0.27 + 0.042 * i, -0.415), (0.303, 0.013, 0.025), "Polymer", 0.004)
    block("Guarded process deck", (0, 0.675, 0), (1.47, 0.11, 0.87), "BrushedMetal", 0.017)
    block("Guard rear panel", (0, 1.025, 0.362), (1.40, 0.65, 0.093), "FixtureWhite", 0.015)
    block("Guarded fixture plate", (-0.21, 0.753, 0.02), (.66, .033, .51), "BrushedMetal", .008)
    for i in range(6):
        block("Fixture plate slot", (-.474 + i * .105, .771, .02), (.035, .006, .42), "Polymer", .001)
    revolve("Enclosed spindle housing", [(.88,.054), (.94,.066), (1.07,.099), (1.33,.099)],
            "BrushedMetal", center=(-.238,0,.069))
    block("Motor casting", (-.236, 1.306, .118), (.244, .147, .267), "FormedTeal", .015)
    block("Guard interlock housing", (-.54, 1.269, -.276), (.095, .123, .063), "Polymer", .007)
    for side in (-1, 1):
        block("Barrier side", (side * 0.665, 1.027, 0.123), (0.085, 0.65, 0.55), "FixtureWhite", 0.017)
        block("Front guard upright", (side * 0.65, 1.026, -0.334), (0.088, 0.68, 0.096), "FormedTeal", 0.014)
    block("Protective glazing", (-0.125, 1.015, -0.345), (0.95, 0.571, 0.031), "OpticalClear", 0.012)
    block("Guard handle", (-0.489, 0.995, -0.38), (0.042, 0.21, 0.058), "Polymer", 0.016)
    block("Guard header", (0, 1.368, -0.02), (1.44, 0.11, 0.77), "FormedTeal", 0.016)
    block("Control pod", (0.42, 1.087, -0.39), (0.320, 0.428, 0.105), "Polymer", 0.037)
    block("Closed-status display", (0.42, 1.174, -0.447), (0.252, 0.14, 0.018), "ScreenTeal", 0.009)
    block("Status indicator", (0.42, 1.184, -0.459), (0.134, 0.019, 0.009), "LightDiffuser", 0.004)
    revolve("Emergency-stop guard", [(0, 0.045), (0.014, 0.046)], "SafetyAmber", axis="z", center=(0.42, 1.001, -0.469))
    revolve("Emergency stop, visual only", [(0, 0.031), (0.018, 0.033), (0.024, 0.027)],
            "SignalRed", axis="z", center=(0.42, 1.001, -0.486))


def return_sink():
    for x in (-0.51, 0.51):
        for z in (-0.22, 0.22):
            block("Stainless legs", (x, 0.407, z), (0.056, 0.805, 0.056), "BrushedMetal", 0.007)
        block("Cross member", (x, 0.177, 0), (0.055, 0.06, 0.48), "BrushedMetal", 0.009)
    block("Stainless deck", (0, 0.87, 0), (1.16, 0.09, 0.559), "BrushedMetal", 0.025)
    block("Splashback", (0, 0.967, 0.255), (1.15, 0.173, 0.049), "BrushedMetal", 0.014)
    block("Inset sink basin", (-0.173, 0.921, -0.024), (0.51, 0.015, 0.374), "Polymer", 0.063)
    block("Sink depression", (-0.173, 0.924, -0.024), (0.413, 0.015, 0.286), "FormedTeal", 0.044)
    for i in range(5):
        block("Drainboard rib", (0.254 + i * 0.053, 0.922, -0.024), (0.014, 0.012, 0.32), "FixtureWhite", 0.004)
    faucet = [(-0.14, 1.067, 0.205), (-0.14, 1.264, 0.205), (-0.14, 1.302, 0.175),
              (-0.14, 1.301, 0.105), (-0.14, 1.251, 0.033)]
    tube("Gooseneck faucet", faucet, (0.019, 0.019), "BrushedMetal", hint=(1, 0, 0), sides=16)
    block("Mixer lever", (-0.14, 1.082, 0.134), (0.129, 0.034, 0.027), "BrushedMetal", 0.008)


def quarantine_bin():
    block("Defective equipment container", (0, 0.11, 0), (0.436, 0.215, 0.35), "SignalRed", 0.039)
    block("Hinged quarantine lid", (0, 0.231, 0), (0.465, 0.056, 0.367), "SignalRed", 0.025)
    tube("Lid carry grip", [(-0.087, 0.247, 0.015), (-0.079, 0.285, 0.015),
                          (0.079, 0.285, 0.015), (0.087, 0.247, 0.015)], (0.016, 0.015), "Polymer")
    block("Quarantine label backing", (0, 0.117, -0.178), (0.268, 0.090, 0.011), "Paper", 0.007)
    block("Quarantine label stripe", (0, 0.143, -0.185), (0.245, 0.015, 0.008), "SignalRed", 0.001)


def return_tray():
    block("Clean PPE tray base", (0,.022,0), (.61,.042,.36), "StorageGray", .017)
    for z in (-.171,.171):
        block("Tray rim", (0,.068,z), (.615,.071,.030), "StorageGray", .008)
    for x in (-.295,.295):
        block("Rim end", (x,.068,0), (.028,.071,.336), "StorageGray", .007)
    block("Adjustable separator", (.081,.063,0), (.021,.076,.337), "FixtureWhite", .006)
    block("Snap-in inventory strip", (0,.07,-.186), (.21,.036,.013), "LabelStock", .004)


def waste_bin():
    revolve("Powder-coated bin body", [(0,.113),(.02,.130),(.47,.159),(.542,.163),(.549,.158)],
            "PowderCoat")
    revolve("Separate lid and bezel", [(.546,.165),(.569,.167),(.582,.151),(.588,.104)], "Polymer")
    block("Rubber foot pedal", (0,.037,-.137), (.117,.027,.11), "Rubber", .011)
    block("Inventory label plate", (0,.354,-.151), (.099,.051,.004), "LabelStock", .004)


def care_kit():
    for i in range(4):
        block("Folded microfiber cloth", (-.102,.009 + .012 * i,-.025 + .002 * i), (.259,.013,.191),
              "Webbing", .006)
    x = .104
    revolve("Care container", [(.004,.042),(.014,.052),(.096,.052),(.125,.040),(.146,.023)],
            "FixtureWhite", center=(x,0,.029))
    revolve("Nozzle base", [(.142,.027),(.163,.027),(.167,.024)], "FormedTeal", center=(x,0,.029))
    block("Trigger dispenser head", (x,.181,.022), (.065,.036,.081), "FormedTeal", .010)
    block("Printed product label", (x,.068,-.024), (.050,.048,.004), "LabelStock", .002)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :]
    out = Path(args[0]).resolve()
    out.mkdir(parents=True, exist_ok=True)
    COLORS.update({"StorageGray": (.35,.38,.39,1), "PowderCoat": (.19,.25,.27,1)})
    for name, create in [("InspectionLamp", lamp), ("FitHeadform", headform), ("GuardedMachine", guarded_machine),
                         ("ReturnSink", return_sink), ("QuarantineBin", quarantine_bin),
                         ("ReturnTray", return_tray), ("WasteBin", waste_bin), ("CareKit", care_kit)]:
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete(use_global=False)
        create()
        bpy.context.scene.unit_settings.system = "METRIC"
        bpy.ops.export_scene.fbx(filepath=str(out / (name + ".fbx")), object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 apply_scale_options="FBX_SCALE_UNITS", use_mesh_modifiers=True, mesh_smooth_type="FACE")
        print(f"Workshop fixture {name}: {len(bpy.context.scene.objects)} components")
