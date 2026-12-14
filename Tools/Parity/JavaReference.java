import dungeon.game.AdventurerClass;
import dungeon.game.Game;
import dungeon.review.ReviewScenarios;
import dungeon.world.SeedCode;
import java.lang.reflect.Array;
import java.lang.reflect.Field;
import java.lang.reflect.Modifier;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.*;

/** Runs unchanged, copied Java game code. Never writes to the original project. */
public final class JavaReference {
    private static final Set<String> OMIT_GAME_FIELDS = Set.of(
        "rewardConfig", "riskConfig", "skillRegistry", "rewardGenerator", "aiConfig",
        "enemyScheduler", "mapFactory", "initialScenarioMap", "pristineScenarioSnapshot",
        "scenarioResetPreparer", "gameplayRng", "combatRng", "accessoryRng");

    public static void main(String[] args) throws Exception {
        Map<String, String> options = new LinkedHashMap<>();
        for (int i = 0; i < args.length; i += 2) {
            if (i + 1 == args.length) throw new IllegalArgumentException("Missing value: " + args[i]);
            options.put(args[i], args[i + 1]);
        }
        if (options.containsKey("--rng")) { rngVectors(); return; }
        if (options.containsKey("--catalogs")) {
            Map<String, Object> catalogs = new TreeMap<>();
            for (String name : List.of("dungeon.item.EquipmentCatalog", "dungeon.skill.SkillCatalog",
                    "dungeon.enemy.EnemyCatalog", "dungeon.reward.RewardCatalog")) {
                Map<String, Object> fields = new TreeMap<>();
                for (Field field : Class.forName(name).getDeclaredFields()) {
                    if (!Modifier.isStatic(field.getModifiers()) || field.isSynthetic()) continue;
                    field.setAccessible(true);
                    fields.put(field.getName(), field.get(null));
                }
                catalogs.put(name, fields);
            }
            System.out.println(new CanonicalWriter().write(catalogs)); return;
        }
        if (options.containsKey("--scenarios")) {
            if (options.get("--scenarios").equals("ids")) {
                ReviewScenarios.getAll().forEach(s -> System.out.println(s.getId()));
            } else System.out.println(ReviewScenarios.formatScenarioList());
            return;
        }
        long seed = SeedCode.parse(options.getOrDefault("--seed", "42"));
        Game game;
        if (options.containsKey("--scenario")) {
            game = options.containsKey("--seed")
                ? ReviewScenarios.createScenario(options.get("--scenario"), seed)
                : ReviewScenarios.createScenario(options.get("--scenario"));
        } else if (options.containsKey("--class")) {
            game = Game.createClassRun(seed, true, AdventurerClass.valueOf(options.get("--class")));
        } else game = new Game(seed);
        snapshot(game, "<initial>");
        boolean autoRewards = Boolean.parseBoolean(options.getOrDefault("--auto-rewards", "false"));
        if (autoRewards) settleRewards(game);
        if (options.containsKey("--commands")) {
            for (String line : Files.readAllLines(Path.of(options.get("--commands")), StandardCharsets.UTF_8)) {
                String command = line.strip();
                if (command.isEmpty() || command.startsWith("#")) continue;
                game.handleCommand(command);
                snapshot(game, command);
                if (autoRewards) settleRewards(game);
            }
        }
    }

    private static void settleRewards(Game game) throws Exception {
        int safety = 0;
        while (game.getMode() == dungeon.game.GameMode.REWARD && game.getActiveRewardOffer() != null && safety++ < 12) {
            var offer = game.getActiveRewardOffer();
            for (int i = 0; i < offer.getCardCount(); i++) {
                if (!offer.isRevealed(i)) execute(game, "REVEAL " + (i + 1));
            }
            execute(game, "SELECT 1");
            execute(game, "CONFIRM");
            if (game.getActiveRewardOffer() == offer) break;
        }
    }

    private static void execute(Game game, String command) throws Exception {
        game.handleCommand(command);
        snapshot(game, command);
    }

    private static void snapshot(Game game, String command) throws Exception {
        TreeMap<String, Object> fields = new TreeMap<>();
        for (Field field : Game.class.getDeclaredFields()) {
            if (Modifier.isStatic(field.getModifiers()) || OMIT_GAME_FIELDS.contains(field.getName())) continue;
            field.setAccessible(true);
            fields.put(field.getName(), field.get(game));
        }
        // This graph includes equipment instances, ammunition, class/mastery, gold, map tiles,
        // pending rewards and arena state that the original toStateJson() does not include.
        String domain = new CanonicalWriter().write(fields);
        System.out.println("{\"command\":" + quote(command) + ",\"legacy\":"
            + game.toStateJson().replace("\n", "") + ",\"domain\":" + domain + "}");
    }

    private static void rngVectors() {
        for (long seed : new long[]{0, 1, 42, -1, Long.MIN_VALUE, Long.MAX_VALUE, 92731}) {
            Random rng = new Random(seed);
            List<Object> values = new ArrayList<>();
            for (int i = 0; i < 8; i++) values.add(rng.nextInt());
            for (int bound : new int[]{1, 2, 3, 7, 100, 65537, 1073741825, Integer.MAX_VALUE}) {
                values.add(rng.nextInt(bound));
            }
            for (int i = 0; i < 4; i++) values.add(rng.nextLong());
            for (int i = 0; i < 4; i++) values.add(rng.nextDouble());
            for (int i = 0; i < 4; i++) values.add(rng.nextFloat());
            for (int i = 0; i < 4; i++) values.add(rng.nextBoolean());
            List<Integer> shuffled = new ArrayList<>();
            for (int i = 0; i < 16; i++) shuffled.add(i);
            Collections.shuffle(shuffled, rng);
            System.out.println("{\"seed\":" + seed + ",\"values\":" + new CanonicalWriter().write(values)
                + ",\"shuffle\":" + new CanonicalWriter().write(shuffled) + "}");
        }
    }

    private static String quote(String value) {
        StringBuilder out = new StringBuilder("\"");
        for (int i = 0; i < value.length(); i++) {
            char c = value.charAt(i);
            switch (c) {
                case '\\' -> out.append("\\\\");
                case '"' -> out.append("\\\"");
                case '\n' -> out.append("\\n");
                case '\r' -> out.append("\\r");
                case '\t' -> out.append("\\t");
                default -> { if (c < 32) out.append(String.format("\\u%04x", (int)c)); else out.append(c); }
            }
        }
        return out.append('"').toString();
    }

    private static final class CanonicalWriter {
        private final IdentityHashMap<Object, String> seen = new IdentityHashMap<>();
        String write(Object value) {
            try { return encode(value, "$", 0); }
            catch (ReflectiveOperationException error) { throw new IllegalStateException(error); }
        }
        private String encode(Object value, String path, int depth) throws ReflectiveOperationException {
            if (value == null) return "null";
            if (value instanceof CharSequence || value instanceof Character) return quote(value.toString());
            if (value instanceof Enum<?> e) return quote(e.name());
            if (value instanceof Boolean || value instanceof Number) return value.toString();
            if (depth > 40) throw new IllegalStateException("Graph depth exceeded at " + path);
            if (value instanceof Random) return quote("<rng>");
            Class<?> type = value.getClass();
            if (!(value instanceof Map || value instanceof Iterable || type.isArray())
                && !type.getName().startsWith("dungeon.")) return quote("<" + type.getName() + ">");
            String previous = seen.putIfAbsent(value, path);
            if (previous != null) return "{\"$ref\":" + quote(previous) + "}";
            if (value instanceof Map<?, ?> map) {
                TreeMap<String, Object> sorted = new TreeMap<>();
                map.forEach((key, item) -> sorted.put(String.valueOf(key), item));
                return object(sorted, path, depth);
            }
            if (type.isArray()) {
                List<Object> items = new ArrayList<>();
                for (int i = 0; i < Array.getLength(value); i++) items.add(Array.get(value, i));
                return array(items, path, depth);
            }
            if (value instanceof Iterable<?> iterable) {
                List<Object> items = new ArrayList<>();
                iterable.forEach(items::add);
                if (value instanceof Set<?>) items.sort(Comparator.comparing(String::valueOf));
                return array(items, path, depth);
            }
            TreeMap<String, Object> fields = new TreeMap<>();
            for (Class<?> current = type; current != Object.class && current != null; current = current.getSuperclass()) {
                for (Field field : current.getDeclaredFields()) {
                    if (Modifier.isStatic(field.getModifiers()) || field.isSynthetic()) continue;
                    field.setAccessible(true);
                    String key = field.getName();
                    if (fields.containsKey(key)) key = current.getSimpleName() + "." + key;
                    fields.put(key, field.get(value));
                }
            }
            return object(fields, path, depth);
        }
        private String object(Map<String, Object> fields, String path, int depth) throws ReflectiveOperationException {
            StringJoiner out = new StringJoiner(",", "{", "}");
            for (Map.Entry<String, Object> entry : fields.entrySet()) {
                out.add(quote(entry.getKey()) + ":" + encode(entry.getValue(), path + "." + entry.getKey(), depth + 1));
            }
            return out.toString();
        }
        private String array(List<?> items, String path, int depth) throws ReflectiveOperationException {
            StringJoiner out = new StringJoiner(",", "[", "]");
            for (int i = 0; i < items.size(); i++) out.add(encode(items.get(i), path + "[" + i + "]", depth + 1));
            return out.toString();
        }
    }
}
