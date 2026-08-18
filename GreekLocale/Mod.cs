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

namespace GreekLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(GreekLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "greek-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/GreekLocale/el.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "el-GR",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== Greek Locale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/el.jpg";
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
                    title: "Προβλήματα μετάφρασης, ασυνέπειες, σφάλματα ή απλά θέλετε να βοηθήσετε;",
                    text: "Πατήστε εδώ για να βοηθήσετε στη βελτίωση της μετάφρασης στο Crowdin.",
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
                    "el-GR",
                    "Vanilla",
                    "el-GR.json");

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
                    log.Warn("Failed to deserialize Vanilla/el-GR.json");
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
                    "el-GR",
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
        // subfolder under Localization/el-GR/ with one or more JSON files
        // inside - any filename is accepted, since different packs were
        // populated at different times using different naming conventions
        // (some as <locale>.json, some as <PackName>.json straight from a
        // Crowdin export). Missing/DLC-not-owned packs simply translate
        // keys the game never asks for, which is harmless.
        private void TryAddDlcSources(
            LocalizationManager localizationManager,
            string modDir)
        {
            try
            {
                var localizationDir = Path.Combine(modDir, "Localization", "el-GR");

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
                                "el-GR",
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
            "Φόρτωση..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Οι γραμμές τραμ μπορούν να κατασκευαστούν απευθείας πάνω από υπάρχοντες δρόμους. Δεν χρειάζεται να ξαναχτίσετε τίποτα."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Αν σας τελειώσει ο χώρος για δόμηση, δείτε αν μπορείτε να αγοράσετε ένα νέο Τετράγωνο Χάρτη!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Όταν τοποθετείτε ένα κτίριο Δημοτικής Υπηρεσίας, εμφανίζεται η περιοχή κάλυψης των υπαρχόντων κτιρίων του ίδιου τύπου."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Οι Εξωτερικές Συνδέσεις είναι οποιεσδήποτε οδικές, θαλάσσιες ή εναέριες διαδρομές εκτός της πόλης σας. Διαχειρίζονται την κίνηση εξαγωγών, εισαγωγών και τουρισμού."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Πολλά εργαλεία μπορούν να χρησιμοποιηθούν με διαφορετικούς τρόπους. Ελέγξτε την κάτω αριστερή πλευρά της οθόνης για επιλογές."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Οι οικιστικές ζώνες λειτουργούν καλύτερα κοντά σε χώρους εργασίας."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Οι εμπορικές ζώνες λειτουργούν καλύτερα κοντά σε πιθανούς πελάτες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Οι βιομηχανικές ζώνες λειτουργούν καλύτερα κοντά σε πόρους, αλλά δημιουργούν και ρύπανση."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Οι υπάρχουσες ζώνες μπορούν να επανακαθοριστούν απλώς ορίζοντας έναν νέο τύπο ζώνης πάνω από την παλιά."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Η επίτευξη νέων Οροσήμων παρέχει πρόσβαση σε νέες Δημοτικές Υπηρεσίες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ρυθμίζοντας τους φόρους, μπορείτε να αποφασίσετε πόσο πληρώνουν οι κάτοικοι, οι επιχειρήσεις και οι βιομηχανίες προς τον προϋπολογισμό της πόλης."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Ο προϋπολογισμός για κάθε Δημοτική Υπηρεσία μπορεί να ρυθμιστεί ξεχωριστά στην οθόνη Οικονομία της Πόλης."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Μετά από κάθε βάρδια εργασίας, τα οχήματα Δημοτικών Υπηρεσιών χρειάζονται χρόνο εκτός υπηρεσίας για ανεφοδιασμό, συντήρηση κ.λπ. Ορισμένες αναβαθμίσεις μειώνουν αυτή την περίοδο."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Εκτός από το επίπεδο εδάφους, οι δρόμοι και οι σιδηροτροχιές μπορούν επίσης να κατασκευαστούν σε υπερυψωμένες πλατφόρμες, καθώς και υπόγεια."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Το πόσιμο νερό μπορεί να αντληθεί από υπόγειες αποθέσεις, καθώς και από ποτάμια και λίμνες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Οι Προβολές Πληροφοριών εμφανίζουν πληροφορίες για την πόλη με οπτικές επικαλύψεις. Σας βοηθούν να καταλάβετε τι συμβαίνει και πού."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Τα κτίρια ζωνών έχουν 5 επίπεδα ανάπτυξης. Τα κτίρια υψηλότερου επιπέδου έχουν υψηλότερο κόστος συντήρησης, αλλά παράγουν λιγότερα σκουπίδια και ρύπανση. Επίσης καταναλώνουν λιγότερο νερό και ηλεκτρισμό."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Οι φυσικές καταστροφές μπορούν να χτυπήσουν την πόλη τυχαία. Τα συστήματα προειδοποίησης και τα καταφύγια έκτακτης ανάγκης μπορούν να βοηθήσουν τους πολίτες σας όταν συμβαίνει αυτό. Οι φυσικές καταστροφές μπορούν επίσης να απενεργοποιηθούν από το μενού επιλογών."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Οι φυσικοί πόροι χρησιμοποιούνται από την τοπική βιομηχανία. Όταν έχετε ενεργές βιομηχανίες Γεωργίας, Δασοκομίας, Άντλησης Πετρελαίου ή Εξόρυξης, εμφανίζονται και άλλες σχετικές βιομηχανίες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Κάθε πολίτης, όχημα και κτίριο μπορεί να επιλεγεί μεμονωμένα. Αυτό ανοίγει έναν πίνακα πληροφοριών που σας δείχνει περισσότερες λεπτομέρειες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Προηγμένες μορφές κτιρίων Δημοτικών Υπηρεσιών μπορούν να ξεκλειδωθούν στον πίνακα Οροσήμων, στα ειδικά δέντρα ανάπτυξής τους."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Παρακολουθήστε το Chirper, τη ροή κοινωνικών μέσων. Οι πολίτες σας σίγουρα θα γράψουν όταν τα πράγματα πάνε καλά. Ή άσχημα."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Μπορείτε να παγώσετε ή να επιταχύνετε τη ροή του χρόνου όποτε χρειάζεται. Τα χειριστήρια βρίσκονται στην κάτω αριστερή γωνία της οθόνης."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Τα περισσότερα κτίρια Δημοτικών Υπηρεσιών μπορούν να αναβαθμιστούν αργότερα. Οι αναβαθμίσεις αυξάνουν την επιχειρησιακή ικανότητα του κτιρίου ή παρέχουν επιπλέον λειτουργικότητα."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Μπορείτε να υιοθετήσετε Πολιτικές για να αλλάξετε τον τρόπο λειτουργίας ορισμένων πραγμάτων στην πόλη. Οι πολιτικές σε επίπεδο πόλης μπορούν να ενεργοποιηθούν από τον πίνακα Πληροφοριών Πόλης, και οι πολιτικές περιοχής από τους μεμονωμένους Πίνακες Πληροφοριών Περιοχής."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Ο καιρός και η κυκλοφορία προκαλούν φθορά στους δρόμους, οδηγώντας σε χαμηλότερες ταχύτητες οδήγησης και αυξάνοντας την πιθανότητα ατυχημάτων. Οι επισκευές δρόμων γίνονται από τη δημοτική υπηρεσία Συντήρησης Δρόμων."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Η πρόσβαση σε ελικόπτερα Υγείας, Αστυνομίας και Πυροσβεστικής αποκτάται χτίζοντας την αναβάθμιση Ελικοδρομίου στα σχετικά κτίρια Δημοτικών Υπηρεσιών."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Τα περισσότερα κτίρια χρειάζονται σύνδεση με δρόμο, καθώς οι δρόμοι διαθέτουν ενσωματωμένη υποδομή ηλεκτρισμού και νερού."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Δώστε προσοχή στις τοποθεσίες των υπόγειων υδάτινων αποθεμάτων για να αποφύγετε τη ρύπανσή τους όταν τοποθετείτε βιομηχανικές ζώνες ή σταθμούς ηλεκτροπαραγωγής με καύσιμα."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Όλο το ενδοπαιχνιδικό κείμενο καθοδήγησης συγκεντρώνεται στον πίνακα Συμβούλου στην πάνω δεξιά γωνία της οθόνης, ώστε να μπορείτε να επιστρέψετε σε αυτό όποτε χρειαστεί."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Η αγορά νέων Τετραγώνων Χάρτη απαιτεί τόσο χρήματα όσο και αρκετές Άδειες Επέκτασης."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Η ρύθμιση Καθολικού Θέματος καθορίζει το προεπιλεγμένο στυλ κτιρίων και δρόμων. Μπορείτε να το αλλάξετε εντός παιχνιδιού ανά πάσα στιγμή, αν το επιθυμείτε."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Η παράλληλη λειτουργία στις επιλογές εργαλείου σας επιτρέπει να χτίζετε δύο σειρές δρόμων ή σιδηροτροχιών δίπλα-δίπλα."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Τα υπάρχοντα κτίρια Δημοτικών Υπηρεσιών και Εμβληματικά κτίρια μπορούν να μετακινηθούν σε νέα τοποθεσία ανοίγοντας τον πίνακα πληροφοριών του κτιρίου και επιλέγοντας Μετεγκατάσταση."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Τα ηλεκτρικά λεωφορεία είναι διαθέσιμα μέσω μιας αναβάθμισης του Αμαξοστασίου Λεωφορείων."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Αν θέλετε μια Δημοτική Υπηρεσία να λειτουργεί μόνο εντός συγκεκριμένης περιοχής, ανοίξτε τον πίνακα πληροφοριών του κτιρίου και επιλέξτε Περιοχές Λειτουργίας."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Προσέξτε όταν χτίζετε σταθμούς άντλησης νερού. Το μολυσμένο νερό θα αρρωστήσει τους πολίτες."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Ο αριθμός των λωρίδων στροφής σε μια διασταύρωση επηρεάζεται από τους τύπους δρόμων. Δοκιμάστε να χρησιμοποιήσετε ασύμμετρους δρόμους όπου χρειάζεστε περισσότερες λωρίδες στροφής.")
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
