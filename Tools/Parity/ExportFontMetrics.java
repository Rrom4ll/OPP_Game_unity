import java.awt.*;
import java.awt.image.BufferedImage;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.util.*;

/** Captures the original Java layout metrics; this exports no operating-system font file. */
public final class ExportFontMetrics {
    public static void main(String[] args) throws Exception {
        var characters = new TreeSet<Character>();
        for (char c = 32; c < 127; c++) characters.add(c);
        try (var paths = Files.walk(Path.of(args[0]))) {
            for (Path path : paths.filter(p -> p.toString().endsWith(".java")).toList()) {
                for (char c : Files.readString(path, StandardCharsets.UTF_8).toCharArray())
                    if (c > 126 && !Character.isSurrogate(c) && !Character.isISOControl(c)) characters.add(c);
            }
        }
        String[] available = GraphicsEnvironment.getLocalGraphicsEnvironment().getAvailableFontFamilyNames();
        String mono = Font.MONOSPACED;
        outer: for (String preferred : new String[]{"Consolas", "Cascadia Mono", "DejaVu Sans Mono", "Lucida Console"}) {
            for (String found : available) if (found.equalsIgnoreCase(preferred)) { mono = found; break outer; }
        }
        Font pixel;
        try (var input = ExportFontMetrics.class.getResourceAsStream("/fonts/PixelifySans.ttf")) {
            pixel = Font.createFont(Font.TRUETYPE_FONT, input);
        }
        BufferedImage image = new BufferedImage(64, 64, BufferedImage.TYPE_INT_ARGB);
        Graphics2D graphics = image.createGraphics();
        graphics.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING, RenderingHints.VALUE_TEXT_ANTIALIAS_ON);
        graphics.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        StringBuilder out = new StringBuilder("# Java layout metrics; family 0=Pixelify Sans, 1=" + mono + "; no font binaries exported\n");
        StringBuilder samples = new StringBuilder("# family|bold|size|width|ascent|descent|height|text\n");
        int rows = 0;
        try {
            for (int family = 0; family < 2; family++) for (int bold = 0; bold < 2; bold++) for (int size = 8; size <= 80; size++) {
                Font font = (family == 0 ? pixel : new Font(mono, Font.PLAIN, size)).deriveFont(bold == 1 ? Font.BOLD : Font.PLAIN, (float)size);
                FontMetrics metrics = graphics.getFontMetrics(font);
                out.append(family).append('|').append(bold).append('|').append(size).append('|')
                    .append(metrics.getAscent()).append('|').append(metrics.getDescent()).append('|').append(metrics.getHeight());
                for (char c : characters) out.append('|').append((int)c).append(':').append(metrics.charWidth(c))
                    .append(':').append((float)font.getStringBounds(String.valueOf(c), graphics.getFontRenderContext()).getWidth());
                out.append('\n'); rows++;
                for (String text : new String[]{"FLOOR 1  ENTRY WARD", "HP 20/20", "Mana 10/10", "[E] Skill  [I] Inventory",
                        "Heavy Axe", "Vanguard", "Choose 1 of 3", "The Sunken Ward", "EAST >"}) {
                    samples.append(family).append('|').append(bold).append('|').append(size).append('|')
                        .append(metrics.stringWidth(text)).append('|').append(metrics.getAscent()).append('|')
                        .append(metrics.getDescent()).append('|').append(metrics.getHeight()).append('|').append(text).append('\n');
                }
            }
        } finally { graphics.dispose(); }
        Files.writeString(Path.of(args[1]), out, StandardCharsets.UTF_8);
        if (args.length > 2) Files.writeString(Path.of(args[2]), samples, StandardCharsets.UTF_8);
        System.out.println("Exported " + rows + " font metric rows / " + characters.size() + " characters, monospace=" + mono);
    }
}
