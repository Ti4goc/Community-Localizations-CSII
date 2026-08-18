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

namespace DanishLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(DanishLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "Danish-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/DanishLocale/dk.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "da-DK",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== DanishLocale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/dk.jpg";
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
                    title: "Fandt du oversættelsesfejl, uoverensstemmelser, eller vil du gerne bidrage?",
                    text: "Klik her for at forbedre oversættelsen på Crowdin.",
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
                    "da-DK",
                    "Vanilla",
                    "da-DK.json");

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
                    log.Warn("Failed to deserialize Vanilla/da-DK.json");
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
                    "da-DK",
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
        // subfolder under Localization/da-DK/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "da-DK");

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
                                "da-DK",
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
            "Indlæser..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Sporvognsspor kan bygges direkte opå eksisterende veje. Du har brug for ikke at bygge alt på nytt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Hvis du begynner å gå tom for plads at bygge på, kan du se om du kan kjøpe et nytt kortfelt!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Når du placerer et bygning for bytjenester, vises tjenestedekningen fra eksisterende bygninger af samme type."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Forbindelser udenfor byen er alle land-, sjø- eller flyruter ut af byen din. De håndterer eksport, import og turisttrafikk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Mange værktøj kan bruges i forskellige moduser. Se nederst til venstre på skærmen for alternativer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Boligområder fungerer best i nærheden af arbejdspladser."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Næringsområder fungerer best i nærheden af potensielle kunder."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Industriområder fungerer best i nærheden af ressourceer, men skaber også forurening."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Eksisterende soner kan soneres om ved ganske enkelt å legge en ny sonetype opå den gamle."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Når du når nye milepæler, får du tilgang til nye bytjenester."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ved at justere skattene kan du bestemme hvor meget indbyggere, virksomheder og industri skal bidra med til bybudsjettet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Budsjettet for hver bytjeneste kan justeres individuelt i skjermbildet for byøkonomi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Efterhånden arbeidsskift må køretøj fra bytjenester være ute af drift en stund for påfylling af drivstoff, vedligeholdelse og lignende. Nogle opgraderinger forkorter denne perioden."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Desuden til bakkenivå kan veje og spor også bygges på forhøyede plattformer samt under jorden."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Ferskvann kan pumpes op fra underjordiske forekomster, samt fra elver og innsjøer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Infovisninger viser informasjon om byen med visuelle overlegg. De hjælper deg at forstå hva som skjer og hvor."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Regulerte bygninger har 5 utviklingsnivåer. Bygninger på højere nivå har højere driftskostnader, men producerer også mindre søppel og forurening. De bruger også mindre vand og strøm."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Naturkatastrofer kan ramme byen tilfældig. Varslingssystemer og nødshelter kan hjælpe indbyggerne dine når det skjer. Naturkatastrofer kan også deaktiveres i innstillingsmenyen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Naturressurser bruges af den lokale industrien. Når du har aktivt jordbruk, skogbruk, oljeboring eller gruvedrift, vil andre relaterte industrier også dukke op."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Hver indbygger, hvert køretøj og hver bygning kan vælges individuelt. Dette åbnr et infopanel som viser mer informasjon."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Avanserte varianter af bygninger for bytjenester kan låses op i milepælspanelet under deres spesifikke utviklingstræer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Hold øye med Chirper, strømmen for sosiale medier. Indbyggerne dine kommer garantert til at skrive når ting går bra. Eller dårlig."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Du kan pause eller øge tiden når det er nødvendig. Kontrollene ligger nederst til venstre på skærmen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "De fleste bygninger for bytjenester kan opgraderes videre efter at de er bygget. Opgraderinger forbedrer bygningens driftskapasitet eller giver ekstra funksjoner."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Du kan innføre retningslinjer for at endre hvordan visse ting i byen fungerer. Bydækkende retningslinjer kan aktiveres i byinfopanelet, og distriktsretningslinjer fra infopanelene til de enkelte distriktene."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Vær og trafik sliter på vejene, noget som fører til lavere hastigheter og gør ulykker mer sannsynlige. Veireparationer håndteres af bytjenesten vejvedlikehold."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Tilgang til medicinske helikoptre, politihelikoptre og brandhelikoptere fås ved at bygge helipad-oppgraderingen på relevante bygninger for bytjenester."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "De fleste bygninger har brug for vejtilknytning, siden veje kommer med integrert strøm- og vandinfrastruktur."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Vær opmerksom på plasseringen af grunnvannsforekomster for at unngå å forurense dem når du plasserer industriområder eller kraftverk som brænder drivstoff."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Alle vejledningstekster i spillet er samlet i rådgiverpanelet øverst til højre på skærmen, slik at du kan gå tilbage til dem når det trengs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "For at kjøpe nye kortfelter har brug for du både penger og nok utvidelsestillatelser."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Innstillingen for globalt tema definerer standardstilen for bygninger og veje. Du kan alltid endre dette i spillet hvis du ønsker det."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Parallellmodus i værktøjalternativene lar deg bygge to sett med veje eller spor ved siden af hverandre."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Eksisterende bygninger for bytjenester og signaturbygg kan flyttes til et nytt sted ved at åbn bygningens infopanel og vælge Flytt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elektriske busser bliver tilgængelige gjennom en opgradering af bussdepotet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Hvis du vil at en bytjeneste bare skal fungere innenfor et bestemt distrikt, åbnr du bygningens infopanel og vælger Driftsdistrikter."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Vær opmerksom når du bygger vandpumpestasjoner. Forurenset vand vil gøre indbyggerne syke."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Antall svingefelt i et vejkryss påvirkes af vejtypene. Prøv å bruge asymmetriske veje der du har brug for flere svingefelt.")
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
