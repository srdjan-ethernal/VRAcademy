using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace VRAcademy.Environment.Editor
{
    sealed class NorthWorksModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (assetPath != NorthWorksBuilder.Model) return;
            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = false;
            importer.addCollider = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }

        void OnPostprocessModel(GameObject model)
        {
            if (assetPath != NorthWorksBuilder.Model) return;
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mesh.transform.parent.name.StartsWith("COL_", StringComparison.Ordinal)) continue;
                var bounds = mesh.sharedMesh.bounds;
                var box = mesh.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                Object.DestroyImmediate(mesh.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(mesh);
            }
        }
    }

    public static class NorthWorksBuilder
    {
        internal const string Root = "Assets/NorthWorks";
        internal const string Model = Root + "/Models/NorthWorks.fbx";
        const string Prefab = Root + "/Prefabs/NorthWorks.prefab";
        const string Scene = Root + "/Scenes/NorthWorks.unity";
        static readonly string[] Codes = { "working-at-heights", "forklift-safety", "confined-space-entry", "gas-leak-response" };
        static readonly string[] Names = { "WorkingAtHeights", "ForkliftSafety", "ConfinedSpaceEntry", "GasLeakResponse" };
        static readonly string[] Reusable = { "Forklift", "FreightPallet", "PalletRacking", "HarnessInspectionRack",
            "RetrievalTripod", "Ventilator", "AttendantStation", "GasRegulationSkid", "BottleCage", "AlarmPanel", "FixedGasDetector", "MusterPoint" };

        [Serializable] class Palette { public Entry[] materials; }
        [Serializable] class Entry { public string name; public float[] color; public float metallic; public float roughness; }

        static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

        static Dictionary<string,Material> Materials()
        {
            var palette = JsonUtility.FromJson<Palette>(File.ReadAllText(Root + "/Models/NorthWorksPalette.json"));
            var result = new Dictionary<string,Material>();
            var shader = Shader.Find("Standard") ?? throw new InvalidOperationException("Built-in Standard shader required.");
            foreach (var entry in palette.materials)
            {
                string path = Root + "/Materials/" + entry.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                var rgb = entry.color;
                mat.color = new Color(rgb[0],rgb[1],rgb[2]).gamma;
                mat.SetFloat("_Metallic", entry.metallic);
                mat.SetFloat("_Glossiness", 1-entry.roughness);
                if (entry.name == "Concrete" || entry.name == "Plywood")
                {
                    var texture = entry.name == "Concrete" ? "Concrete" : "Bench";
                    mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+texture+".jpg");
                    mat.color = Color.white;
                    var normalFile = Root+"/Textures/"+texture+"Normal.jpg";
                    var ti = (TextureImporter)AssetImporter.GetAtPath(normalFile);
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                    mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalFile));
                    mat.SetFloat("_BumpScale",.38f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
                result[entry.name] = mat;
            }
            return result;
        }

        [MenuItem("VR Academy/North Works/Rebuild environment and package")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var dir in new[] {"Materials","Prefabs","Scenes"})
                if (!AssetDatabase.IsValidFolder(Root+"/"+dir)) AssetDatabase.CreateFolder(Root,dir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (!asset) throw new InvalidOperationException("NorthWorks model could not be imported.");
            var meshRoot = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(meshRoot,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var materials = Materials();
            foreach (var renderer in meshRoot.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m && materials.TryGetValue(m.name,out var known)
                    ? known : throw new InvalidOperationException("Missing material: "+(m ? m.name : "(null)"))).ToArray();
            var facility = new GameObject("NorthWorks");
            meshRoot.transform.SetParent(facility.transform,false);
            var config = facility.AddComponent<NorthWorksFacility>();
            config.FullEnvelope=Find(meshRoot.transform,"FullEnvelope").gameObject;
            foreach (var node in config.FullEnvelope.GetComponentsInChildren<Transform>())
                if (node.name.StartsWith("LampPoint",StringComparison.Ordinal))
                {
                    var lamp=node.gameObject.AddComponent<Light>();
                    lamp.type=LightType.Point; lamp.range=9; lamp.intensity=1.4f;
                    lamp.color=new Color(1,.96f,.87f); lamp.shadows=LightShadows.None;
                }
            config.SetEnclosed(false);
            config.Stations = new NorthWorksFacility.Station[Codes.Length];
            var spawns = new GameObject("Player starts").transform;
            spawns.SetParent(facility.transform,false);
            for (int i=0;i<Codes.Length;i++)
            {
                var zone=Find(meshRoot.transform,"Zone_"+(i+1).ToString("00")+"_"+Names[i]);
                var marker=Find(zone,"Spawn_"+Names[i]);
                var spawn=new GameObject(Codes[i]).transform;
                spawn.SetParent(spawns,false);
                spawn.position=marker.position;
                spawn.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(zone.position-spawn.position,Vector3.up));
                config.Stations[i]=new NorthWorksFacility.Station{CourseCode=Codes[i],Spawn=spawn,Zone=zone};
            }
            foreach (var name in Reusable)
            {
                var source=Find(meshRoot.transform,name);
                var copy=Object.Instantiate(source.gameObject,Vector3.zero,source.rotation);
                copy.name=name;
                copy.transform.localScale=source.lossyScale;
                PrefabUtility.SaveAsPrefabAsset(copy,Root+"/Prefabs/"+name+".prefab");
                Object.DestroyImmediate(copy);
            }
            Physics.SyncTransforms();
            foreach (var station in config.Stations)
                if (!Physics.Raycast(station.Spawn.position+Vector3.up*.40f,Vector3.down,out _,.60f))
                    throw new InvalidOperationException("No floor at "+station.CourseCode);
            var colliders=facility.GetComponentsInChildren<BoxCollider>();
            var floor=colliders.Single(c=>c.transform.parent.name=="COL_Slab");
            Vector3 size=floor.bounds.size;
            if (Mathf.Abs(size.x-27)>.1f || Mathf.Abs(size.z-20)>.1f || Mathf.Abs(size.y-.46f)>.03f)
                throw new InvalidOperationException("Incorrect import scale / axis: "+size);
            var ramp=colliders.Single(c=>c.transform.parent.name=="COL_StairRamp");
            var deck=colliders.Single(c=>c.transform.parent.name=="COL_InteriorDeck");
            if (!Physics.Raycast(ramp.bounds.center+Vector3.up*2,Vector3.down,out _,3f) ||
                !Physics.Raycast(deck.bounds.center+Vector3.up*.3f,Vector3.down,out _,.6f))
                throw new InvalidOperationException("Missing walkable access surface.");
            var station3=config.Stations[2].Zone;
            var back=colliders.Single(c=>c.transform.parent.name=="COL_RearHead");
            var inward=Vector3.ProjectOnPlane(back.bounds.center-station3.position,Vector3.up).normalized;
            var entrance=station3.position-inward*1.30f+Vector3.up*1.82f;
            if (Physics.Raycast(entrance,inward,out var blocked,1.3f))
                throw new InvalidOperationException("Manway blocked: "+blocked.collider.name);

            var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(facility,Prefab,InteractionMode.AutomatedAction);
            if (!prefab) throw new InvalidOperationException("Could not save facility prefab.");
            var east=(config.Stations[3].Zone.position-config.Stations[1].Zone.position).normalized;
            var north=Vector3.ProjectOnPlane(config.Stations[0].Zone.position-config.Stations[1].Zone.position,east).normalized;
            var camera=new GameObject("Facility overview",typeof(Camera)).GetComponent<Camera>();
            camera.transform.position=24*east-35*north+27*Vector3.up;
            camera.transform.LookAt(Vector3.up*1.4f);
            camera.orthographic=true; camera.orthographicSize=13.4f;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.78f,.82f,.81f);
            camera.tag="MainCamera";
            camera.nearClipPlane=.07f;
            camera.gameObject.AddComponent<NorthWorksReview>().Facility=config;
            var sun=new GameObject("Loading bay daylight",typeof(Light)).GetComponent<Light>();
            sun.type=LightType.Directional; sun.intensity=1.25f; sun.shadows=LightShadows.Soft;
            sun.transform.rotation=Quaternion.LookRotation(.52f*east+.63f*north-Vector3.up);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.78f,.84f,.9f);
            RenderSettings.ambientEquatorColor=new Color(.63f,.66f,.64f);
            RenderSettings.ambientGroundColor=new Color(.38f,.4f,.39f);
            if (!EditorSceneManager.SaveScene(scene,Scene)) throw new InvalidOperationException("Could not save sample scene.");
            AssetDatabase.SaveAssets();
            AssetDatabase.ExportPackage(Root,Path.GetFullPath("../NorthWorks.unitypackage"),ExportPackageOptions.Recurse);
            Debug.Log("NORTH WORKS VALIDATED: four starts, "+colliders.Length+" colliders, clear manway, "+Reusable.Length+" separate prefabs.");
        }
    }
}
