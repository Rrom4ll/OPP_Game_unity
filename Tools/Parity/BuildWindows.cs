// Execute with Unity Pipeline script eval --file; no project build settings are changed.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before building.");
var activeScene = SceneManager.GetActiveScene();
if (string.IsNullOrEmpty(activeScene.path)) throw new InvalidOperationException("The active scene has no saved path.");
if (activeScene.isDirty) throw new InvalidOperationException("The active scene has unsaved changes; preserve those before building.");
var output = Path.GetFullPath("Builds/SunkenWard/SunkenWard.exe");
Directory.CreateDirectory(Path.GetDirectoryName(output));
var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
{
    scenes = new[] { activeScene.path },
    locationPathName = output,
    target = BuildTarget.StandaloneWindows64,
    options = BuildOptions.None
});
return new
{
    result = report.summary.result.ToString(),
    errors = report.summary.totalErrors,
    warnings = report.summary.totalWarnings,
    bytes = report.summary.totalSize,
    seconds = report.summary.totalTime.TotalSeconds,
    executable = output
};
