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

namespace DutchLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(DutchLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "dutch-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/DutchLocale/nl.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "nl-NL",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== DutchLocale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/nl.jpg";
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
                    title: "Vertaalproblemen, inconsistenties, fouten of wil je gewoon helpen?",
                    text: "Klik hier om de vertaling op Crowdin te helpen verbeteren.",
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
                    "nl-NL",
                    "Vanilla",
                    "nl-NL.json");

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
                    log.Warn("Failed to deserialize Vanilla/nl-NL.json");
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
                    "nl-NL",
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
        // subfolder under Localization/nl-NL/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "nl-NL");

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
                                "nl-NL",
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
            "Bezig met laden..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Je kunt tramrails direct op wegen aanleggen, zonder dat je iets hoeft aan te passen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Heb je niet genoeg bouwruimte? Probeer een nieuw kaartgebied aan te kopen!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Wanneer je een openbaar gebouw plaatst, kun je het dekkingsgebied van nabijgelegen diensten zien."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Weg-, zee- en luchtverbindingen koppelen je stad aan de wereld en maken export, import en toerisme mogelijk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Veel gereedschappen hebben verschillende gebruiksmodi. Verken de opties linksonder in het scherm."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Woongebieden bloeien op wanneer ze dicht bij arbeidsplaatsen liggen, wat zorgt voor een levendiger stadsleven."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Winkelgebieden functioneren het best in de buurt van potentiële klanten."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Industriegebieden werken het best in de buurt van natuurlijke hulpbronnen, maar veroorzaken ook vervuiling."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Je kunt bestaande bestemmingen vervangen door er een nieuw zonetype overheen toe te passen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Het bereiken van nieuwe mijlpalen ontgrendelt nieuwe gemeentelijke diensten en tilt je stad naar een hoger niveau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Pas de belastingen aan en bepaal hoeveel inwoners, bedrijven en industrieën bijdragen aan het stadsbudget."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Beheer het budget van elke gemeentelijke dienst afzonderlijk in het scherm Stadseconomie."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Voertuigen van gemeentelijke diensten hebben na elke dienst tijd nodig om bij te tanken en onderhouden te worden. Sommige upgrades kunnen deze tijd verkorten."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Wegen en rails kunnen verhoogd of ondergronds worden aangelegd, ze zijn niet beperkt tot grondniveau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Drinkwater kan worden gewonnen uit grondwater, rivieren en meren."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Informatiepanelen bieden waardevolle gegevens over je stad en helpen je bij te houden wat er in elk gebied gebeurt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Bestemde gebouwen hebben 5 ontwikkelingsniveaus. Hogere niveaus hebben hogere onderhoudskosten, maar produceren minder afval en vervuiling en verbruiken minder water en elektriciteit."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Natuurrampen kunnen willekeurig optreden. Waarschuwingssystemen en noodschuilplaatsen zijn essentieel om inwoners te beschermen. Je kunt natuurrampen uitschakelen in het instellingenmenu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Natuurlijke hulpbronnen zijn essentieel voor de lokale industrie. Landbouw-, bosbouw-, olie- of mijnbouwindustrieën trekken andere gerelateerde industrieën aan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Elke inwoner, elk voertuig en elk gebouw kan afzonderlijk worden geselecteerd, waarbij een informatiepaneel met meer details wordt geopend."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Geavanceerde versies van gemeentelijke dienstgebouwen kunnen worden ontgrendeld in het Mijlpalenpaneel, binnen hun specifieke ontwikkelingstakken."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Houd Chirper, het sociale netwerk van de stad, in de gaten. Inwoners delen er meningen en zorgen, zodat je weet wat er speelt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Je kunt de tijd naar wens pauzeren of versnellen. De bedieningselementen bevinden zich linksonder in het scherm."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Veel gemeentelijke dienstgebouwen kunnen na de bouw worden geüpgraded. Upgrades vergroten de capaciteit of voegen nieuwe functies toe."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Pas beleid toe om de werking van je stad aan te passen. Algemeen beleid kan worden geactiveerd in het paneel Stadsinformatie, terwijl specifiek beleid kan worden toegepast op wijken."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Weer en verkeer slijten de wegen, waardoor de rijsnelheid daalt en het risico op ongevallen toeneemt. De onderhoudsdienst van de stad zorgt voor de reparaties."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Om toegang te krijgen tot medische, politie- en brandweerhelikopters, installeer je een helihaven bij de betreffende dienstgebouwen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "De meeste gebouwen hebben een wegverbinding nodig, aangezien wegen de infrastructuur voor elektriciteit en water bevatten."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Let op je grondwatervoorraden en vermijd vervuiling ervan door industriegebieden of brandstofcentrales in de buurt te plaatsen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Alle speltips staan in het Adviespaneel rechtsboven in het scherm, je kunt ze altijd raadplegen wanneer je maar wilt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Het kopen van nieuwe kaartgebieden vereist voldoende geld en uitbreidingsvergunningen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "De instelling Algemeen Thema bepaalt de standaardstijl van gebouwen en wegen. Je kunt dit tijdens het spel wijzigen als je dat wilt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Met de parallelmodus van het gereedschap kun je twee wegen of rails naast elkaar aanleggen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Je kunt gemeentelijke dienstgebouwen en iconische gebouwen verplaatsen. Open gewoon het informatiepaneel en selecteer 'Verplaatsen'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elektrische bussen zijn beschikbaar na een upgrade van de busremise."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Wil je dat een gemeentelijke dienst alleen in een specifieke wijk actief is? Open het informatiepaneel van het gebouw en selecteer 'Actieve wijken'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Wees voorzichtig bij het bouwen van waterpompstations. Vervuild water kan inwoners ziek maken."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Het aantal afslagstroken bij een kruising hangt af van het wegtype. Gebruik asymmetrische wegen wanneer je meer afslagstroken nodig hebt.")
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
