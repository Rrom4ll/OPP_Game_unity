using System;
using System.Collections.Generic;
using SunkenWard.Core.Item;
using SunkenWard.Presentation.Gfx;

namespace SunkenWard.Presentation.Render
{
    /// <summary>
    /// Exact port of <c>dungeon.swing.render.ItemArtCatalog</c>.
    /// Lazily loads item ASCII art from <c>Resources/art/items/*.txt</c> via <see cref="SwPlatform"/>.
    /// </summary>
    internal static class ItemArtCatalog
    {
        private static Dictionary<string, AsciiArt.Sprite> _art;
        private static AsciiArt.Sprite _nockedBow;

        private static readonly string[] BaseItemIds =
        {
            "equip_iron_sword", "equip_dagger", "equip_spear", "equip_axe", "equip_staff",
            "equip_cloth", "equip_leather_armor", "equip_plate", "potion_healing", "potion_mana",
            "antidote", "bomb", "key_copper", "key_silver", "key_iron",
            "equip_revolver", "equip_sniper_rifle", "round", "dart",
            "equip_short_bow", "equip_crossbow", "arrow", "bolt",
            "equip_scout_leathers", "equip_bulwark_mail"
        };

        public static AsciiArt.Sprite NOCKED_BOW
        {
            get
            {
                EnsureLoaded();
                return _nockedBow;
            }
        }

        public static ICollection<string> ids()
        {
            EnsureLoaded();
            return _art.Keys;
        }

        public static AsciiArt.Sprite get(string id)
        {
            EnsureLoaded();
            if (!_art.TryGetValue(id, out AsciiArt.Sprite sprite))
            {
                throw new ArgumentException("No item art registered for " + id);
            }
            return sprite;
        }

        public static string variant(string id) => "item:" + id;

        private static void EnsureLoaded()
        {
            if (_art != null) return;
            var result = new Dictionary<string, AsciiArt.Sprite>();
            for (int i = 0; i < BaseItemIds.Length; i++)
            {
                string id = BaseItemIds[i];
                result[id] = loadSprite(id);
            }
            foreach (Accessory.Kind kind in AccessoryKindExtensions.Values)
            {
                string id = kind.id();
                result[id] = loadSprite(id);
            }
            _nockedBow = loadSprite("held_nocked_bow");
            _art = result;
        }

        private static AsciiArt.Sprite loadSprite(string id)
        {
            string raw = SwPlatform.LoadTextRequired("art/items/" + id);
            string[] rows = SwPlatform.SplitLinesStripTrailing(raw);
            string[] masks = new string[rows.Length];
            bool archery = id == "equip_short_bow" || id == "equip_crossbow" || id == "held_nocked_bow";

            for (int y = 0; y < rows.Length; y++)
            {
                string row = rows[y];
                char[] mask = new char[row.Length];
                for (int i = 0; i < mask.Length; i++) mask[i] = ' ';
                int first = 0, last = row.Length - 1;
                while (first < row.Length && row[first] == ' ') first++;
                while (last >= 0 && row[last] == ' ') last--;

                for (int x = first; x <= last; x++)
                {
                    char c = row[x];
                    mask[x] = c switch
                    {
                        '~' => archery ? ' ' : 'O',
                        ' ' => 'K',
                        '#' => 'M',
                        '=' => 'G',
                        '+' => 'G',
                        '%' => (id == "equip_leather_armor" || id == "equip_scout_leathers") ? 'L' : 'W',
                        ':' => (id.StartsWith("potion", StringComparison.Ordinal) || id == "antidote") ? 'R' : 'L',
                        '.' => 'S',
                        '*' => 'H',
                        '@' => 'H',
                        _ => 'O'
                    };
                }
                masks[y] = new string(mask);
                if (archery) rows[y] = row.Replace('~', ' ');
            }
            return new AsciiArt.Sprite(rows, masks);
        }
    }
}
