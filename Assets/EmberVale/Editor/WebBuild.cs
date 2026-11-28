using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>One-click WebGL build for the playable browser demo.</summary>
public static class WebBuild
{
    [MenuItem("EmberVale/Build WebGL")]
    public static void Build()
    {
        PlayerSettings.productName = "The Ember Vale";
        PlayerSettings.companyName = "Habex Studios";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory("Builds");
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/WebGL",
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        File.WriteAllText("Builds/webgl_result.txt", report.summary.result + " size=" + report.summary.totalSize + " time=" + report.summary.totalTime + " errors=" + report.summary.totalErrors);
        Debug.Log("EmberVale WebGL build: " + report.summary.result);
    }
}
