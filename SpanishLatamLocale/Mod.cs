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

namespace SpanishLatamLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(SpanishLatamLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "spanish-latam-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri;

        private static bool _crowdinNotificationShown;

        // Bounds retries after a *failed* attempt (NotificationSystem
        // throwing, e.g. because it isn't fully ready yet the very first
        // frame GameMode flips to MainMenu). Without this, one transient
        // failure used to give up forever (see history below), which is a
        // plausible explanation for "the notification only shows up after
        // I open Settings" - reaching MainMenu might race the UI, and only
        // the *next* interaction (such as picking a language) coincides
        // with the notification system finally being ready.
        private const int MaxCrowdinNotificationAttempts = 30;

        private static int _crowdinNotificationAttempts;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "es-419",
                BootstrapLocaleSource.Instance);

            // AddSource() alone only supplies translation content for a
            // locale id - it does NOT register that id as a genuinely
            // supported locale (SupportsLocale/SetActiveLocale silently
            // reject it and the vanilla Language dropdown won't list it).
            // AddLocale() is the separate call that actually does that.
            // SystemLanguage.Vietnamese is used purely as a unique
            // placeholder key (this mod's Spanish variant has no real
            // corresponding Unity SystemLanguage value, and Spanish itself
            // is already claimed by the vanilla es-ES entry) - it must stay
            // unique across every locale mod in this repo, since the
            // engine appears to key locale registration on this enum value
            // and a collision throws on the second AddLocale call.
            localizationManager.AddLocale(
                "es-419",
                SystemLanguage.Vietnamese,
                "Español (Latinoamérica)");

            localizationManager.LoadAvailableLocales();

            log.Info("=== Spanish (Latin America) Locale Mod Loading ===");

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

                    _crowdinThumbnailUri = LoadThumbnail(modDirectory, "es.jpg");
                }
            }

            // Refresh once more after the complete entry source has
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
                    title: "¿Quieres ayudar a mejorar la traducción?",
                    text: "Haz clic aquí para ayudar a mejorar la traducción en Crowdin.",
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
            try { var imagePath = Path.Combine(modDirectory, fileName); if (!File.Exists(imagePath)) { log.Warn($"Notification thumbnail not found: {imagePath}"); return null; } return "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(imagePath)); }
            catch (Exception e) { log.Warn($"Could not load notification thumbnail: {e.Message}"); return null; }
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
                    "es-419",
                    "Vanilla",
                    "es-419.json");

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
                    log.Warn("Failed to deserialize Vanilla/es-419.json");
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
                    "es-419",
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
        // subfolder under Localization/es-419/ with one or more JSON
        // files inside - any filename is accepted, since different packs
        // may be populated at different times using different naming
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
                var localizationDir = Path.Combine(modDir, "Localization", "es-419");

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
                                "es-419",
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
            "Cargando..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Puedes construir vías de metro ligero directamente sobre las calles, sin necesidad de rehacer nada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Si te falta espacio para construir, ¡intenta adquirir una nueva área del mapa!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Al colocar un edificio público, puedes ver el área de cobertura de los servicios cercanos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Las conexiones terrestres, marítimas y aéreas conectan tu ciudad con el mundo, facilitando exportaciones, importaciones y turismo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Muchas herramientas tienen distintos modos de uso. Explora las opciones en la esquina inferior izquierda de la pantalla."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Las zonas residenciales prosperan cuando están cerca de los lugares de trabajo, creando una vida urbana más dinámica."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Las zonas comerciales funcionan mejor cuando están cerca de clientes potenciales."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Las zonas industriales operan mejor cerca de recursos naturales, pero también generan contaminación."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Puedes reemplazar zonas existentes aplicando un nuevo tipo de zona encima."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Alcanzar nuevos hitos desbloquea nuevos servicios municipales, llevando tu ciudad a nuevos niveles."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ajusta los impuestos y define cuánto contribuyen los residentes, comercios e industrias al presupuesto de la ciudad."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Gestiona el presupuesto de cada servicio municipal individualmente en la pantalla de Economía de la Ciudad."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Los vehículos de los servicios municipales necesitan tiempo para reabastecerse y hacer mantenimiento después de cada turno. Algunas mejoras pueden reducir ese tiempo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Las calles y las vías se pueden construir elevadas o subterráneas, no están limitadas al nivel del suelo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "El agua potable puede obtenerse de depósitos subterráneos, ríos y lagos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Los paneles de información ofrecen datos valiosos sobre la ciudad y te ayudan a seguir lo que ocurre en cada zona."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Los edificios zonificados tienen 5 niveles de desarrollo. Los niveles más altos tienen costos de mantenimiento mayores, pero producen menos basura y contaminación, además de consumir menos agua y electricidad."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Los desastres naturales pueden ocurrir aleatoriamente. Los sistemas de alerta y los refugios de emergencia son fundamentales para proteger a los ciudadanos. Puedes desactivar los desastres naturales en el menú de opciones."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Los recursos naturales son esenciales para la industria local. Las industrias agrícolas, forestales, petroleras o mineras atraen otras industrias relacionadas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Cada ciudadano, vehículo y edificio se puede seleccionar individualmente, abriendo un panel de información con más detalles."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Las versiones avanzadas de los edificios de servicios municipales se pueden desbloquear en el panel de Hitos, dentro de sus ramas específicas de desarrollo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Presta atención a Chirper, la red social de la ciudad. Los ciudadanos comparten opiniones y preocupaciones, manteniéndote al tanto de lo que piensan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Puedes pausar o acelerar el tiempo según lo necesites. Los controles están en la esquina inferior izquierda de la pantalla."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Muchos edificios de servicios municipales se pueden mejorar después de construirlos. Las mejoras aumentan la capacidad o añaden nuevas funciones."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Aplica políticas para ajustar el funcionamiento de la ciudad. Las políticas generales se pueden activar en el panel de Información de la Ciudad, mientras que las políticas específicas se pueden aplicar en los distritos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "El clima y el tráfico desgastan las calles, disminuyendo la velocidad de conducción y aumentando el riesgo de accidentes. El servicio de mantenimiento de la ciudad se encarga de las reparaciones."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Para tener acceso a helicópteros médicos, de policía y de bomberos, instala un helipuerto en los respectivos edificios de servicio."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "La mayoría de los edificios necesita una conexión vial, ya que las calles cuentan con infraestructura de electricidad y agua."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Presta atención a los depósitos de agua subterráneos y evita contaminarlos al colocar zonas industriales o plantas de combustible cerca."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Todos los consejos del juego están en el Panel de Consejos, en la esquina superior derecha de la pantalla; puedes consultarlos cuando quieras."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Comprar nuevas áreas del mapa requiere suficiente dinero y licencias de expansión."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "La configuración del Tema Global define el estilo predeterminado de los edificios y calles. Puedes cambiarlo durante la partida si lo deseas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "El modo paralelo de la herramienta permite construir dos calles o vías una al lado de la otra."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Puedes cambiar de lugar los edificios de servicios municipales y los emblemáticos. Solo abre el panel de información y selecciona 'Reubicar'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Los autobuses eléctricos están disponibles después de una mejora del depósito de autobuses."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Para que un servicio municipal funcione solo en un distrito específico, abre el panel de información del edificio y selecciona 'Distritos operativos'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Ten cuidado al construir estaciones de bombeo de agua. El agua contaminada puede enfermar a los ciudadanos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "El número de carriles de giro en una intersección depende del tipo de calle. Usa calles asimétricas cuando necesites más carriles de giro.")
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
