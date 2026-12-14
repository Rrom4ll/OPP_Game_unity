using System;
using System.IO;
using SunkenWard.Core.Review;
using SunkenWard.Presentation.Gfx;
using SunkenWard.Presentation.Menu;

internal static class PresentationSmoke
{
    private static int paints;
    public static int Main()
    {
        SwPlatform.TextResources = new FileSystemTextResourceLoader("Assets/SunkenWard/Resources");
        SwPlatform.FontMeasurer = new JavaLayoutFontMeasurer(FallbackFontMeasurer.Instance,
            File.ReadAllText("Assets/SunkenWard/Resources/fonts/java-layout-metrics.txt"));
        var graphics = new NullSwGraphics(SwPlatform.FontMeasurer);
        var router = new AppRouter();
        try
        {
            PaintSizes(router, graphics);
            router.openSettings(); PaintSizes(router, graphics);
            Press(router, "ESC");
            router.showClassSelection(); PaintSizes(router, graphics);
            router.showMainMenu(); PaintSizes(router, graphics);
            int scenarios = 0;
            foreach (var scenario in ReviewScenarios.getAll())
            {
                router.startGame(ReviewScenarios.createScenario(scenario.getId()));
                PaintSizes(router, graphics);
                foreach (string key in new[] { "ENTER", "I", "ESC", "E", "ESC", "P", "ESC", "M", "ESC",
                    "F3", "ESC", "W", "A", "D", "S", "R", "1", "2", "3", "4", "G", "Z", "C", "F", "T" })
                {
                    Press(router, key);
                    for (int frame = 0; frame < 40; frame++) router.tick(1.0 / 30.0);
                    PaintSizes(router, graphics);
                }
                scenarios++;
            }
            Console.WriteLine("Presentation logic smoke: " + scenarios + " review scenarios, " + paints
                + " paint calls at 1024x720, 1280x800, 1920x1080; no exceptions. This does not validate GPU pixels/audio.");
            return 0;
        }
        finally { router.shutdown(); }
    }
    private static void Press(AppRouter router, string key)
    {
        router.onKeyPressed(key);
        router.onKeyReleased(key);
    }
    private static void PaintSizes(AppRouter router, ISwGraphics graphics)
    {
        foreach (var size in new[] { (1024, 720), (1280, 800), (1920, 1080) })
        {
            router.paint(graphics, size.Item1, size.Item2);
            paints++;
        }
    }
}
