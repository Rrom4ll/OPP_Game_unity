using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using SunkenWard.Presentation.Render;

internal static class ArtParity
{
    internal static int Verify(string manifestPath)
    {
        int count = 0;
        foreach (string line in File.ReadLines(manifestPath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split(' ', 2);
            string[] member = parts[0].Split('.', 2);
            Type owner = member[0] == "AsciiArt" ? typeof(AsciiArt) : typeof(RoleAsciiArt);
            var field = owner.GetField(member[1], BindingFlags.Static | BindingFlags.Public);
            if (field == null) throw new Exception("Missing original sprite: " + parts[0]);
            var sprite = (AsciiArt.Sprite)field.GetValue(null);
            using (var data = new MemoryStream())
            {
                foreach (string row in sprite.glyphs) AppendRow(data, row);
                data.WriteByte(0);
                foreach (string row in sprite.masks) AppendRow(data, row);
                string actual = Convert.ToHexString(SHA256.HashData(data.ToArray())).ToLowerInvariant();
                if (actual != parts[1]) throw new Exception("Original ASCII mismatch: " + parts[0]);
            }
            if (sprite.glyphs.Length != sprite.height || sprite.masks.Length != sprite.height)
                throw new Exception("Invalid sprite height: " + parts[0]);
            for (int row = 0; row < sprite.height; row++)
                if (sprite.glyphs[row].Length != sprite.width || sprite.masks[row].Length != sprite.width)
                    throw new Exception("Invalid padded row: " + parts[0]);
            count++;
        }
        Console.WriteLine("Java/C# ASCII parity: all " + count + " sprites match original glyph/mask SHA-256 hashes.");
        return count;
    }

    private static void AppendRow(Stream stream, string row)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(row + "\n");
        stream.Write(bytes, 0, bytes.Length);
    }
}
