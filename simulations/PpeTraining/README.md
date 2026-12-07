# VR Academy: Personal Protective Equipment

A self-contained Unity 6 practice project for the existing catalog course
`personal-protective-equipment`. The workshop is generated in Unity, and its
equipment and fixtures are authored in Blender 5.3. The web build uses bundled
assets and needs no remote services.

## Run and build

1. Activate an editor license in Unity Hub and open this folder with Unity
   `6000.5.1f1` and the Web Build Support module.
2. Open `Assets/PpeWorkshop.unity` and press Play to run the training. The
   language toggle is available throughout the exercise; the web player also
   accepts `?Language=sr`.
3. Run **VR Academy > Build PPE browser preview** to export to `Builds/PpeWeb`.
   Serve that directory over HTTP or HTTPS rather than opening its HTML as a file.
4. Run **VR Academy > Build PPE for portal** to export Brotli files with
   content-addressed names to `Builds/PpePortalWeb`. The portal serves the
   generated `index.html`, icon and `Build/` under `unity/ppe/`.

The portal build also includes Unity's Brotli decompression fallback for static
hosts such as GitHub Pages. The export retains the existing `.br` URLs so
Hetzner and Azure can still supply native encoding and WASM headers. To test
both serving modes, run `Tests/room-player.cjs <local-player-url>` with Node
and Playwright; set `PPE_RAW_BUILD` to the portal player's `Build` directory.

Run the assessment logic checks without Unity:

```text
dotnet run --project simulations/PpeTraining/Tests/PpeLessonChecks.csproj
```

Regenerate the Unity meshes and optional editable Blender masters from this
project folder:

```text
blender --background --factory-startup --python-exit-code 2 --python Tools/build_ppe_models.py -- Assets/Resources/PpeModels Builds/ModelSources
blender --background --factory-startup --python-exit-code 2 --python Tools/build_ppe_workshop.py -- Assets/Resources/PpeModels
blender --background --factory-startup --python-exit-code 2 --python Tools/build_ppe_furnishings.py -- Assets/Resources/PpeModels
```

## Content and limits

Five permanently stocked stations in workshop B-04 cover task assessment, collecting the correct
combination of equipment, close inspection of a defective lens, an entry check,
and equipment return. Select the 3D objects or use the matching controls. Drag
on the scene to look around; in the lens close-up, dragging turns the goggles.
The task panel can be collapsed without changing the current task. Each
decision gives feedback in English and Serbian, and the result shows a
breakdown by station. The room overview does not alter station progress.
Instructions, results, and room signs start in English by default and switch
to Serbian together when selected. The illustrated work order uses English.
The pass mark is 80% (four correct decisions out of five).
The design is informed by
[OSHA's PPE training topics](https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.132)
and is not a claim of compliance in any jurisdiction. Employers must adapt the
course to their actual equipment, risk assessment and required practical training.

The floor, wall and worktop use bundled 1K CC0 color, normal and roughness maps
from Poly Haven:
[Concrete Floor Worn 001](https://polyhaven.com/a/concrete_floor_worn_001),
[Plaster Grey 04](https://polyhaven.com/a/plaster_grey_04), and
[Plywood](https://polyhaven.com/a/plywood). The filtered environment reflection
uses [Industrial Workshop Foundry](https://polyhaven.com/a/industrial_workshop_foundry),
also CC0. No textures are fetched at runtime.

The dispatch office and workshop use adapted CC0 meshes with their original
UV color, normal, roughness, metallic and ambient-occlusion maps:
[Metal Office Desk](https://polyhaven.com/a/metal_office_desk),
[Classic Laptop](https://polyhaven.com/a/classic_laptop),
[Binder Notebook](https://polyhaven.com/a/binder_notebook),
[Wall Clock](https://polyhaven.com/a/wall_clock),
[Worn Metal Rack](https://polyhaven.com/a/worn_metal_rack),
[Tool Cart](https://polyhaven.com/a/tool_cart),
[Garden Gloves 01](https://polyhaven.com/a/garden_gloves_01),
[Metal Tool Chest](https://polyhaven.com/a/metal_tool_chest), and
[School Chair 01](https://polyhaven.com/a/SchoolChair_01).
The carpet and strap textures use
[Dirty Carpet](https://polyhaven.com/a/dirty_carpet) and
[Poly Wool Herringbone](https://polyhaven.com/a/poly_wool_herringbone).
To re-import the furniture, run `Tools/import_workshop_assets.py` in Blender
with the downloaded 1K glTF source directory and `Assets/Resources` as
arguments. The imported meshes and maps are bundled, so this step is not
needed to build the course.

## Training environments

The browser course picks **A / Foundry** (industrial workshop), **B / Precision**
(materials lab), or **C / Fieldworks** (service depot) at random on each load.
The upper-left room button allows an optional change before confirming the
first answer. All five stations keep the same environment. Practice again
starts a new attempt. Scoring, portal identifiers and language are independent
of this choice. For a reproducible preview add `?Room=Foundry`,
`?Room=Precision` or `?Room=Fieldworks` to the Unity player's URL.

Each room uses equipment, workbenches, wall fittings and office details from
its approved Blender scene; the larger five-station layout and interactive
targets are shared. Runtime meshes are bundled in `Assets/Resources/PpeRooms`;
Blender is not required to play or build the Unity course.

To regenerate the comparison with Blender 5.3, run the following from this
project directory in PowerShell (use your Blender executable in place of
`blender` when it is not on PATH):

```powershell
foreach ($design in 'A','B','C') {
    blender --background --factory-startup --python-exit-code 2 --python Tools/render_ppe_review.py -- $design Builds/DesignReview
    if ($LASTEXITCODE -ne 0) { break }
}
```

Open `Builds/DesignReview/index.html` directly to compare all three rooms or
switch to the equipment close-ups and dispatch office. Each single-design view links to the
full-resolution image and the Blender scene with its textures packed inside.
These offline renders are art references, not Unity screenshots. To regenerate
the runtime meshes from the editable scenes before a Unity build:

```text
blender -b --factory-startup --python-exit-code 2 -P Tools/export_ppe_rooms.py -- Builds/DesignReview Assets/Resources/PpeRooms
```

The portal starts the assigned course with its exam ID, enrollment ID and
language, but this release is practice only. The worker's **Check** page reads
the existing status without auto-passing this course. The worker completion
endpoint does not accept practice scores for PPE. Official assessment and headset
controls are separate from this browser release.
