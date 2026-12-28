using Colossal.UI.Binding;

using Game.Modding;
using Game.SceneFlow;
using Game.UI;

using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.IO;

namespace CommunityLocalizationsCore
{
    /// <summary>
    /// Collects FixedText/{locale}/{ModName}.json from every enabled mod and
    /// sends the tables of the active locale to CommunityLocalizationsCore.mjs.
    /// </summary>
    public partial class FixedTextUISystem : UISystemBase
    {
        private const string FolderName = "FixedText";

        private ValueBinding<string> _tables;
        private string _loadedLocale;

        protected override void OnCreate()
        {
            base.OnCreate();

            AddBinding(_tables = new ValueBinding<string>(
                nameof(CommunityLocalizationsCore),
                "Tables",
                "{}"));
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            // Language packs are only known after every mod has been loaded.
            if (!GameManager.instance.modManager.isInitialized)
            {
                return;
            }

            var locale = GameManager.instance.localizationManager.activeLocaleId;

            if (string.IsNullOrEmpty(locale) || locale == _loadedLocale)
            {
                return;
            }

            _loadedLocale = locale;
            _tables.Update(JsonConvert.SerializeObject(LoadTables(locale)));
        }

        private static Dictionary<string, Dictionary<string, string>> LoadTables(string locale)
        {
            var tables = new Dictionary<string, Dictionary<string, string>>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ModManager.ModInfo modInfo in GameManager.instance.modManager)
            {
                try
                {
                    var modDirectory = Path.GetDirectoryName(modInfo.asset.path);

                    if (string.IsNullOrEmpty(modDirectory) || !visited.Add(modDirectory))
                    {
                        continue;
                    }

                    var directory = Path.Combine(modDirectory, FolderName, locale);

                    if (Directory.Exists(directory))
                    {
                        LoadDirectory(directory, tables);
                    }
                }
                catch (Exception e)
                {
                    Mod.log.Warn($"Could not read a mod folder: {e.Message}");
                }
            }

            Mod.log.Info($"{tables.Count} fixed text table(s) loaded for {locale}");
            return tables;
        }

        private static void LoadDirectory(
            string directory,
            Dictionary<string, Dictionary<string, string>> tables)
        {
            foreach (var file in Directory.GetFiles(directory, "*.json"))
            {
                try
                {
                    var entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(
                        File.ReadAllText(file));

                    if (entries == null)
                    {
                        continue;
                    }

                    var name = Path.GetFileNameWithoutExtension(file);

                    if (!tables.TryGetValue(name, out var table))
                    {
                        tables[name] = table = new Dictionary<string, string>();
                    }

                    foreach (var entry in entries)
                    {
                        table[entry.Key] = entry.Value;
                    }
                }
                catch (Exception e)
                {
                    // One broken file must not disable the others.
                    Mod.log.Warn($"Could not read {file}: {e.Message}");
                }
            }
        }
    }
}
