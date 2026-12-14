// Execute with Unity Pipeline script eval --file; this file is not imported into the game.
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

return new
{
    playing = Application.isPlaying,
    frame = Time.frameCount,
    time = Time.realtimeSinceStartupAsDouble,
    scene = SceneManager.GetActiveScene().path,
    screen = new { width = Screen.width, height = Screen.height },
    roots = SceneManager.GetActiveScene().GetRootGameObjects().Select(o => o.name).ToArray(),
    runtime = Resources.FindObjectsOfTypeAll<MonoBehaviour>()
        .Where(o => o != null && o.GetType().Namespace != null && o.GetType().Namespace.StartsWith("SunkenWard", StringComparison.Ordinal))
        .Select(o => new { type = o.GetType().FullName, name = o.gameObject.name, active = o.isActiveAndEnabled })
        .ToArray()
};
