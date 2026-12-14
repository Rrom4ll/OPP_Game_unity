import dungeon.game.Game;
import dungeon.review.ReviewScenarios;
import dungeon.swing.GameController;
import dungeon.swing.GamePanel;
import java.awt.Graphics2D;
import java.awt.image.BufferedImage;
import java.nio.file.*;
import javax.imageio.ImageIO;
import javax.swing.SwingUtilities;

/** Renders unchanged copied Java game at the same size as the Unity capture. */
public final class ExportJavaFrame {
    public static void main(String[] args) throws Exception {
        String scenario = args[0];
        int width = Integer.parseInt(args[1]), height = Integer.parseInt(args[2]);
        Path output = Path.of(args[3]);
        Files.createDirectories(output.toAbsolutePath().getParent());
        SwingUtilities.invokeAndWait(() -> {
            try {
                Game game = ReviewScenarios.createScenario(scenario);
                GameController controller = new GameController(game);
                GamePanel panel = new GamePanel(controller);
                panel.setSize(width, height);
                controller.getPresentation().timeSeconds = 0;
                BufferedImage frame = new BufferedImage(width, height, BufferedImage.TYPE_INT_ARGB);
                Graphics2D graphics = frame.createGraphics();
                try { panel.paint(graphics); } finally { graphics.dispose(); }
                ImageIO.write(frame, "png", output.toFile());
                controller.closeAudio();
            } catch (Exception error) { throw new RuntimeException(error); }
        });
        System.out.println("Original Java frame: " + output);
    }
}
