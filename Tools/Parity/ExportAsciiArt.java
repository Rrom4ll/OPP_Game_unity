import java.lang.reflect.*;
import java.nio.charset.StandardCharsets;
import java.nio.file.*;
import java.security.MessageDigest;
import java.util.*;

/** Exports evaluated original sprite data, avoiding changes to either art or source. */
public final class ExportAsciiArt {
    public static void main(String[] args) throws Exception {
        Path output = Path.of(args[0]);
        Files.createDirectories(output);
        StringBuilder manifest = new StringBuilder();
        for (String name : List.of("AsciiArt", "RoleAsciiArt")) {
            Class<?> source = Class.forName("dungeon.swing.render." + name);
            StringBuilder code = new StringBuilder("// Exact evaluated glyph/mask data exported from the original Java game.\n"
                + "using System;\n\nnamespace SunkenWard.Presentation.Render\n{\n    public static class " + name + "\n    {\n");
            if (name.equals("AsciiArt")) code.append("""
                        public sealed class Sprite
                        {
                            public readonly string[] glyphs;
                            public readonly string[] masks;
                            public readonly int width;
                            public readonly int height;

                            public Sprite(string[] glyphs, string[] masks)
                            {
                                if (glyphs == null || masks == null || glyphs.Length != masks.Length)
                                    throw new ArgumentException("Glyph/mask height mismatch");
                                height = glyphs.Length;
                                for (int i = 0; i < height; i++)
                                    width = Math.Max(width, Math.Max(glyphs[i].Length, masks[i].Length));
                                this.glyphs = new string[height];
                                this.masks = new string[height];
                                for (int i = 0; i < height; i++)
                                {
                                    this.glyphs[i] = glyphs[i].PadRight(width);
                                    this.masks[i] = masks[i].PadRight(width);
                                }
                            }
                        }

                """);
            List<Field> sprites = new ArrayList<>();
            for (Field field : source.getDeclaredFields())
                if (Modifier.isStatic(field.getModifiers()) && field.getType().getSimpleName().equals("Sprite")) sprites.add(field);
            sprites.sort(Comparator.comparing(Field::getName));
            for (Field field : sprites) {
                field.setAccessible(true);
                Object sprite = field.get(null);
                Field glyphField = sprite.getClass().getDeclaredField("glyphs");
                Field maskField = sprite.getClass().getDeclaredField("masks");
                glyphField.setAccessible(true); maskField.setAccessible(true);
                String[] glyphs = (String[])glyphField.get(sprite);
                String[] masks = (String[])maskField.get(sprite);
                code.append("        public static readonly AsciiArt.Sprite ").append(field.getName())
                    .append(" = new AsciiArt.Sprite(\n            new string[]\n            {\n");
                for (String row : glyphs) code.append("                ").append(quote(row)).append(",\n");
                code.append("            },\n            new string[]\n            {\n");
                for (String row : masks) code.append("                ").append(quote(row)).append(",\n");
                code.append("            });\n\n");
                MessageDigest digest = MessageDigest.getInstance("SHA-256");
                for (String row : glyphs) { digest.update(row.getBytes(StandardCharsets.UTF_8)); digest.update((byte)'\n'); }
                digest.update((byte)0);
                for (String row : masks) { digest.update(row.getBytes(StandardCharsets.UTF_8)); digest.update((byte)'\n'); }
                manifest.append(name).append('.').append(field.getName()).append(' ')
                    .append(HexFormat.of().formatHex(digest.digest())).append('\n');
            }
            code.append("    }\n}\n");
            Files.writeString(output.resolve(name + ".cs"), code, StandardCharsets.UTF_8);
            System.out.println(name + ": exported " + sprites.size() + " original sprites");
        }
        Files.writeString(Path.of(args[1]), manifest, StandardCharsets.UTF_8);
    }
    private static String quote(String value) {
        StringBuilder out = new StringBuilder("\"");
        for (char c : value.toCharArray()) {
            switch (c) {
                case '\\' -> out.append("\\\\");
                case '"' -> out.append("\\\"");
                default -> out.append(c);
            }
        }
        return out.append('"').toString();
    }
}
