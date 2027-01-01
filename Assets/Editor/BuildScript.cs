using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    [MenuItem("Tools/Build WebGL")]
    public static void BuildWebGL()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        string locationPathName = "build";

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
        buildPlayerOptions.scenes = scenes;
        buildPlayerOptions.locationPathName = locationPathName;
        buildPlayerOptions.target = BuildTarget.WebGL;
        buildPlayerOptions.options = BuildOptions.None;

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log("WebGL Build Succeeded: " + summary.totalSize + " bytes");
            string sourcePrivacy = "privacy/index.html";
            string destPrivacyDir = "build/privacy";
            string destPrivacy = "build/privacy/index.html";
            if (System.IO.File.Exists(sourcePrivacy))
            {
                if (!System.IO.Directory.Exists(destPrivacyDir))
                {
                    System.IO.Directory.CreateDirectory(destPrivacyDir);
                }
                System.IO.File.Copy(sourcePrivacy, destPrivacy, true);
                Debug.Log("Restored privacy/index.html to build directory.");
            }
        }
        else if (summary.result == BuildResult.Failed)
        {
            Debug.LogError("WebGL Build Failed: " + summary.totalErrors + " errors");
            throw new InvalidOperationException("WebGL Build Failed!");
        }
    }
}
