using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PpeTrainingBuild
{
    private const string PreviewScene = "Assets/PpeWorkshop.unity";

    [MenuItem("VR Academy/Build PPE browser preview")]
    public static void BuildWeb() => Build("Builds/PpeWeb", forPortal: false);

    [MenuItem("VR Academy/Build PPE for portal")]
    public static void BuildPortalWeb() => Build("Builds/PpePortalWeb", forPortal: true);

    private static void Build(string output, bool forPortal)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviewScene) == null)
        {
            if (File.Exists(PreviewScene))
                throw new InvalidOperationException("The PPE scene exists but could not be loaded.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, PreviewScene))
                throw new InvalidOperationException("Could not save the PPE workshop scene.");
        }

        PlayerSettings.productName = "VR Academy PPE";
        PlayerSettings.companyName = "VR Academy";
        // The browser preview generates props and IMGUI controls at runtime.
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.WebGL.compressionFormat = forPortal ? WebGLCompressionFormat.Brotli : WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = forPortal;
        PlayerSettings.WebGL.nameFilesAsHashes = forPortal;
        PlayerSettings.WebGL.template = "PROJECT:PpePreview";
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { PreviewScene },
            target = BuildTarget.WebGL,
            locationPathName = output
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("PPE Web build: " + report.summary.result);
        if (forPortal) KeepBrotliRoutes(output);
    }

    // Keep the existing ASP.NET MIME/encoding rules. Unity's fallback detects the
    // payload marker, not the suffix, when a static host omits Content-Encoding.
    private static void KeepBrotliRoutes(string output)
    {
        var index = Path.Combine(output, "index.html");
        var html = File.ReadAllText(index);
        var build = Path.Combine(output, "Build");
        foreach (var type in new[] { "data", "framework.js", "wasm" })
        {
            var match = System.Text.RegularExpressions.Regex.Match(html,
                @"[0-9a-f]{32}\." + System.Text.RegularExpressions.Regex.Escape(type) + @"\.unityweb");
            if (!match.Success) throw new InvalidOperationException("Missing compressed PPE asset: " + type);
            var name = Path.ChangeExtension(match.Value, ".br");
            File.Copy(Path.Combine(build, match.Value), Path.Combine(build, name), true);
            File.Delete(Path.Combine(build, match.Value));
            html = html.Replace(match.Value, name);
        }
        File.WriteAllText(index, html);
    }
}
