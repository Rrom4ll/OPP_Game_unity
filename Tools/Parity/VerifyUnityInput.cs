using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SunkenWard.Core.Game;
using SunkenWard.Core.World;
using SunkenWard.Presentation;
using SunkenWard.Presentation.Menu;
using SunkenWard.Runtime;

if (!Application.isPlaying) throw new InvalidOperationException("Play Mode is required.");
var runner = UnityEngine.Object.FindAnyObjectByType<SunkenWardRunner>();
if (runner == null) throw new InvalidOperationException("No active game runner.");
int checks = 0;
void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
async Task Frames(int count)
{
    int target = Time.frameCount + count;
    DateTime deadline = DateTime.UtcNow.AddSeconds(8);
    while (Time.frameCount < target)
    {
        if (DateTime.UtcNow > deadline) throw new TimeoutException("Play Mode frames stopped advancing.");
        await Task.Delay(20);
    }
}
var previousKeyboard = Keyboard.current;
var previousMouse = Mouse.current;
var keyboard = InputSystem.AddDevice<Keyboard>("SunkenWardVerificationKeyboard");
var mouse = InputSystem.AddDevice<Mouse>("SunkenWardVerificationMouse");
async Task Press(Key key, int holdFrames = 2)
{
    keyboard.MakeCurrent();
    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
    await Frames(holdFrames);
    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    await Frames(2);
}
try
{
    runner.ShowMainMenu();
    await Frames(3);
    Check(runner.Router.CurrentScreen == AppRouter.Screen.MAIN_MENU, "Main menu missing.");
    await Press(Key.Enter);
    Check(runner.Router.CurrentScreen == AppRouter.Screen.CLASS_SELECT, "Enter did not open class selection through Input System.");
    await Press(Key.Enter);
    Check(runner.Router.CurrentScreen == AppRouter.Screen.GAMEPLAY, "Enter did not start selected class.");
    var surface = runner.Router.ActiveGameSurface;
    var game = surface.getGame();
    Check(game.getPlayer().getAdventurerClass() == AdventurerClass.VANGUARD, "Wrong selected class.");
    int turn = game.getWorldTurn();
    Direction facing = game.getPlayer().getDirection();
    await Press(Key.D, 12);
    await Frames(10);
    Check(game.getWorldTurn() == turn + 1, "Holding D must consume exactly one turn.");
    Check(game.getPlayer().getDirection() == facing.turnRight(), "D did not rotate right.");
    await Press(Key.A);
    await Frames(10);
    Check(game.getPlayer().getDirection() == facing, "A did not rotate back.");
    var shortcuts = new[] {
        (Key.I, OverlayMode.INVENTORY), (Key.E, OverlayMode.SKILLS),
        (Key.P, OverlayMode.CHARACTER), (Key.M, OverlayMode.MAP), (Key.F3, OverlayMode.JOURNAL)
    };
    foreach (var shortcut in shortcuts)
    {
        await Press(shortcut.Item1);
        Check(surface.getController().getOverlay() == shortcut.Item2, "Shortcut failed: " + shortcut.Item1);
        await Press(Key.Escape);
        Check(surface.getController().getOverlay() == OverlayMode.NONE, "Escape did not close " + shortcut.Item2);
    }
    await Press(Key.Escape);
    Check(surface.getController().getOverlay() == OverlayMode.PAUSE, "Escape did not pause.");
    await Press(Key.Escape);
    Check(surface.getController().getOverlay() == OverlayMode.NONE, "Escape did not resume.");
    Check(game.getWorldTurn() == turn + 2, "Read-only overlays consumed a world turn.");
    var clips = Resources.LoadAll<AudioClip>("audio");
    Check(clips.Length == 34, "Expected all 34 original audio resources.");
    foreach (var clip in clips) Check(clip.samples > 0 && clip.length > 0, "Invalid audio resource: " + clip.name);
    var sources = runner.GetComponentsInChildren<AudioSource>();
    bool audioPlaying = false;
    foreach (var source in sources) if (source.clip != null && source.isPlaying) audioPlaying = true;
    Check(audioPlaying, "Background audio did not start.");
    runner.ShowMainMenu();
    await Frames(4);
    // Same New Run button position observed in the 1920x1080 menu capture.
    if (Screen.width == 1920 && Screen.height == 1080)
    {
        mouse.MakeCurrent();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(240, 1080 - 543), buttons = 0 });
        await Frames(2);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(240, 1080 - 543), buttons = 1 });
        await Frames(2);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(240, 1080 - 543), buttons = 0 });
        await Frames(2);
        Check(runner.Router.CurrentScreen == AppRouter.Screen.CLASS_SELECT, "Mouse New Run click did not open class selection.");
    }
    return new { passed = checks, frame = Time.frameCount, audioClips = clips.Length,
        audioPlaying, batches = runner.LastBatchLayerCount, screen = runner.Router.CurrentScreen.ToString() };
}
finally
{
    InputSystem.RemoveDevice(keyboard);
    InputSystem.RemoveDevice(mouse);
    previousKeyboard?.MakeCurrent();
    previousMouse?.MakeCurrent();
    runner.Router.clearHeldKeys();
}
