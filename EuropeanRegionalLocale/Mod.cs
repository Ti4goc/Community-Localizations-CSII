using Colossal;
using Colossal.Localization;
using Colossal.Logging;

using Game;
using Game.Modding;
using Game.PSI;
using Game.SceneFlow;
using Game.Settings;

using Newtonsoft.Json;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

using UnityEngine;

namespace EuropeanRegionalLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(EuropeanRegionalLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationIdPrefix =
            "european-regional-locale-crowdin-notification-";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _modDirectory;

        private static bool _crowdinNotificationsShown;

        // Bounds retries after a *failed* attempt (NotificationSystem
        // throwing, e.g. because it isn't fully ready yet the very first
        // frame GameMode flips to MainMenu). Without this, one transient
        // failure used to give up forever - see the matching fix/comment
        // in SpanishLatamLocale's Mod.cs for the full reasoning.
        private const int MaxCrowdinNotificationAttempts = 30;

        private static int _crowdinNotificationAttempts;

        // One notification card per supported language, all shown together
        // at the same time (each with its own id/title/text/thumbnail) -
        // not swapped based on the active locale.
        private static readonly (string Id, string Title, string Text, string Thumbnail)[] CrowdinNotifications =
        {
            (
                "ca",
                "Vols ajudar a millorar la traducció?",
                "Fes clic aquí per ajudar a millorar la traducció a Crowdin.",
                "ca.jpg"),
            (
                "gl",
                "Queres axudar a mellorar a tradución?",
                "Preme aquí para axudar a mellorar a tradución en Crowdin.",
                "gl.jpg"),
            (
                "eu",
                "Itzulpena hobetzen lagundu nahi duzu?",
                "Egin klik hemen Crowdin-en itzulpena hobetzen laguntzeko.",
                "eu.jpg"),
            (
                "oc",
                "Vòls ajudar a melhorar la traduccion?",
                "Clica aquí per ajudar a melhorar la traduccion sus Crowdin.",
                "oc.jpg"),
            (
                "cy",
                "Eisiau helpu gwella'r cyfieithiad?",
                "Cliciwch yma i helpu gwella'r cyfieithiad ar Crowdin.",
                "cy.jpg"),
        };

        // Regional/minority languages of Europe supported by this mod. Each
        // one is registered as its own entry in the game's own native
        // Language dropdown (Options > Interface), sorted alphabetically
        // alongside every built-in language - no custom in-mod UI needed at
        // all.
        //
        // AddSource() alone only supplies translation content for a locale
        // id - it does NOT register that id as a genuinely supported
        // locale (SupportsLocale/SetActiveLocale silently reject it and the
        // vanilla dropdown won't list it). AddLocale() is the separate call
        // that actually does that.
        private static readonly (string LocaleId, string FolderName, SystemLanguage SystemLanguage, string DisplayName)[] SupportedLocales =
        {
            ("ca-ES", "ca-ES", SystemLanguage.Catalan, "Català"),
            ("gl-ES", "gl-ES", SystemLanguage.Unknown, "Galego"),
            ("eu-ES", "eu-ES", SystemLanguage.Basque, "Euskara"),
            // Was SystemLanguage.Unknown, same as gl-ES above - the engine
            // keys locale registration on this enum value, so two locales
            // sharing it collides and AddLocale() throws on the second one
            // ("An item with the same key has already been added. Key:
            // Unknown"), aborting this mod's OnLoad before gl-ES/eu-ES/oc-FR
            // ever reach the Language dropdown. Faroese is an unused
            // placeholder distinct from every other value already claimed
            // in this repo (see SpanishLatamLocale/Mod.cs for the matching
            // note on es-419, which independently needed its own unique
            // placeholder for the same reason).
            ("oc-FR", "oc-FR", SystemLanguage.Faroese, "Occitan"),
            // Icelandic is another unused placeholder, distinct from every
            // other value already claimed above (and from Vietnamese/
            // es-419 in SpanishLatamLocale) - see the note on oc-FR above
            // for why this has to be unique.
            ("cy-GB", "cy-GB", SystemLanguage.Icelandic, "Cymraeg"),
        };

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register tiny in-memory locales - one per supported language -
            // before doing any logging, asset lookup, file I/O, JSON
            // deserialization or reflection. This is the earliest point
            // available to a regular Paradox code mod, and it ensures the
            // loading screen title and hints appear translated immediately
            // even before the full per-language JSON files are read from disk.
            var localizationManager = GameManager.instance.localizationManager;

            localizationManager.AddSource(
                "ca-ES",
                CatalanBootstrapLocaleSource.Instance);
            localizationManager.AddSource(
                "gl-ES",
                GalicianBootstrapLocaleSource.Instance);
            localizationManager.AddSource(
                "eu-ES",
                BasqueBootstrapLocaleSource.Instance);
            localizationManager.AddSource(
                "oc-FR",
                OccitanBootstrapLocaleSource.Instance);
            localizationManager.AddSource(
                "cy-GB",
                WelshBootstrapLocaleSource.Instance);

            foreach (var (localeId, _, systemLanguage, displayName) in SupportedLocales)
            {
                localizationManager.AddLocale(localeId, systemLanguage, displayName);
            }

            localizationManager.LoadAvailableLocales();

            log.Info("=== European Regional Languages Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    foreach (var (localeId, folderName, systemLanguage, displayName) in SupportedLocales)
                    {
                        TryAddVanillaSource(localizationManager, modDirectory, localeId, folderName);
                        TryAddDlcSources(localizationManager, modDirectory, localeId, folderName);
                    }

                    _modDirectory = modDirectory;
                }
            }

            // Refresh once more after the complete per-language sources have
            // replaced the minimal bootstrap sources.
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

                if (_crowdinNotificationsShown)
                {
                    return true;
                }

                foreach (var (id, title, text, thumbnail) in CrowdinNotifications)
                {
                    var identifier = CrowdinNotificationIdPrefix + id;
                    var thumbnailUri = LoadThumbnail(_modDirectory, thumbnail);

                    NotificationSystem.Pop(identifier);

                    NotificationSystem.Push(
                        identifier: identifier,
                        title: title,
                        text: text,
                        thumbnail: thumbnailUri,
                        onClicked: () => Application.OpenURL(CrowdinUrl)
                    );
                }

                _crowdinNotificationsShown = true;

                log.Info(
                    $"Displayed {CrowdinNotifications.Length} Crowdin " +
                    "notifications (one per supported language).");

                return true;
            }
            catch (Exception e)
            {
                _crowdinNotificationAttempts++;

                if (_crowdinNotificationAttempts >= MaxCrowdinNotificationAttempts)
                {
                    log.Warn(
                        $"Giving up on the Crowdin notification after " +
                        $"{_crowdinNotificationAttempts} failed attempts: {e.Message}");
                    return true;
                }

                log.Warn(
                    $"Could not display the Crowdin notification " +
                    $"(attempt {_crowdinNotificationAttempts}, will retry): {e.Message}");
                return false;
            }
        }

        private static string LoadThumbnail(string modDirectory, string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(modDirectory))
                {
                    log.Warn("Could not determine the mod directory for notification thumbnails.");
                    return null;
                }

                var imagePath = Path.Combine(modDirectory, fileName);

                if (!File.Exists(imagePath))
                {
                    log.Warn($"Notification thumbnail not found: {imagePath}");
                    return null;
                }

                return "data:image/jpeg;base64," +
                    Convert.ToBase64String(File.ReadAllBytes(imagePath));
            }
            catch (Exception e)
            {
                log.Warn($"Could not load notification thumbnail: {e.Message}");
                return null;
            }
        }

        private void TryAddVanillaSource(
            LocalizationManager localizationManager,
            string modDir,
            string localeId,
            string folderName)
        {
            try
            {
                var vanillaJson = Path.Combine(
                    modDir,
                    "Localization",
                    folderName,
                    "Vanilla",
                    $"{folderName}.json");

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
                    log.Warn($"Failed to deserialize Vanilla/{folderName}.json");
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
                    localeId,
                    new VanillaLocaleSource(allEntries, indexCounts));

                log.Info(
                    $"[{localeId}] Added {allEntries.Count} entries, " +
                    $"{indexCounts.Count} indexed categories");
            }
            catch (Exception e)
            {
                log.Warn(
                    $"[{localeId}] Could not add vanilla source: {e.Message}");
            }
        }

        // Loads translations for the Creator Packs / DLC (Bridges & Ports,
        // City Stations, Dragon Gate, Leisure Venues, Mediterranean
        // Heritage, Modern Architecture, Office Evolution, Skyscrapers,
        // Supply Chains, Urban Promenades). Each pack lives in its own
        // subfolder under Localization/<folderName>/ with one or more JSON
        // files inside - any filename is accepted, since different packs
        // were populated at different times using different naming
        // conventions (some as <locale>.json, some as <PackName>.json
        // straight from a Crowdin export). Missing/DLC-not-owned packs
        // simply translate keys the game never asks for, which is
        // harmless.
        private void TryAddDlcSources(
            LocalizationManager localizationManager,
            string modDir,
            string localeId,
            string folderName)
        {
            try
            {
                var localizationDir = Path.Combine(modDir, "Localization", folderName);

                if (!Directory.Exists(localizationDir))
                {
                    return;
                }

                foreach (var packDir in Directory.GetDirectories(localizationDir))
                {
                    var packName = Path.GetFileName(packDir);

                    // Vanilla is loaded separately above.
                    if (packName == "Vanilla")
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
                                localeId,
                                new VanillaLocaleSource(entries, new Dictionary<string, int>()));

                            log.Info(
                                $"[{localeId}] Added {entries.Count} entries from " +
                                $"{packName}/{Path.GetFileName(jsonFile)}");
                        }
                        catch (Exception e)
                        {
                            log.Warn($"[{localeId}] Failed to load {jsonFile}: {e.Message}");
                        }
                    }
                }
            }
            catch (Exception e)
            {
                log.Warn($"[{localeId}] TryAddDlcSources failed: {e.Message}");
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
            foreach (var (id, _, _, _) in CrowdinNotifications)
            {
                NotificationSystem.Pop(CrowdinNotificationIdPrefix + id);
            }

            _crowdinNotificationsShown = false;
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

                foreach (var kv in _entries)
                {
                    yield return new KeyValuePair<string, string>(kv.Key, kv.Value);
                }
            }

            public void Unload()
            {
            }
        }

        private sealed class CatalanBootstrapLocaleSource : IDictionarySource
        {
            public static readonly CatalanBootstrapLocaleSource Instance =
                new CatalanBootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Carregant…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Les vies de tramvia es poden construir directament sobre carreteres existents. No cal refer res."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Si t'estàs quedant sense espai per construir, mira si pots comprar una nova Casella del Mapa!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "En col·locar un edifici de Servei Municipal, es mostra l'àrea de cobertura del servei dels edificis existents del mateix tipus."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Les Connexions Exteriors són qualsevol ruta terrestre, marítima o aèria fora de la teva ciutat. Gestionen l'exportació, la importació i el trànsit turístic."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Moltes eines es poden fer servir en diferents modes. Consulta la part inferior esquerra de la pantalla per veure les opcions."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Les zones residencials funcionen millor a prop dels llocs de treball."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Les zones comercials funcionen millor a prop de clients potencials."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Les zones industrials funcionen millor a prop dels recursos, però també generen contaminació."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Les zones existents es poden tornar a zonificar simplement assignant un nou tipus de zona sobre l'antiga."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Assolir noves Fites permet accedir a nous Serveis Municipals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ajustant els impostos, pots decidir quant paguen els residents, les empreses i les indústries al pressupost de la ciutat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "El pressupost de cada Servei Municipal es pot ajustar individualment a la pantalla d'Economia de la Ciutat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Després de cada torn de treball, els vehicles de Servei Municipal necessiten passar temps fora de servei per repostar, fer manteniment, etc. Algunes millores escurcen aquest període."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "A més del nivell del terra, les carreteres i les vies també es poden construir en plataformes elevades i sota terra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "L'aigua dolça es pot bombejar des de dipòsits subterranis, així com des de rius i llacs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Les Vistes d'Informació mostren informació sobre la ciutat amb capes visuals. Aquestes t'ajuden a entendre què passa i on."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Els edificis zonificats tenen 5 nivells de desenvolupament. Els edificis de nivell superior tenen costos de manteniment més alts, però també produeixen menys escombraries i contaminació. També consumeixen menys aigua i electricitat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Els desastres naturals poden colpejar la ciutat a l'atzar. Els sistemes d'avís i els refugis d'emergència poden ajudar els teus ciutadans quan això passi. Els Desastres Naturals també es poden desactivar des del menú d'opcions."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Els recursos naturals els fa servir la indústria local. Quan tens indústries actives d'Agricultura, Silvicultura, Perforació de Petroli o Mineria, també apareixen altres indústries relacionades."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Cada ciutadà, vehicle i edifici es pot seleccionar individualment. Això obre un panell d'informació que et mostra més informació."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Les formes avançades dels edificis de Servei Municipal es poden desbloquejar al panell de Fites, sota els seus arbres de desenvolupament específics."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Vigila Chirper, el canal de xarxes socials. Els teus ciutadans segur que escriuran quan les coses vagin bé. O malament."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Pots pausar o accelerar el pas del temps quan sigui necessari. Els controls són a la cantonada inferior esquerra de la pantalla."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "La majoria dels edificis de Servei Municipal es poden millorar més després de construir-los. Les millores augmenten la capacitat operativa de l'edifici o proporcionen funcionalitats addicionals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Pots aplicar Polítiques per canviar com funcionen certes coses a la ciutat. Les polítiques de tota la ciutat es poden activar al panell d'Informació de la Ciutat, i les polítiques de districte des dels Panells d'Informació dels districtes individuals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "El temps i el trànsit desgasten les carreteres, cosa que redueix la velocitat de conducció i augmenta la probabilitat d'accidents. Les reparacions de carreteres les gestiona el servei municipal de Manteniment de Carreteres."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "L'accés als helicòpters Mèdics, de Policia i de Bombers s'obté construint la millora d'Helipista als edificis de Servei Municipal corresponents."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "La majoria dels edificis necessiten una connexió a la carretera, ja que les carreteres inclouen infraestructura d'electricitat i aigua integrada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Presta atenció a la ubicació dels dipòsits d'aigües subterrànies per evitar contaminar-los en col·locar zones industrials o centrals elèctriques de combustible."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Tots els textos de guia del joc es recullen al panell d'Assessor a la cantonada superior dreta de la pantalla, perquè puguis tornar-hi sempre que calgui."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Comprar noves Caselles del Mapa requereix tant diners com prou Permisos d'Expansió."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "La configuració del Tema Global defineix l'estil predeterminat dels edificis i les carreteres. Sempre pots canviar-ho dins del joc si ho desitges."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "El mode paral·lel a les opcions de l'eina et permet construir dos conjunts de carreteres o vies l'un al costat de l'altre."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Els edificis existents de Servei Municipal i Emblemàtics es poden moure a una nova ubicació obrint el panell d'informació de l'edifici i seleccionant Reubicar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Els autobusos elèctrics estan disponibles mitjançant una millora del Dipòsit d'Autobusos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Si vols que un Servei Municipal només funcioni dins d'un districte determinat, obre el panell d'informació de l'edifici i selecciona Districtes Operatius."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Vés amb compte en construir estacions de bombeig d'aigua. L'aigua contaminada farà emmalaltir els ciutadans."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "El nombre de carrils de gir en una intersecció es veu afectat pels tipus de carretera. Prova d'utilitzar carreteres asimètriques on necessitis més carrils de gir.")
    };

            private CatalanBootstrapLocaleSource()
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

        private sealed class GalicianBootstrapLocaleSource : IDictionarySource
        {
            public static readonly GalicianBootstrapLocaleSource Instance =
                new GalicianBootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Cargando…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "As vías de tranvía pódense construír directamente sobre estradas existentes. Non fai falta refacer nada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Se te estás quedando sen espazo para construír, comproba se podes mercar unha nova Cela do Mapa!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Ao colocar un edificio de Servizo Municipal, móstrase a área de cobertura do servizo dos edificios existentes do mesmo tipo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "As Conexións Exteriores son calquera ruta terrestre, marítima ou aérea fóra da túa cidade. Xestionan a exportación, a importación e o tráfico turístico."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Moitas ferramentas pódense usar en diferentes modos. Consulta a parte inferior esquerda da pantalla para ver as opcións."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "As zonas residenciais funcionan mellor preto dos postos de traballo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "As zonas comerciais funcionan mellor preto de clientes potenciais."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "As zonas industriais funcionan mellor preto dos recursos, pero tamén xeran contaminación."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "As zonas existentes pódense rezonificar simplemente asignando un novo tipo de zona sobre a antiga."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Acadar novos Fitos permite acceder a novos Servizos Municipais."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Axustando os impostos, podes decidir canto pagan os residentes, as empresas e as industrias ao orzamento da cidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "O orzamento de cada Servizo Municipal pódese axustar individualmente na pantalla de Economía da Cidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Despois de cada quenda de traballo, os vehículos de Servizo Municipal necesitan pasar un tempo fóra de servizo para repostar, facer mantemento, etc. Algunhas melloras acurtan este período."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Ademais do nivel do chan, as estradas e as vías tamén se poden construír en plataformas elevadas e baixo terra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "A auga doce pódese bombear desde depósitos subterráneos, así como desde ríos e lagos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "As Vistas de Información mostran información sobre a cidade con capas visuais. Estas axúdanche a entender que está a pasar e onde."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Os edificios zonificados teñen 5 niveis de desenvolvemento. Os edificios de nivel superior teñen custos de mantemento máis altos, pero tamén producen menos lixo e contaminación. Tamén consumen menos auga e electricidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Os desastres naturais poden golpear a cidade ao azar. Os sistemas de aviso e os refuxios de emerxencia poden axudar aos teus cidadáns cando isto pase. Os Desastres Naturais tamén se poden desactivar desde o menú de opcións."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Os recursos naturais úsaos a industria local. Cando tes industrias activas de Agricultura, Silvicultura, Perforación de Petróleo ou Minaría, tamén aparecen outras industrias relacionadas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Cada cidadán, vehículo e edificio pódese seleccionar individualmente. Isto abre un panel de información que che mostra máis información."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "As formas avanzadas dos edificios de Servizo Municipal pódense desbloquear no panel de Fitos, baixo as súas árbores de desenvolvemento específicas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Vixía Chirper, o feed de redes sociais. Os teus cidadáns seguro que escriben cando as cousas van ben. Ou mal."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Podes pausar ou acelerar o paso do tempo cando sexa necesario. Os controis están na esquina inferior esquerda da pantalla."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "A maioría dos edificios de Servizo Municipal pódense mellorar máis despois de construílos. As melloras aumentan a capacidade operativa do edificio ou proporcionan funcionalidades adicionais."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Podes aplicar Políticas para cambiar como funcionan certas cousas na cidade. As políticas de toda a cidade pódense activar no panel de Información da Cidade, e as políticas de distrito desde os Paneis de Información dos distritos individuais."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "O tempo e o tráfico desgastan as estradas, o que reduce a velocidade de condución e aumenta a probabilidade de accidentes. As reparacións de estradas xestiónaas o servizo municipal de Mantemento de Estradas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "O acceso aos helicópteros Médicos, de Policía e de Bombeiros obtense construíndo a mellora de Helipuerto nos edificios de Servizo Municipal correspondentes."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "A maioría dos edificios necesitan unha conexión á estrada, xa que as estradas inclúen infraestrutura de electricidade e auga integrada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Presta atención á localización dos depósitos de augas subterráneas para evitar contaminalos ao colocar zonas industriais ou centrais eléctricas de combustible."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Todos os textos de guía do xogo recóllense no panel de Asesor na esquina superior dereita da pantalla, para que poidas volver a eles sempre que sexa necesario."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Mercar novas Celas do Mapa require tanto cartos como suficientes Permisos de Expansión."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "A configuración do Tema Global define o estilo predeterminado dos edificios e das estradas. Sempre podes cambiar isto dentro do xogo se o desexas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "O modo paralelo nas opcións da ferramenta permíteche construír dous conxuntos de estradas ou vías unha ao carón da outra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Os edificios existentes de Servizo Municipal e Emblemáticos pódense mover a unha nova localización abrindo o panel de información do edificio e seleccionando Reubicar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Os autobuses eléctricos están dispoñibles mediante unha mellora do Depósito de Autobuses."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Se queres que un Servizo Municipal só funcione dentro dun distrito determinado, abre o panel de información do edificio e selecciona Distritos Operativos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Ten coidado ao construír estacións de bombeo de auga. A auga contaminada fará enfermar aos cidadáns."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "O número de carrís de xiro nun cruzamento vese afectado polos tipos de estrada. Proba a usar estradas asimétricas onde necesites máis carrís de xiro.")
    };

            private GalicianBootstrapLocaleSource()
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

        private sealed class BasqueBootstrapLocaleSource : IDictionarySource
        {
            public static readonly BasqueBootstrapLocaleSource Instance =
                new BasqueBootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Kargatzen…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Tranbia-errailak dauden errepideen gainean zuzenean eraiki daitezke. Ez da ezer berregin behar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Eraikitzeko lekurik gabe bazaude, ikusi Mapa-Lauza berri bat eros dezakezun!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Udal Zerbitzuko eraikin bat kokatzean, mota bereko dauden eraikinen zerbitzu-estaldura area erakusten zaizu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Kanpo Konexioak zure hiritik ateratzen diren lehorreko, itsasoko edo aireko edozein bide dira. Esportazioa, inportazioa eta turista-trafikoa kudeatzen dituzte."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Tresna asko modu ezberdinetan erabil daitezke. Begiratu pantailaren behe-ezkerrean aukerak ikusteko."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Bizitegi-eremuek hobeto funtzionatzen dute lantokien ondoan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Merkataritza-eremuek hobeto funtzionatzen dute balizko bezeroen ondoan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Industria-eremuek hobeto funtzionatzen dute baliabideen ondoan, baina kutsadura ere sortzen dute."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Dauden eremuak berriro esparrukatu daitezke, esparru mota berri bat zaharraren gainean esleituz besterik gabe."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Mugarri berrietara iristeak Udal Zerbitzu berrietarako sarbidea ematen du."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Zergak doituz, bizilagunek, enpresek eta industriek hiriaren aurrekontuari zenbat ordaintzen dioten era dezakezu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Udal Zerbitzu bakoitzaren aurrekontua banan-banan doitu daiteke Hiriko Ekonomia pantailan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Lan-txanda bakoitzaren ondoren, Udal Zerbitzuko ibilgailuek denbora bat eman behar dute jarduerarik gabe, erregaia hartzeko, mantentze-lanak egiteko eta abar. Zenbait hobekuntzak epe hori laburtzen dute."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Lur mailaz gain, errepideak eta errailak plataforma altxatuetan zein lur azpian ere eraiki daitezke."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Ur gezea lurpeko gordailuetatik, baita ibaietatik eta lakuetatik ere ponpatu daiteke."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Informazio Ikuspegiek hiriari buruzko informazioa erakusten dute gainjarpen bisualekin. Horiek zer gertatzen ari den eta non ulertzen laguntzen dizute."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Esparrukatutako eraikinek 5 garapen maila dituzte. Maila altuagoko eraikinek mantentze-kostu handiagoak dituzte, baina zabor eta kutsadura gutxiago sortzen dute ere. Ur eta elektrizitate gutxiago kontsumitzen dute ere."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Hondamendi naturalek ausaz jo dezakete hiria. Abisu-sistemek eta larrialdi-aterpeek zure herritarrei lagundu diezaiekete hori gertatzen denean. Hondamendi Naturalak aukeren menutik desgaitu ere daitezke."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Baliabide naturalak toki-industriak erabiltzen ditu. Nekazaritza, Basogintza, Petrolio Zulaketa edo Meatzaritza industria aktiboak dituzunean, lotutako beste industria batzuk ere agertzen dira."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Herritar, ibilgailu eta eraikin bakoitza banan-banan hauta daiteke. Honek informazio-panel bat irekitzen du, informazio gehiago erakusten dizuna."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Udal Zerbitzuko eraikinen forma aurreratuak Mugarri panelean desblokeatu daitezke, dagozkien garapen-zuhaitzen barruan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Erne egon Chirperi begira, gizarte-sareen jarioa. Zure herritarrek gauzak ondo doazenean idatziko dute ziur. Edo gaizki."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Denboraren joana pausatu edo azkartu dezakezu behar duzunean. Kontrolak pantailaren behe-ezkerreko izkinan daude."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Udal Zerbitzuko eraikin gehienak eraiki ondoren gehiago hobetu daitezke. Hobekuntzek eraikinaren funtzionamendu-ahalmena hobetzen dute edo funtzio gehigarriak eskaintzen dituzte."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Politikak ezarri ditzakezu hirian zenbait gauza nola funtzionatzen duten aldatzeko. Hiri osoko politikak Hiriko Informazio panelean aktibatu daitezke, eta auzoko politikak auzo bakoitzaren Informazio Paneletik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Eguraldiak eta trafikoak errepideak higatzen dituzte, gidatzeko abiadura murriztuz eta istripuak gertatzeko probabilitatea handituz. Errepideen konponketak Errepideen Mantentze udal-zerbitzuak kudeatzen ditu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Osasun, Poliziako eta Suhiltzaileen helikopteroetarako sarbidea Helitokia hobekuntza dagozkien Udal Zerbitzuko eraikinetan eraikiz lortzen da."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Eraikin gehienek errepide-konexioa behar dute, errepideek elektrizitate eta ur azpiegitura integratua baitute."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Erne egon lurpeko ur-gordailuen kokapenari, industria-eremuak edo erregaia erretzen duten zentral elektrikoak jartzean ez kutsatzeko."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Jokoaren barruko gidaritza testu guztiak Aholkulari panelean biltzen dira, pantailaren goi-eskuineko izkinan, behar duzunean berriro itzuli ahal izateko."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Mapa-Lauza berriak erosteko dirua eta nahikoa Hedapen Baimen behar dira."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Zure Tema Globalaren ezarpenak eraikinen eta errepideen estilo lehenetsia definitzen du. Nahi izanez gero, hori beti alda dezakezu jokoan bertan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Tresna-aukeretako modu paraleloak errepide edo errail bi multzo elkarren ondoan eraikitzeko aukera ematen dizu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Dauden Udal Zerbitzuko eta Sinadura eraikinak leku berri batera eraman daitezke eraikinaren informazio-panela irekiz eta Lekuz aldatu aukeratuz."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Autobus elektrikoak Autobus Biltegiaren hobekuntza baten bidez eskuragarri daude."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Udal Zerbitzu bat auzo jakin baten barruan bakarrik funtziona dezan nahi baduzu, ireki eraikinaren informazio-panela eta hautatu Funtzionamendu Auzoak."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Kontuz ibili ur-ponpaketa estazioak eraikitzean. Ur kutsatuak herritarrak gaixotuko ditu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Bidegurutze bateko biratzeko erreien kopurua errepide motek eragiten dute. Saiatu errepide asimetrikoak erabiltzen biratzeko errei gehiago behar dituzunean.")
    };

            private BasqueBootstrapLocaleSource()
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

        private sealed class OccitanBootstrapLocaleSource : IDictionarySource
        {
            public static readonly OccitanBootstrapLocaleSource Instance =
                new OccitanBootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Cargament…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Las vias de tramvia se pòdon bastir dirèctament sus las rotas existentas. Cal pas res refar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Se manca de plaça per bastir, agacha se pòs crompar una nòva Tièra de Mapa!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Quand plaças un edifici de Servici Municipal, se mòstra la zòna de cobertura del servici dels edificis existents del meteis tipe."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Las Connexions Extèrnas son quina que siá rota terrèstra, maritima o aèria fòra de ta vila. Gerisson l'exportacion, l'importacion e lo trafic turistic."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Fòrça aisinas se pòdon utilizar dins de mòdes diferents. Agacha en bas a esquèrra de l'ecran per veire las opcions."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Las zònas residencialas foncionan melhor a costat dels emplecs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Las zònas comercialas foncionan melhor a costat de clients potencials."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Las zònas industrialas foncionan melhor a costat de las ressorsas, mas produson tanben de polucion."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Se pòt tornar zonar de zònas existentas simplament en assignant un nòu tipe de zòna sus l'ancian."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Arribar a de novèlas Fitas permet d'accedir a de novèls Servicis Municipals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "En ajustant los impòstes, pòs decidir quant paian los residents, las entrepresas e las industrias al budgèt de la vila."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Lo budgèt de cada Servici Municipal se pòt ajustar individualament dins l'ecran d'Economia de la Vila."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Aprèp cada torn de trabalh, los veïculs de Servici Municipal an besonh de temps fòra de servici per far lo ple, l'entreten, etc. D'unas melhoranças escursisson aquel periòde."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "A costat del nivèl del sòl, las rotas e las vias se pòdon bastir tanben sus de plataformas naut levadas e jos tèrra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "L'aiga doça se pòt pompar de reservòris sosterranhs, coma tanben de rius e de lacs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Los Ecrans d'Informacion mòstran d'informacions sus la vila amb de calques visuals. Aquò ajuda a comprene çò que se passa e ont."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Los edificis zonats an 5 nivèls de desvolopament. Los edificis de nivèl superior an de còstes d'entreten mai nauts, mas produson mens de fems e de polucion. Consuman tanben mens d'aiga e d'electricitat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "De catastròfas naturalas pòdon tocar la vila a l'azard. Los sistèmas d'avís e los abrics d'urgéncia pòdon ajudar tos ciutadans quand aquò arriba. Las Catastròfas Naturalas se pòdon tanben desactivar dins lo menut d'opcions."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Las ressorsas naturalas son utilizadas per l'industria locala. Quand as d'industrias activas d'Agricultura, Silvicultura, Forada de Petròli o Minariá, d'autras industrias ligadas aparéisson tanben."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Cada ciutadan, veïcul e edifici se pòt seleccionar individualament. Aquò dobrís un panèl d'informacion que mòstra mai de detalhs."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Las formas avançadas dels edificis de Servici Municipal se pòdon desblocar dins lo panèl de Fitas, jos lors arbres de desvolopament especifics."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Susvelha Chirper, lo flux de rets socialas. Tos ciutadans escriuràn segurament quand las causas van plan. O mal."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Pòs metre en pausa o accelerar lo temps quand cal. Los contraròtles son a l'canton bas esquèrra de l'ecran."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "La màger part dels edificis de Servici Municipal se pòdon encara melhorar aprèp lor construccion. Las melhoranças aumentan la capacitat operacionala de l'edifici o ofrisson de foncionalitats suplementàrias."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Pòs aplicar de Politicas per cambiar cossí certanas causas foncionan dins la vila. Las politicas de tota la vila se pòdon activar dins lo panèl d'Informacion de la Vila, e las politicas de districte dins los panèls d'informacion dels districtes individuals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Lo temps e lo trafic usan las rotas, çò que redusís la velocitat de conduccion e aumenta lo risc d'accidents. Las reparacions de rotas son gerridas pel servici municipal de Manteniment de Rotas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "L'accès als elicoptèrs Medicals, de Polícia e de Pompièrs s'obten en bastissent la melhorança d'Elipista suls edificis de Servici Municipal correspondents."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "La màger part dels edificis an besonh d'una connexion a la rota, perque las rotas incluson una infrastructura d'electricitat e d'aiga integrada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Fai atencion a l'emplaçament dels reservòris d'aigas sosterranhas per evitar de las poluir en plaçant de zònas industrialas o de centralas electricas a combustible."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Totes los tèxtes de guida del jòc son reculhits dins lo panèl de Conselhièr al canton naut dreit de l'ecran, per que puscas i tornar quand vòls."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Crompar de novèlas Tièras de Mapa demanda a l'encòp d'argent e pro de Permeses d'Espandiment."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "La configuracion del Tèma Global definís l'estil per defaut dels edificis e de las rotas. Pòs totjorn o cambiar dins lo jòc se o desiras."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Lo mòde parallèl dins las opcions de l'aisina te permet de bastir doas seguidas de rotas o de vias costat a costat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Los edificis existents de Servici Municipal e Emblematics se pòdon desplaçar cap a un novèl emplaçament en dobrissent lo panèl d'informacion de l'edifici e seleccionant Desplaçar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Los autobuses electrics son disponibles amb una melhorança del Depaus d'Autobuses."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Se vòls qu'un Servici Municipal foncione sonque dins un districte donat, dobrís lo panèl d'informacion de l'edifici e seleccionant Districtes Operacionals."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Ten en compte quand bastisses d'estacions de pompatge d'aiga. L'aiga poluida farà malautes los ciutadans."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Lo nombre de fielas de virada dins un cruzament es afectat pels tipes de rota. Ensaja d'utilizar de rotas asimetricas ont as besonh de mai de fielas de virada.")
    };

            private OccitanBootstrapLocaleSource()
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

        private sealed class WelshBootstrapLocaleSource : IDictionarySource
        {
            public static readonly WelshBootstrapLocaleSource Instance =
                new WelshBootstrapLocaleSource();

            private static readonly KeyValuePair<string, string>[] Entries =
            {
        new KeyValuePair<string, string>(
            "Loading.LOADING_TITLE",
            "Wrth lwytho…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Gellir adeiladu cledrau tram yn uniongyrchol ar ben ffyrdd sy'n bodoli eisoes. Does dim angen ailwneud dim."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Os ydych chi'n rhedeg allan o le i adeiladu, edrychwch a allwch chi brynu Teilsen Map newydd!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Wrth osod adeilad Gwasanaeth Dinesig, dangosir ardal gwasanaeth adeiladau presennol o'r un math."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Cysylltiadau Allanol yw unrhyw lwybrau tir, môr neu awyr allan o'ch dinas. Maent yn trin allforio, mewnforio, a thraffig twristiaid."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Gellir defnyddio llawer o offer mewn dulliau gwahanol. Edrychwch ar waelod chwith y sgrin am opsiynau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Mae parthau preswyl yn gweithio orau ger gweithleoedd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Mae parthau masnachol yn gweithio orau ger cwsmeriaid posibl."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Mae parthau diwydiannol yn gweithio orau ger adnoddau, ond maent hefyd yn creu llygredd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Gellir ailbarthu parthau presennol drwy syml aseinio math parth newydd ar ben yr hen un."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Mae cyrraedd Cerrig Milltir newydd yn caniatáu mynediad at Wasanaethau Dinesig newydd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Drwy addasu trethi, gallwch benderfynu faint mae'r trigolion, cwmnïau a diwydiannau yn ei dalu tuag at gyllideb y ddinas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Gellir addasu cyllideb pob Gwasanaeth Dinesig yn unigol yn sgrin Economi'r Ddinas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Ar ôl pob shifft waith, mae angen i gerbydau Gwasanaeth Dinesig dreulio peth amser allan o wasanaeth ar gyfer ail-lenwi tanwydd, cynnal a chadw, ac ati. Mae rhai uwchraddiadau yn byrhau'r cyfnod hwn."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Yn ogystal â lefel y ddaear, gellir adeiladu ffyrdd a chledrau ar blatfformau uchel yn ogystal ag o dan y ddaear."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Gellir pwmpio dŵr croyw o ddyddodion tanddaearol yn ogystal ag afonydd a llynnoedd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Mae Golygfeydd Gwybodaeth yn dangos gwybodaeth am y ddinas gydag arosodiadau gweledol. Mae'r rhain yn eich helpu i ddeall beth sy'n digwydd a lle."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Mae gan adeiladau wedi'u parthu 5 lefel datblygu. Mae adeiladau lefel uwch yn costio mwy i'w cynnal, ond hefyd yn cynhyrchu llai o sbwriel a llygredd. Maent hefyd yn defnyddio llai o ddŵr a thrydan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Gall trychinebau naturiol daro'r ddinas ar hap. Gall systemau rhybudd a llochesi brys helpu eich dinasyddion pan fydd hynny'n digwydd. Gellir hefyd analluogi Trychinebau Naturiol o'r ddewislen opsiynau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Defnyddir adnoddau naturiol gan y diwydiant lleol. Pan fydd gennych ddiwydiannau Amaethyddiaeth, Coedwigaeth, Drilio Olew neu Fwyngloddio gweithredol, bydd diwydiannau cysylltiedig eraill hefyd yn ymddangos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Gellir dewis pob dinesydd, cerbyd ac adeilad yn unigol. Mae hyn yn agor panel gwybodaeth sy'n dangos mwy o fanylion i chi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Gellir datgloi ffurfiau uwch o adeiladau Gwasanaeth Dinesig ym mhanel y Cerrig Milltir, o dan eu coed datblygu penodol."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Cadwch lygad ar Chirper, y ffrwd cyfryngau cymdeithasol. Mae eich dinasyddion yn siŵr o ysgrifennu pan fydd pethau'n mynd yn dda. Neu'n wael."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Gallwch oedi neu gyflymu llif amser pan fo angen. Mae'r rheolyddion yng nghornel isaf chwith eich sgrin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Gellir uwchraddio'r rhan fwyaf o adeiladau Gwasanaeth Dinesig ymhellach ar ôl eu hadeiladu. Mae uwchraddiadau'n gwella capasiti gweithredu'r adeilad neu'n darparu swyddogaethau ychwanegol."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Gallwch weithredu Polisïau i newid sut mae rhai pethau yn y ddinas yn gweithredu. Gellir actifadu polisïau dinas-eang ar banel Gwybodaeth y Ddinas, a pholisïau dosbarth o Baneli Gwybodaeth dosbarthau unigol."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Mae tywydd a thraffig yn achosi traul ar ffyrdd, sy'n arwain at gyflymder gyrru is ac yn gwneud damweiniau'n fwy tebygol. Mae atgyweiriadau ffyrdd yn cael eu trin gan wasanaeth dinesig Cynnal a Chadw Ffyrdd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Rhoddir mynediad at hofrenyddion Meddygol, Heddlu, a Diffodd Tân drwy adeiladu'r uwchraddiad Llain Lanio ar adeiladau Gwasanaeth Dinesig perthnasol."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Mae angen cysylltiad ffordd ar y rhan fwyaf o adeiladau, gan fod ffyrdd yn dod â seilwaith trydan a dŵr integredig."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Rhowch sylw i leoliadau dyddodion dŵr daear i osgoi eu llygru wrth osod parthau diwydiannol neu bwerdai sy'n llosgi tanwydd."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Mae holl destunau canllaw'r gêm wedi'u casglu ym mhanel y Cynghorydd yng nghornel dde uchaf eich sgrin, fel y gallwch ddychwelyd atynt pryd bynnag y bo angen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Mae prynu Teilsen Map newydd yn gofyn am arian yn ogystal â digon o Drwyddedau Ehangu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Mae gosodiad eich Thema Fyd-eang yn diffinio arddull ragosodedig adeiladau a ffyrdd. Gallwch bob amser newid hyn yn y gêm os dymunwch."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Mae'r modd cyfochrog yn opsiynau'r offeryn yn caniatáu i chi adeiladu dwy set o ffyrdd neu gledrau ochr yn ochr."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Gellir symud adeiladau Gwasanaeth Dinesig a Llofnod presennol i leoliad newydd drwy agor panel gwybodaeth yr adeilad a dewis Adleoli."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Mae bysiau trydan ar gael drwy uwchraddiad Depo Bysiau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Os hoffech i Wasanaeth Dinesig weithredu dim ond o fewn dosbarth penodol, agorwch banel gwybodaeth yr adeilad a dewiswch Dosbarthau Gweithredu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Rhowch sylw wrth adeiladu gorsafoedd pwmpio dŵr. Bydd dŵr llygredig yn gwneud dinasyddion yn sâl."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Mae nifer y lonydd troi mewn cyffordd yn cael ei effeithio gan y mathau o ffyrdd. Ceisiwch ddefnyddio ffyrdd anghymesur lle mae angen mwy o lonydd troi arnoch.")
    };

            private WelshBootstrapLocaleSource()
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
