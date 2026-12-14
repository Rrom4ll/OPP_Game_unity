// Prepares Unity meshes for all rooms. Pixel captures use Pipeline capture game_view.
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using SunkenWard.Core.Game;
using SunkenWard.Core.Review;
using SunkenWard.Presentation;
using SunkenWard.Runtime;

if (!Application.isPlaying) throw new InvalidOperationException("Play Mode is required.");
var runner = UnityEngine.Object.FindAnyObjectByType<SunkenWardRunner>();
if (runner == null || runner.Router == null) throw new InvalidOperationException("No initialized game runner.");
int scenes = 0, maxBatches = 0, maxVertices = 0;
foreach (var scenario in ReviewScenarios.getAll())
{
    runner.LoadScenario(scenario.getId());
    runner.RenderFrameNow();
    if (runner.LastBatchLayerCount <= 0) throw new Exception("No batches: " + scenario.getId());
    maxBatches = Math.Max(maxBatches, runner.LastBatchLayerCount);
    object graphics = typeof(SunkenWardRunner).GetField("_graphics", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(runner);
    var layers = (IEnumerable)graphics.GetType().GetField("_layers", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(graphics);
    foreach (object layer in layers)
    {
        var mesh = (Mesh)layer.GetType().GetField("Mesh").GetValue(layer);
        if (mesh.indexFormat != IndexFormat.UInt16 || mesh.vertexCount > 56000)
            throw new Exception("Canvas mesh contract violated: " + scenario.getId());
        maxVertices = Math.Max(maxVertices, mesh.vertexCount);
    }
    scenes++;
}
// Death must occur during an actual enemy phase so the fatal-hit animation has
// correct before/after HP, as in normal gameplay.
var game = Game.createFixedMapFixture();
game.getPlayer().setPosition(7, 7);
game.getPlayer().takeDamage(game.getPlayer().getHp() - 1);
runner.LoadGame(game);
var surface = runner.Router.ActiveGameSurface;
for (int turn = 0; turn < 20 && !game.isGameOver(); turn++)
{
    surface.getController().executeCoreAction("A");
    surface.completeAnimations();
}
surface.completeAnimations();
if (surface.getController().getOverlay() != OverlayMode.GAME_OVER) throw new Exception("Game Over missing.");
surface.onKeyPressed("R"); surface.onKeyReleased("R");
if (!game.getPlayer().isAlive()) throw new Exception("Restart did not recover player.");
runner.ShowMainMenu();
return new { meshPreparedScenarios = scenes, maxBatches, maxVertices, gameOverAndRestart = true,
    frame = Time.frameCount, note = "Mesh preparation; GPU captures are checked separately." };
