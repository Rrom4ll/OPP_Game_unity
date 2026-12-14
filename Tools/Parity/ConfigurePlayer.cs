using UnityEditor;
using UnityEngine;

PlayerSettings.productName = "The Sunken Ward";
PlayerSettings.defaultScreenWidth = 1280;
PlayerSettings.defaultScreenHeight = 800;
PlayerSettings.defaultIsNativeResolution = false;
PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
return new { product = PlayerSettings.productName, width = PlayerSettings.defaultScreenWidth,
    height = PlayerSettings.defaultScreenHeight, mode = PlayerSettings.fullScreenMode.ToString() };
