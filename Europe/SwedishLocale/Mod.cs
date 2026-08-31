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

namespace SwedishLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(SwedishLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "swedish-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/SwedishLocale/se.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "sv-SE",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== SwedishLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/se.jpg";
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
                    title: "Hittade du översättningsfel, inkonsekvenser eller vill du bidra?",
                    text: "Klicka här för att hjälpa till att förbättra översättningen på Crowdin.",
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
                    "sv-SE",
                    "Vanilla",
                    "sv-SE.json");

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
                    log.Warn("Failed to deserialize Vanilla/sv-SE.json");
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
                    "sv-SE",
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
            "Laster inn..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Spårvagnsspår kan byggas direkt ovanpå befintliga vägar. Du behöver inte bygga om något."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Om du börjar få ont om byggutrymme kan du se efter om du kan köpa en ny kartplatta!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "När du placerar en kommunal servicebyggnad visas täckningsområdet för befintliga byggnader av samma typ."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Externa förbindelser är alla land-, sjö- och flygrutter som leder ut ur staden. De hanterar export, import och turisttrafik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Många verktyg kan användas i olika lägen. Kontrollera alternativen längst ned till vänster på skärmen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Bostadsområden fungerar bäst nära arbetsplatser."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Kommersiella områden fungerar bäst nära potentiella kunder."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Industriområden fungerar bäst nära naturresurser, men orsakar också föroreningar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Befintliga zoner kan ändras genom att helt enkelt placera en ny zontyp ovanpå den gamla."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "När du når nya milstolpar får du tillgång till nya kommunala tjänster."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Genom att justera skatterna kan du bestämma hur mycket invånare, företag och industrier ska bidra till stadens budget."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Budgeten för varje kommunal tjänst kan justeras separat på stadens ekonomiskärm."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Efter varje arbetspass måste servicefordon tas ur drift en stund för tankning, underhåll och liknande. Vissa uppgraderingar förkortar denna tid."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Vägar och spår kan byggas på marknivå, på upphöjda konstruktioner och under jord."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Färskvatten kan pumpas upp ur underjordiska vattenreserver samt från floder och sjöar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Informationsvyer visar uppgifter om staden med visuella överlägg. De hjälper dig att förstå vad som händer och var."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Zonindelade byggnader har fem utvecklingsnivåer. Byggnader på högre nivåer har högre underhållskostnader, men producerar mindre avfall och föroreningar. De förbrukar också mindre vatten och el."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Naturkatastrofer kan drabba staden slumpmässigt. Varningssystem och skyddsrum kan hjälpa invånarna när det händer. Naturkatastrofer kan även inaktiveras i inställningsmenyn."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Naturresurser används av den lokala industrin. När jordbruk, skogsbruk, oljeborrning eller gruvdrift är aktiva kan även andra relaterade industrier dyka upp."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Varje invånare, fordon och byggnad kan väljas separat. Då öppnas en informationspanel med mer information."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Avancerade kommunala servicebyggnader kan låsas upp i milstolpspanelen under respektive utvecklingsträd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Håll ett öga på Chirper, stadens sociala medieflöde. Invånarna skriver garanterat när något går bra. Eller dåligt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Du kan pausa tiden eller öka hastigheten när det behövs. Kontrollerna finns längst ned till vänster på skärmen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "De flesta kommunala servicebyggnader kan uppgraderas efter att de har byggts. Uppgraderingar ökar byggnadens kapacitet eller ger ytterligare funktioner."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Du kan införa riktlinjer som ändrar hur vissa delar av staden fungerar. Stadsövergripande riktlinjer aktiveras i stadens informationspanel och distriktsriktlinjer i informationspanelen för respektive distrikt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Väder och trafik sliter på vägarna, vilket sänker körhastigheten och ökar olycksrisken. Vägreparationer sköts av den kommunala vägunderhållstjänsten."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Tillgång till ambulans-, polis- och brandbekämpningshelikoptrar fås genom att bygga helikopterplattans uppgradering på relevanta servicebyggnader."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "De flesta byggnader behöver en väganslutning, eftersom vägar har inbyggd el- och vatteninfrastruktur."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Var uppmärksam på var grundvattenreserverna finns så att de inte förorenas när du placerar industriområden eller bränsleeldade kraftverk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Alla hjälptexter i spelet samlas i rådgivarpanelen längst upp till höger på skärmen, så att du kan återvända till dem när det behövs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "För att köpa nya kartplattor behöver du både pengar och tillräckligt många expansionstillstånd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Inställningen för globalt tema bestämmer standardstilen för byggnader och vägar. Du kan alltid ändra detta under spelets gång."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Det parallella läget i verktygsalternativen låter dig bygga två uppsättningar vägar eller spår bredvid varandra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Befintliga kommunala servicebyggnader och signaturbyggnader kan flyttas genom att öppna byggnadens informationspanel och välja Flytta."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elbussar blir tillgängliga genom en uppgradering av bussdepån."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Om du vill att en kommunal tjänst endast ska arbeta inom ett visst distrikt öppnar du byggnadens informationspanel och väljer Verksamhetsområden."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Var försiktig när du bygger vattenpumpstationer. Förorenat vatten gör invånarna sjuka."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Antalet svängfält i en korsning påverkas av vägtyperna. Prova asymmetriska vägar där fler svängfält behövs.")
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
