using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using VRAcademy.Environment;

namespace VRAcademy.Heights.Editor
{
    public static class HeightsBuild
    {
        [MenuItem("VR Academy/North Works/Build Working at Heights preview")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/NorthWorks/Scenes/NorthWorks.unity");
            // Work in a copy. The reusable hall and its overview camera remain untouched.
            const string path = "Assets/Heights/WorkingAtHeights.unity";
            if(!EditorSceneManager.SaveScene(scene,path,true)) throw new InvalidOperationException(path);
            scene=EditorSceneManager.OpenScene(path);
            var cam=Camera.main;
            UnityEngine.Object.DestroyImmediate(cam.GetComponent<NorthWorksReview>());
            var runtime=new GameObject("HeightsTraining").AddComponent<HeightsTraining>();
            runtime.Facility=UnityEngine.Object.FindFirstObjectByType<NorthWorksFacility>();
            if(!runtime.Facility || !runtime.Facility.TryGetStation("working-at-heights",out _)) throw new InvalidOperationException("Missing station");
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save course scene.");
            PlayerSettings.companyName="VR Academy";
            PlayerSettings.productName="Working at Heights";
            PlayerSettings.WebGL.template="PROJECT:Heights";
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.threadsSupport=false;
            PlayerSettings.WebGL.nameFilesAsHashes=true;
            PlayerSettings.WebGL.dataCaching=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL,Il2CppCodeGeneration.OptimizeSize);
            var output=Path.GetFullPath("../Builds/WorkingAtHeights");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {scenes=new[]{path},target=BuildTarget.WebGL,locationPathName=output});
            if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("WebGL: "+report.summary.result);
            Debug.Log("HEIGHTS WEBGL READY: "+output);
        }
    }
}
