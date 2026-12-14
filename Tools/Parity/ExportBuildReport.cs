using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.Build.Reporting;
using UnityEngine;

var getter = typeof(BuildReport).GetMethod("GetLatestReport", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
var report = (BuildReport)getter.Invoke(null, null);
var warnings = report.steps.SelectMany(step => step.messages).Where(message => message.type == LogType.Warning)
    .Select(message => message.content).ToArray();
Directory.CreateDirectory("Verification");
File.WriteAllLines("Verification/windows-build-warnings.txt", warnings);
return new { result = report.summary.result.ToString(), errors = report.summary.totalErrors,
    warnings = report.summary.totalWarnings, warningMessages = warnings.Length,
    inferenceMessages = warnings.Count(message => message.Contains("com.unity.ai.inference")),
    otherExamples = warnings.Where(message => !message.Contains("com.unity.ai.inference")).Take(4).ToArray() };
