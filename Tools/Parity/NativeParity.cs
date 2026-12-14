using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using SunkenWard.Core.Util;

/// <summary>Compares the native core to recorded unchanged Java, command by command.</summary>
internal static class NativeParity
{
    private static int comparisons;
    private static int mismatches;
    private static int snapshots;
    private static int skippedReferences;
    private static string context;

    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--catalogs") return CompareCatalogs(args[1]);
        string root = args.Length > 0 ? args[0] : "Temp/parity/baselines";
        string pattern = args.Length > 1 ? args[1] : "*.jsonl";
        var assembly = typeof(JavaRandom).Assembly;
        Type gameType = assembly.GetType("SunkenWard.Core.Game.Game", true);
        Type classType = assembly.GetType("SunkenWard.Core.Game.AdventurerClass", true);
        Type reviewType = assembly.GetType("SunkenWard.Core.Review.ReviewScenarios", false);
        foreach (string path in Directory.GetFiles(root, pattern).OrderBy(p => p, StringComparer.Ordinal))
        {
            string file = Path.GetFileNameWithoutExtension(path);
            if (file == "rng") continue;
            object game = null;
            int step = 0;
            foreach (string line in File.ReadLines(path))
            {
                using (var doc = JsonDocument.Parse(line))
                {
                    var row = doc.RootElement;
                    long seed = row.GetProperty("legacy").GetProperty("seed").GetInt64();
                    if (game == null)
                    {
                        if (file.StartsWith("scenario-", StringComparison.Ordinal))
                        {
                            if (reviewType == null) throw new TypeLoadException("Native ReviewScenarios is not implemented yet.");
                            game = CallStatic(reviewType, "createScenario", file.Substring(9), seed);
                        }
                        else if (file.StartsWith("class-", StringComparison.Ordinal))
                        {
                            string className = file.Split('-')[1];
                            game = CallStatic(gameType, "createClassRun", seed, true, Enum.Parse(classType, className));
                        }
                        else game = Activator.CreateInstance(gameType, seed);
                    }
                    string command = row.GetProperty("command").GetString();
                    context = file + " step " + step + " [" + command + "]";
                    if (step++ > 0) Call(game, "handleCommand", command);
                    CompareDomain(row.GetProperty("domain"), game, "$domain");
                    MethodInfo legacyMethod = gameType.GetMethod("toStateJson", Type.EmptyTypes);
                    if (legacyMethod == null) Mismatch("$legacy", "Missing native Game.toStateJson()");
                    else
                    {
                        using (var actual = JsonDocument.Parse((string)legacyMethod.Invoke(game, null)))
                            CompareJson(row.GetProperty("legacy"), actual.RootElement, "$legacy");
                    }
                    snapshots++;
                }
            }
        }
        Console.WriteLine("Core parity: " + snapshots + " snapshots, " + comparisons + " compared values, "
            + mismatches + " mismatches. " + skippedReferences + " graph reference/opaque markers skipped.");
        return mismatches == 0 ? 0 : 1;
    }

    private static int CompareCatalogs(string path)
    {
        using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
        {
            foreach (JsonProperty catalog in doc.RootElement.EnumerateObject())
            {
                string[] segments = catalog.Name.Split('.');
                string package = char.ToUpperInvariant(segments[1][0]) + segments[1].Substring(1);
                Type type = typeof(JavaRandom).Assembly.GetType("SunkenWard.Core." + package + "." + segments[2], true);
                context = catalog.Name;
                foreach (JsonProperty member in catalog.Value.EnumerateObject())
                {
                    FieldInfo field = type.GetField(member.Name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field == null) Mismatch(member.Name, "Missing native catalog field");
                    else CompareDomain(member.Value, field.GetValue(null), "$catalog." + member.Name);
                }
            }
        }
        Console.WriteLine("Catalog parity: " + comparisons + " compared values, " + mismatches + " mismatches; "
            + skippedReferences + " shared/opaque references skipped.");
        return mismatches == 0 ? 0 : 1;
    }

    private static object CallStatic(Type type, string name, params object[] args)
    {
        return FindMethod(type, name, args).Invoke(null, args);
    }
    private static object Call(object value, string name, params object[] args)
    {
        return FindMethod(value.GetType(), name, args).Invoke(value, args);
    }
    private static MethodInfo FindMethod(Type type, string name, object[] args)
    {
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
        {
            if (method.Name != name || method.GetParameters().Length != args.Length) continue;
            var parameters = method.GetParameters();
            bool matches = true;
            for (int i = 0; i < args.Length; i++)
            {
                Type target = Nullable.GetUnderlyingType(parameters[i].ParameterType) ?? parameters[i].ParameterType;
                if (args[i] != null && !target.IsInstanceOfType(args[i])) { matches = false; break; }
            }
            if (matches) return method;
        }
        throw new MissingMethodException(type.FullName, name + "(" + args.Length + " arguments)");
    }

    private static void CompareDomain(JsonElement expected, object actual, string path)
    {
        if (expected.ValueKind == JsonValueKind.Object && expected.TryGetProperty("$ref", out _))
        { skippedReferences++; return; }
        if (expected.ValueKind == JsonValueKind.String && expected.GetString().StartsWith("<", StringComparison.Ordinal))
        { skippedReferences++; return; }
        comparisons++;
        if (expected.ValueKind == JsonValueKind.Null)
        { if (actual != null) Mismatch(path, "Expected null; native " + Display(actual)); return; }
        if (actual == null) { Mismatch(path, "Native null; expected " + expected.GetRawText()); return; }
        if (expected.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in expected.EnumerateObject())
            {
                if (!TryMember(actual, property.Name, out object member))
                    Mismatch(path + "." + property.Name, "Missing native field/map entry");
                else CompareDomain(property.Value, member, path + "." + property.Name);
            }
            return;
        }
        if (expected.ValueKind == JsonValueKind.Array)
        {
            List<object> sequence = Sequence(actual);
            if (sequence == null) { Mismatch(path, "Native value is not a sequence: " + Display(actual)); return; }
            if (sequence.Count != expected.GetArrayLength())
                Mismatch(path, "Array length Java=" + expected.GetArrayLength() + " C#=" + sequence.Count);
            for (int i = 0; i < Math.Min(sequence.Count, expected.GetArrayLength()); i++)
                CompareDomain(expected[i], sequence[i], path + "[" + i + "]");
            return;
        }
        if (expected.ValueKind == JsonValueKind.String)
        {
            if (ScalarName(actual) != expected.GetString())
                Mismatch(path, "Java=" + expected.GetRawText() + " C#=" + Display(actual));
            return;
        }
        if (expected.ValueKind == JsonValueKind.True || expected.ValueKind == JsonValueKind.False)
        {
            if (!(actual is bool value) || value != expected.GetBoolean())
                Mismatch(path, "Java=" + expected.GetRawText() + " C#=" + Display(actual));
            return;
        }
        if (expected.ValueKind == JsonValueKind.Number)
        {
            try
            {
                if (expected.GetDecimal() != Convert.ToDecimal(actual, CultureInfo.InvariantCulture))
                    Mismatch(path, "Java=" + expected.GetRawText() + " C#=" + Display(actual));
            }
            catch (Exception) { Mismatch(path, "Incompatible numeric value: " + Display(actual)); }
        }
    }

    private static bool TryMember(object value, string name, out object member)
    {
        if (value is IDictionary map)
        {
            foreach (object key in map.Keys)
                if (Convert.ToString(key, CultureInfo.InvariantCulture) == name) { member = map[key]; return true; }
            member = null; return false;
        }
        string declaredClass = null;
        int separator = name.IndexOf('.');
        if (separator > 0) { declaredClass = name.Substring(0, separator); name = name.Substring(separator + 1); }
        for (Type type = value.GetType(); type != null && type != typeof(object); type = type.BaseType)
        {
            if (declaredClass != null && type.Name != declaredClass) continue;
            foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                string normalized = field.Name.TrimStart('_');
                if (normalized.StartsWith("<", StringComparison.Ordinal) && normalized.Contains(">"))
                    normalized = normalized.Substring(1, normalized.IndexOf('>') - 1);
                if (normalized == name) { member = field.GetValue(value); return true; }
            }
            PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property != null && property.GetIndexParameters().Length == 0) { member = property.GetValue(value); return true; }
        }
        member = null; return false;
    }

    private static List<object> Sequence(object value)
    {
        if (value is Array array && array.Rank > 1)
        {
            var rows = new List<object>();
            if (array.Rank != 2) return null;
            for (int y = 0; y < array.GetLength(0); y++)
            {
                var row = new List<object>();
                for (int x = 0; x < array.GetLength(1); x++) row.Add(array.GetValue(y, x));
                rows.Add(row);
            }
            return rows;
        }
        if (!(value is IEnumerable sequence) || value is string) return null;
        var items = new List<object>();
        foreach (object item in sequence) items.Add(item);
        if (value.GetType().GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISet<>)))
            items.Sort((a, b) => string.CompareOrdinal(SetSortKey(a), SetSortKey(b)));
        return items;
    }

    private static string SetSortKey(object value)
    {
        // The Java exporter sorts sets by String.valueOf. Java coordinate records
        // include their fields in toString; CLR structs do not, so reproduce that
        // representation before comparing an unordered set's canonical sequence.
        if (value != null && !(value is IConvertible) && TryMember(value, "x", out object x)
            && TryMember(value, "y", out object y))
            return value.GetType().Name + "[x=" + Display(x) + ", y=" + Display(y) + "]";
        return Display(value);
    }

    private static void CompareJson(JsonElement expected, JsonElement actual, string path)
    {
        comparisons++;
        if (expected.ValueKind != actual.ValueKind) { Mismatch(path, "JSON types differ"); return; }
        if (expected.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in expected.EnumerateObject())
            {
                if (!actual.TryGetProperty(property.Name, out var child)) Mismatch(path + "." + property.Name, "Missing JSON property");
                else CompareJson(property.Value, child, path + "." + property.Name);
            }
        }
        else if (expected.ValueKind == JsonValueKind.Array)
        {
            if (expected.GetArrayLength() != actual.GetArrayLength()) Mismatch(path, "JSON array lengths differ");
            for (int i = 0; i < Math.Min(expected.GetArrayLength(), actual.GetArrayLength()); i++) CompareJson(expected[i], actual[i], path + "[" + i + "]");
        }
        else if (expected.ValueKind == JsonValueKind.Number)
        { if (expected.GetDecimal() != actual.GetDecimal()) Mismatch(path, "Java=" + expected + " C#=" + actual); }
        else if (expected.ToString() != actual.ToString()) Mismatch(path, "Java=" + expected + " C#=" + actual);
    }

    private static string Display(object value) { return Convert.ToString(value, CultureInfo.InvariantCulture); }
    private static string ScalarName(object value)
    {
        // Java behavior enums are represented by immutable singleton C# behavior
        // objects. Compare their declared identifiers, not CLR Object.ToString().
        if (value != null && !(value is string) && !(value is IConvertible))
        {
            foreach (FieldInfo field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Static))
                if (ReferenceEquals(field.GetValue(null), value)) return field.Name;
        }
        return Display(value);
    }
    private static void Mismatch(string path, string message)
    {
        mismatches++;
        if (mismatches <= 30) Console.Error.WriteLine(context + " " + path + ": " + message);
    }
}
