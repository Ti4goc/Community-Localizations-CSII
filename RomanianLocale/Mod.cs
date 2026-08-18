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

namespace RomanianLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(RomanianLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "romanian-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/RomanianLocale/ro.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "ro-RO",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== Romanian Locale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/ro.jpg";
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
                    title: "Probleme de traducere, neconcordanțe, erori sau vrei doar să ajuți?",
                    text: "Apasă aici pentru a ajuta la îmbunătățirea traducerii pe Crowdin.",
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
                    "ro-RO",
                    "Vanilla",
                    "ro-RO.json");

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
                    log.Warn("Failed to deserialize Vanilla/ro-RO.json");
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
                    "ro-RO",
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
        // subfolder under Localization/ro-RO/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "ro-RO");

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
                                "ro-RO",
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
            "Se încarcă..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Șinele de tramvai pot fi construite direct peste drumurile existente. Nu e nevoie să refaci nimic."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Dacă rămâi fără spațiu de construit, vezi dacă poți achiziționa o nouă Parcelă de Hartă!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Când amplasezi o clădire de Serviciu Municipal, ți se arată zona de acoperire a clădirilor existente de același tip."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Conexiunile Externe sunt orice rute terestre, maritime sau aeriene în afara orașului tău. Ele gestionează traficul de export, import și turism."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Multe unelte pot fi folosite în moduri diferite. Verifică partea din stânga jos a ecranului pentru opțiuni."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Zonele rezidențiale funcționează cel mai bine în apropierea locurilor de muncă."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Zonele comerciale funcționează cel mai bine în apropierea clienților potențiali."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Zonele industriale funcționează cel mai bine în apropierea resurselor, dar creează și poluare."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Zonele existente pot fi rezonate pur și simplu atribuind un nou tip de zonă peste cea veche."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Atingerea de noi Etape permite accesul la noi Servicii Municipale."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ajustând taxele, poți decide cât plătesc rezidenții, companiile și industriile către bugetul orașului."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Bugetul pentru fiecare Serviciu Municipal poate fi ajustat individual în ecranul Economia Orașului."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "După fiecare tură de lucru, vehiculele Serviciilor Municipale au nevoie de timp în afara serviciului pentru realimentare, întreținere etc. Unele îmbunătățiri scurtează această perioadă."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Pe lângă nivelul solului, drumurile și șinele pot fi construite și pe platforme înălțate, precum și subteran."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Apa potabilă poate fi pompată din zăcăminte subterane, precum și din râuri și lacuri."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Vizualizările de Informații afișează informații despre oraș cu suprapuneri vizuale. Acestea te ajută să înțelegi ce se întâmplă și unde."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Clădirile zonate au 5 niveluri de dezvoltare. Clădirile de nivel superior au costuri de întreținere mai mari, dar produc și mai puține gunoaie și poluare. De asemenea, consumă mai puțină apă și electricitate."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Dezastrele naturale pot lovi orașul la întâmplare. Sistemele de avertizare și adăposturile de urgență îți pot ajuta cetățenii când se întâmplă asta. Dezastrele naturale pot fi și dezactivate din meniul de opțiuni."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Resursele naturale sunt folosite de industria locală. Când ai industrii active de Agricultură, Silvicultură, Foraj Petrolier sau Minerit, apar și alte industrii conexe."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Fiecare cetățean, vehicul și clădire poate fi selectat individual. Aceasta deschide un panou de informații care îți arată mai multe detalii."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Formele avansate de clădiri de Serviciu Municipal pot fi deblocate în panoul de Etape, în arborii lor specifici de dezvoltare."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Ține un ochi pe Chirper, fluxul de social media. Cetățenii tăi sigur vor scrie când lucrurile merg bine. Sau prost."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Poți pune pauză sau accelera scurgerea timpului oricând este necesar. Comenzile se află în colțul din stânga jos al ecranului."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Majoritatea clădirilor de Serviciu Municipal pot fi îmbunătățite ulterior. Îmbunătățirile sporesc capacitatea operațională a clădirii sau oferă funcționalități suplimentare."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Poți adopta Politici pentru a schimba modul în care funcționează anumite lucruri în oraș. Politicile la nivelul orașului pot fi activate din panoul de Informații al Orașului, iar politicile de district din Panourile de Informații ale districtelor individuale."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Vremea și traficul provoacă uzura drumurilor, ceea ce duce la viteze de conducere mai mici și crește probabilitatea de accidente. Reparațiile drumurilor sunt gestionate de serviciul municipal de Întreținere a Drumurilor."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Accesul la elicoptere Medicale, de Poliție și de Pompieri se obține construind îmbunătățirea Heliport la clădirile de Serviciu Municipal relevante."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Majoritatea clădirilor au nevoie de o conexiune la drum, deoarece drumurile vin cu infrastructură integrată de electricitate și apă."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Fii atent la locațiile zăcămintelor de apă subterană pentru a evita poluarea lor atunci când amplasezi zone industriale sau centrale electrice pe combustibil."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Toate textele de îndrumare din joc sunt adunate în panoul Consilier din colțul din dreapta sus al ecranului, așa că te poți întoarce la ele oricând este necesar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Achiziționarea de noi Parcele de Hartă necesită atât bani, cât și suficiente Permise de Extindere."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Setarea Temei Globale definește stilul implicit al clădirilor și drumurilor. Poți schimba oricând acest lucru în joc, dacă dorești."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Modul paralel din opțiunile uneltei îți permite să construiești două seturi de drumuri sau șine una lângă alta."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Clădirile existente de Serviciu Municipal și Emblematice pot fi mutate într-o nouă locație deschizând panoul de informații al clădirii și selectând Relocare."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Autobuzele electrice sunt disponibile printr-o îmbunătățire a Depoului de Autobuze."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Dacă vrei ca un Serviciu Municipal să funcționeze doar într-un anumit district, deschide panoul de informații al clădirii și selectează Districte de Operare."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Fii atent când construiești stații de pompare a apei. Apa poluată îi va îmbolnăvi pe cetățeni."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Numărul benzilor de virare la o intersecție este afectat de tipurile de drumuri. Încearcă să folosești drumuri asimetrice acolo unde ai nevoie de mai multe benzi de virare.")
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
