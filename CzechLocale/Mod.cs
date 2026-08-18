using Colossal;
using Colossal.Localization;
using Colossal.Logging;

using Game;
using Game.Modding;
using Game.PSI;
using Game.SceneFlow;
using Game.Settings;
using Game.UI.Menu;

using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

using UnityEngine;

namespace CzechLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(CzechLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "czech-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/CzechLocale/cz.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "cs-CZ",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== CzechLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    TryAddDlcSources(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/cz.jpg";
                }
            }

            // Refresh once more after the complete 22,000-entry source has
            // replaced the minimal bootstrap source.
            localizationManager.LoadAvailableLocales();
            TryRefreshLoadingHints();

            typeof(InterfaceSettings)
                .GetMethod(
                    "RegisterInOptionsUI",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(string), typeof(bool) },
                    null)?
                .Invoke(
                    GameManager.instance.settings.userInterface,
                    new object[] { "Interface", false });

            Colossal.Core.MainThreadDispatcher.RegisterUpdater(
                TryShowCrowdinNotification);

            log.Info("Mod loaded successfully");
        }

        private bool TryShowCrowdinNotification()
        {
            if (_crowdinNotificationShown)
            {
                return true;
            }

            try
            {
                if (GameManager.instance == null
                    || !GameManager.instance.modManager.isInitialized
                    || GameManager.instance.gameMode != GameMode.MainMenu
                    || GameManager.instance.state == GameManager.State.Loading
                    || GameManager.instance.state == GameManager.State.Booting)
                {
                    return false;
                }

                NotificationSystem.Pop(CrowdinNotificationId);

                NotificationSystem.Push(
                    identifier: CrowdinNotificationId,
                    title: "Problémy s překladem, nesrovnalosti, chyby, nebo jen chcete pomoci?",
                    text: "Kliknutím sem pomůžete vylepšit překlad na Crowdin.",
                    thumbnail: _crowdinThumbnailUri,
                    onClicked: () => Application.OpenURL(CrowdinUrl)
                );

                _crowdinNotificationShown = true;

                log.Info(
                    $"Crowdin notification displayed. Thumbnail: " +
                    $"{_crowdinThumbnailUri}");

                return true;
            }
            catch (Exception e)
            {
                log.Warn($"Could not display the Crowdin notification: {e.Message}");
                return true;
            }
        }

        private void TryAddVanillaSource(
            LocalizationManager localizationManager,
            string modDir)
        {
            try
            {
                var vanillaJson = Path.Combine(
                    modDir,
                    "Localization",
                    "cs-CZ",
                    "Vanilla",
                    "cs-CZ.json");

                if (!File.Exists(vanillaJson))
                {
                    log.Warn($"Vanilla JSON not found at: {vanillaJson}");
                    return;
                }

                var allEntries =
                    JsonConvert.DeserializeObject<Dictionary<string, string>>(
                        File.ReadAllText(vanillaJson));

                if (allEntries == null)
                {
                    log.Warn("Failed to deserialize Vanilla/cs-CZ.json");
                    return;
                }

                var indexCounts = new Dictionary<string, int>();

                foreach (var kv in allEntries)
                {
                    var colonIdx = kv.Key.LastIndexOf(':');

                    if (colonIdx > 0
                        && int.TryParse(
                            kv.Key.Substring(colonIdx + 1),
                            out int idx))
                    {
                        var baseKey = kv.Key.Substring(0, colonIdx);

                        if (!indexCounts.ContainsKey(baseKey)
                            || indexCounts[baseKey] <= idx)
                        {
                            indexCounts[baseKey] = idx + 1;
                        }
                    }
                }

                localizationManager.AddSource(
                    "cs-CZ",
                    new VanillaLocaleSource(allEntries, indexCounts));

                log.Info(
                    $"Added {allEntries.Count} entries, " +
                    $"{indexCounts.Count} indexed categories");

            }
            catch (Exception e)
            {
                log.Warn(
                    $"Could not add vanilla source: {e.Message}");
            }
        }

        // Loads translations for the Creator Packs / DLC (Bridges & Ports,
        // City Stations, Dragon Gate, Leisure Venues, Mediterranean
        // Heritage, Modern Architecture, Office Evolution, Skyscrapers,
        // Supply Chains, Urban Promenades). Each pack lives in its own
        // subfolder under Localization/cs-CZ/ with one or more JSON
        // files inside - any filename is accepted, since different packs
        // were populated at different times using different naming
        // conventions (some as <locale>.json, some as <PackName>.json
        // straight from a Crowdin export). Missing/DLC-not-owned packs
        // simply translate keys the game never asks for, which is
        // harmless.
        private void TryAddDlcSources(
            LocalizationManager localizationManager,
            string modDir)
        {
            try
            {
                var localizationDir = Path.Combine(modDir, "Localization", "cs-CZ");

                if (!Directory.Exists(localizationDir))
                {
                    return;
                }

                foreach (var packDir in Directory.GetDirectories(localizationDir))
                {
                    var packName = Path.GetFileName(packDir);

                    // Vanilla is loaded separately above. Mod/ holds
                    // per-third-party-mod translations (a different
                    // feature) and is intentionally not loaded here.
                    if (packName == "Vanilla" || packName == "Mod")
                    {
                        continue;
                    }

                    foreach (var jsonFile in Directory.GetFiles(packDir, "*.json"))
                    {
                        if (jsonFile.EndsWith(".backup.json", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        try
                        {
                            var entries =
                                JsonConvert.DeserializeObject<Dictionary<string, string>>(
                                    File.ReadAllText(jsonFile));

                            if (entries == null || entries.Count == 0)
                            {
                                continue;
                            }

                            localizationManager.AddSource(
                                "cs-CZ",
                                new VanillaLocaleSource(entries, new Dictionary<string, int>()));

                            log.Info(
                                $"Added {entries.Count} entries from " +
                                $"{packName}/{Path.GetFileName(jsonFile)}");
                        }
                        catch (Exception e)
                        {
                            log.Warn($"Failed to load {jsonFile}: {e.Message}");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                log.Warn($"TryAddDlcSources failed: {e.Message}");
            }
        }

        private void TryRefreshLoadingHints()
        {
            try
            {
                var uiProp = typeof(GameManager).GetProperty(
                    "userInterface",
                    BindingFlags.Instance
                    | BindingFlags.Public
                    | BindingFlags.NonPublic);

                var ui = uiProp?.GetValue(GameManager.instance);

                if (ui == null)
                {
                    return;
                }

                object hintOwner = null;
                FieldInfo hintField = null;

                foreach (var topField in ui.GetType().GetFields(
                    BindingFlags.Instance
                    | BindingFlags.NonPublic
                    | BindingFlags.Public))
                {
                    var topVal = topField.GetValue(ui);

                    if (topVal == null)
                    {
                        continue;
                    }

                    foreach (var sub in topVal.GetType().GetFields(
                        BindingFlags.Instance
                        | BindingFlags.NonPublic
                        | BindingFlags.Public))
                    {
                        if (sub.Name == "m_HintMessages")
                        {
                            hintOwner = topVal;
                            hintField = sub;
                            break;
                        }
                    }

                    if (hintField != null)
                    {
                        break;
                    }
                }

                if (hintField == null)
                {
                    log.Warn("m_HintMessages not found");
                    return;
                }

                var locMgr = GameManager.instance.localizationManager;

                var dictProp = locMgr.GetType().GetProperty(
                    "activeDictionary",
                    BindingFlags.Instance
                    | BindingFlags.Public
                    | BindingFlags.NonPublic);

                var dict = dictProp?.GetValue(locMgr);

                if (dict == null)
                {
                    return;
                }

                var getIdsMethod = dict.GetType().GetMethod(
                    "GetIndexedLocaleIDs",
                    BindingFlags.Instance
                    | BindingFlags.Public
                    | BindingFlags.NonPublic);

                if (getIdsMethod == null)
                {
                    return;
                }

                var hintIdsList = getIdsMethod.Invoke(
                        dict,
                        new object[] { "Loading.HINTMESSAGE" })
                    as IList<string>;

                if (hintIdsList == null)
                {
                    return;
                }

                var hintIdsArray = new string[hintIdsList.Count];
                hintIdsList.CopyTo(hintIdsArray, 0);

                var bindingObj = hintField.GetValue(hintOwner);

                var updateMethod = bindingObj?.GetType().GetMethod(
                    "Update",
                    BindingFlags.Instance
                    | BindingFlags.Public
                    | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(string[]) },
                    null);

                updateMethod?.Invoke(
                    bindingObj,
                    new object[] { hintIdsArray });

                log.Info(
                    $"Loading hints updated: " +
                    $"{hintIdsArray.Length} entries");
            }
            catch (Exception e)
            {
                log.Warn(
                    $"TryRefreshLoadingHints failed: {e.Message}");
            }
        }

        public void OnDispose()
        {
            NotificationSystem.Pop(CrowdinNotificationId);
            _crowdinNotificationShown = false;
        }

        private class VanillaLocaleSource : IDictionarySource
        {
            private readonly Dictionary<string, string> _entries;
            private readonly Dictionary<string, int> _indexCounts;

            public VanillaLocaleSource(
                Dictionary<string, string> entries,
                Dictionary<string, int> indexCounts)
            {
                _entries = entries;
                _indexCounts = indexCounts;
            }

            public IEnumerable<KeyValuePair<string, string>> ReadEntries(
                IList<IDictionaryEntryError> errors,
                Dictionary<string, int> indexCounts)
            {
                foreach (var kv in _indexCounts)
                {
                    indexCounts[kv.Key] = kv.Value;
                }

                return _entries;
            }

            public void Unload()
            {
            }
        }

        private sealed class BootstrapLocaleSource : IDictionarySource
        {
            public static readonly BootstrapLocaleSource Instance =
                new BootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Načítání..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Tramvajové koleje lze položit přímo na stávající silnice. Není třeba nic přestavovat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Pokud vám dochází prostor pro výstavbu, zkuste koupit nové mapové pole!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Při umísťování budovy městské služby se zobrazí oblast pokrytí stávajících budov stejného typu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Vnější spojení jsou pozemní, námořní nebo letecké trasy vedoucí z města. Zajišťují vývoz, dovoz a turistickou dopravu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Mnoho nástrojů lze používat v různých režimech. Dostupné možnosti najdete vlevo dole na obrazovce."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Obytné zóny fungují nejlépe v blízkosti pracovišť."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Komerční zóny fungují nejlépe poblíž potenciálních zákazníků."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Průmyslové zóny fungují nejlépe poblíž surovin, ale zároveň produkují znečištění."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Stávající zónu můžete změnit pouhým umístěním nového typu zóny přes původní."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Dosažením nových milníků získáte přístup k novým městským službám."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Úpravou daní určíte, kolik obyvatelé, společnosti a průmysl přispívají do městského rozpočtu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Rozpočet každé městské služby lze samostatně upravit na obrazovce Ekonomika města."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Po každé pracovní směně potřebují vozidla městských služeb čas na doplnění paliva, údržbu a další úkony. Některá vylepšení tuto dobu zkracují."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Silnice a koleje lze stavět nejen na zemi, ale také na vyvýšených konstrukcích a v podzemí."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Sladkou vodu lze čerpat z podzemních zásob i z řek a jezer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Informační přehledy zobrazují údaje o městě pomocí grafických vrstev a pomáhají pochopit, co a kde se děje."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Budovy v zónách mají pět úrovní rozvoje. Budovy vyšší úrovně mají vyšší náklady na údržbu, ale produkují méně odpadu a znečištění a spotřebují méně vody a elektřiny."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Město mohou náhodně zasáhnout přírodní katastrofy. Varovné systémy a nouzové kryty pomohou obyvatelům. Přírodní katastrofy lze také vypnout v nastavení."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Místní průmysl využívá přírodní zdroje. Aktivní zemědělství, lesnictví, těžba ropy nebo hornictví přitahují také související odvětví."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Každého obyvatele, vozidlo i budovu lze samostatně vybrat. Otevře se informační panel s dalšími údaji."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Pokročilé budovy městských služeb lze odemknout v panelu milníků v příslušných stromech rozvoje."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Sledujte sociální síť Chirper. Obyvatelé určitě napíší, když se věci daří — i když se nedaří."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Běh času můžete kdykoli pozastavit nebo zrychlit. Ovládací prvky jsou vlevo dole na obrazovce."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Většinu budov městských služeb lze po postavení dále vylepšovat. Vylepšení zvyšují kapacitu nebo přidávají nové funkce."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Pomocí zásad můžete měnit fungování města. Celoměstské zásady aktivujete v panelu Informace o městě a zásady čtvrtí v informačních panelech jednotlivých čtvrtí."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Počasí a doprava opotřebovávají silnice, snižují rychlost jízdy a zvyšují riziko nehod. Opravy zajišťuje služba údržby silnic."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Zdravotnické, policejní a hasičské vrtulníky zpřístupníte vybudováním heliportu u příslušných budov městských služeb."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Většina budov potřebuje připojení k silnici, protože silnice obsahují rozvody elektřiny a vody."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Při umísťování průmyslových zón a elektráren spalujících palivo dávejte pozor na ložiska podzemní vody, abyste je neznečistili."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Veškerá herní nápověda je uložena v panelu Poradce vpravo nahoře, takže se k ní můžete kdykoli vrátit."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Nákup nových mapových polí vyžaduje peníze i dostatek povolení k rozšíření."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Nastavení globálního tématu určuje výchozí styl budov a silnic. Ve hře jej můžete kdykoli změnit."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Souběžný režim v možnostech nástroje umožňuje stavět dvě silnice nebo koleje vedle sebe."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Stávající budovy městských služeb a charakteristické budovy lze přesunout otevřením informačního panelu budovy a volbou Přemístit."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elektrické autobusy zpřístupníte vylepšením autobusového depa."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Chcete-li, aby městská služba působila jen v určité čtvrti, otevřete informační panel budovy a zvolte Obsluhované čtvrti."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Při stavbě vodních čerpacích stanic buďte opatrní. Znečištěná voda způsobuje obyvatelům nemoci."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Počet odbočovacích pruhů na křižovatce ovlivňují typy silnic. Tam, kde potřebujete více odbočovacích pruhů, zkuste asymetrické silnice.")
    };

            private BootstrapLocaleSource()
            {
            }

            public IEnumerable<KeyValuePair<string, string>> ReadEntries(
                IList<IDictionaryEntryError> errors,
                Dictionary<string, int> indexCounts)
            {
                indexCounts["Loading.HINTMESSAGE"] = 38;
                return Entries;
            }

            public void Unload()
            {
            }
        }
    }
}
