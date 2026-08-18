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

namespace NorwegianLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(NorwegianLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "norwegian-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/NorwegianLocale/no.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "nb-NO",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== NorwegianLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/no.jpg";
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
                    title: "Fant du oversettelsesfeil, inkonsekvenser eller vil du bidra?",
                    text: "Klikk her for å bidra til å forbedre oversettelsen på Crowdin.",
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
                    "nb-NO",
                    "Vanilla",
                    "nb-NO.json");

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
                    log.Warn("Failed to deserialize Vanilla/nb-NO.json");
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
                    "nb-NO",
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
            "Trikkespor kan bygges direkte oppå eksisterende veier. Ingen grunn til å gjøre noe om igjen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Hvis du går tom for byggeplass, se om du kan kjøpe en ny kartrute!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Når du plasserer en bytjenestebygning, vises tjenestedekningsområdet til eksisterende bygninger av samme type."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Utenforliggende forbindelser er alle land-, sjø- eller luftruter ut av byen din. De håndterer eksport, import og turisttrafikk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Mange verktøy kan brukes i ulike moduser. Sjekk nederst til venstre på skjermen for alternativer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Boligsoner fungerer best nær arbeidsplasser."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Kommersielle soner fungerer best nær potensielle kunder."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Industrisoner fungerer best nær ressurser, men skaper også forurensning."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Eksisterende soner kan omsoneres ved ganske enkelt å tildele en ny sonetype oppå den gamle."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Å nå nye milepæler gir tilgang til nye bytjenester."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ved å justere skatter kan du bestemme hvor mye innbyggere, bedrifter og industri betaler til bybudsjettet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Budsjettet for hver bytjeneste kan justeres individuelt i byøkonomiskjermen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Etter hver arbeidsøkt trenger bytjenestekjøretøy litt tid ute av drift for tanking, vedlikehold og lignende. Enkelte oppgraderinger forkorter denne perioden."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "I tillegg til bakkenivå kan veier og spor også bygges på hevede plattformer, samt under bakken."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Ferskvann kan pumpes fra underjordiske forekomster, samt fra elver og innsjøer."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Informasjonsvisninger viser informasjon om byen med visuelle overlegg. Disse hjelper deg å forstå hva som skjer og hvor."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Sonebestemte bygninger har 5 utviklingsnivåer. Bygninger på høyere nivå har økte vedlikeholdskostnader, men produserer også mindre søppel og forurensning. De forbruker også mindre vann og elektrisitet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Naturkatastrofer kan ramme byen tilfeldig. Varslingssystemer og nødtilfluktsrom kan hjelpe innbyggerne dine når det skjer. Naturkatastrofer kan også deaktiveres fra innstillingsmenyen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Naturressurser brukes av lokal industri. Når du har aktivt landbruk, skogbruk, oljeboring eller gruvedrift, dukker også andre relaterte næringer opp."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Hver innbygger, kjøretøy og bygning kan velges individuelt. Dette åpner et informasjonspanel som viser deg mer informasjon."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Avanserte former for bytjenestebygninger kan låses opp i milepælpanelet, under deres spesifikke utviklingstrær."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Hold øye med Chirper, sosiale medier-strømmen. Innbyggerne dine kommer garantert til å skrive når ting går bra. Eller dårlig."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Du kan pause eller øke hastigheten på tidsforløpet når det er nødvendig. Kontrollene er nederst til venstre på skjermen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "De fleste bytjenestebygninger kan oppgraderes ytterligere etter bygging. Oppgraderinger forbedrer bygningens driftskapasitet eller gir ekstra funksjonalitet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Du kan innføre politikker for å endre hvordan visse ting i byen fungerer. Byomfattende politikker kan aktiveres på byinformasjonspanelet, og distriktspolitikker fra informasjonspanelene til enkeltdistrikter."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Vær og trafikk forårsaker slitasje på veier, noe som fører til lavere kjørehastigheter og øker sannsynligheten for ulykker. Veireparasjoner håndteres av bytjenesten Veivedlikehold."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Tilgang til medisinske, politi- og brannhelikoptre gis ved å bygge heliport-oppgraderingen på relevante bytjenestebygninger."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "De fleste bygninger trenger veitilkobling, siden veier kommer med integrert strøm- og vanninfrastruktur."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Vær oppmerksom på plasseringen av grunnvannsforekomster for å unngå å forurense dem når du plasserer industrisoner eller brenselfyrte kraftverk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Alle veiledningstekster i spillet samles i rådgiverpanelet øverst til høyre på skjermen, slik at du kan gå tilbake til dem når det er nødvendig."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Kjøp av nye kartruter krever både penger og nok utvidelsestillatelser."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Din globale temainnstilling definerer standardstilen for bygninger og veier. Du kan alltid endre dette i spillet hvis du ønsker."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Parallellmodus i verktøyalternativer lar deg bygge to sett med veier eller spor ved siden av hverandre."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Eksisterende bytjeneste- og signaturbygninger kan flyttes til et nytt sted ved å åpne bygningens informasjonspanel og velge Flytt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elbusser er tilgjengelige gjennom en bussdepot-oppgradering."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Hvis du vil at en bytjeneste kun skal fungere innenfor et bestemt distrikt, åpne bygningens informasjonspanel og velg Driftsdistrikter."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Vær oppmerksom når du bygger vannpumpestasjoner. Forurenset vann vil gjøre innbyggerne syke."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Antall svingfelt i et kryss påvirkes av veitypene. Prøv å bruke asymmetriske veier der du trenger flere svingfelt.")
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
