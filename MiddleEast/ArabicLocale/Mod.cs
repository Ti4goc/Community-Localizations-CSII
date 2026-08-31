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

namespace ArabicLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(ArabicLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "arabic-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/ArabicLocale/ar.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "ar-SA",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== ArabicLocale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/ar.jpg";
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
                    title: "تريد المساعدة في تحسين الترجمة؟",
                    text: "انقر هنا للمساعدة في تحسين الترجمة على Crowdin.",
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
                    "ar-SA",
                    "Vanilla",
                    "ar-SA.json");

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
                    log.Warn("Failed to deserialize Vanilla/ar-SA.json");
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
                    "ar-SA",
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
        // subfolder under Localization/ar-SA/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "ar-SA");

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
                                "ar-SA",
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
            "جارٍ التحميل..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "يمكن بناء سكك الترام مباشرة فوق الطرق الموجودة.\nلا حاجة لإعادة بناء أي شيء."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "تحقق مما إذا كان بإمكانك شراء قطعة خريطة جديدة!\nإذا كانت المساحة المتاحة للبناء تنفد،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "يتم عرض نطاق تغطية الخدمة للمباني الموجودة من النوع نفسه.\nعند وضع مبنى خدمة بلدية،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "الروابط الخارجية هي أي مسارات برية أو بحرية أو جوية تربط مدينتك بالخارج.\nتتولى هذه الروابط حركة التصدير والاستيراد والسياحة."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "يمكن استخدام العديد من الأدوات بأوضاع مختلفة.\nتحقق من أسفل يسار الشاشة للاطلاع على الخيارات."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "تعمل المناطق السكنية بشكل أفضل بالقرب من أماكن العمل."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "تعمل المناطق التجارية بشكل أفضل بالقرب من الزبائن المحتملين."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "لكنها تسبب أيضًا تلوثًا.\nتعمل المناطق الصناعية بشكل أفضل بالقرب من الموارد،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "عن طريق تعيين نوع منطقة جديد فوق القديم.\nيمكن إعادة تقسيم المناطق الموجودة ببساطة"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "الوصول إلى معالم جديدة يتيح الوصول إلى خدمات بلدية جديدة."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "مساهمة السكان والشركات والصناعات في ميزانية المدينة.\nمن خلال تعديل الضرائب، يمكنك تحديد مقدار"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "من شاشة اقتصاد المدينة.\nيمكن تعديل ميزانية كل خدمة بلدية على حدة"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "بعض الوقت خارج الخدمة للتزود بالوقود والصيانة وما إلى ذلك.\nبعد كل وردية عمل، تحتاج مركبات الخدمة البلدية إلى قضاء\nتعمل بعض الترقيات على تقصير هذه المدة."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "أيضًا على منصات مرتفعة وكذلك تحت الأرض.\nبالإضافة إلى مستوى الأرض، يمكن بناء الطرق والسكك"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "وكذلك من الأنهار والبحيرات.\nيمكن ضخ المياه العذبة من الرواسب الجوفية"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "تعرض طبقات المعلومات بيانات عن المدينة عبر تراكبات بصرية.\nتساعدك هذه على فهم ما يحدث وأين."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "تمتلك المباني المقسمة إلى مناطق خمسة مستويات تطوير.\nالمباني الأعلى مستوى لها تكاليف صيانة أكبر، لكنها تنتج نفايات وتلوثًا أقل.\nكما تستهلك ماءً الكهرباء أقل."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "قد تضرب الكوارث الطبيعية المدينة بشكل عشوائي.\nيمكن لأنظمة الإنذار وملاجئ الطوارئ مساعدة سكانك عند حدوث ذلك.\nيمكن أيضًا تعطيل الكوارث الطبيعية من قائمة الخيارات."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "تُستخدم الموارد الطبيعية من قبل الصناعة المحلية.\nتظهر أيضًا صناعات أخرى ذات صلة.\nعندما تكون لديك صناعات زراعية أو حراجية أو استخراج نفط أو تعدين نشطة،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "يمكن تحديد كل مواطن ومركبة ومبنى على حدة.\nيفتح هذا لوحة معلومات تعرض لك المزيد من التفاصيل."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "في لوحة المعالم، ضمن أشجار التطوير الخاصة بها.\nيمكن فتح الأشكال المتقدمة لمباني الخدمات البلدية"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "راقب تشيربر، خلاصة التواصل الاجتماعي.\nأو بشكل سيئ. سيكتب سكانك بالتأكيد عندما تسير الأمور على ما يرام."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "يمكنك إيقاف تدفق الزمن مؤقتًا أو تسريعه عند الحاجة.\nأدوات التحكم موجودة في الزاوية السفلية اليسرى من شاشتك."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "يمكن ترقية معظم مباني الخدمة البلدية أكثر بعد بنائها.\nتعزز الترقيات القدرة التشغيلية للمبنى أو توفر وظائف إضافية."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "يمكنك سن سياسات لتغيير كيفية عمل أشياء معينة في المدينة.\nوسياسات المناطق من لوحات معلومات كل منطقة على حدة.\nيمكن تفعيل السياسات على مستوى المدينة من لوحة معلومات المدينة،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "مما يؤدي إلى انخفاض سرعات القيادة ويزيد من احتمالية الحوادث.\nيسبب الطقس وحركة المرور تآكلًا في الطرق،\nتتولى خدمة صيانة الطرق البلدية إصلاح الطرق."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "من خلال بناء ترقية مهبط المروحيات على مباني الخدمات ذات الصلة.\nيُمنح الوصول إلى مروحيات الطوارئ الطبية والشرطة والإطفاء"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "لأن الطرق مزودة ببنية تحتية متكاملة للكهرباء والمياه.\nتحتاج معظم المباني إلى اتصال بالطريق،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "عند وضع مناطق صناعية أو محطات طاقة تعمل بحرق الوقود.\nانتبه لمواقع رواسب المياه الجوفية لتجنب تلويثها"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "في الزاوية العلوية اليمنى من شاشتك، حتى تتمكن من العودة إليها متى شئت.\nتُجمع كل نصوص الإرشاد داخل اللعبة في لوحة المستشار"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "يتطلب شراء قطعة خريطة جديدة كلًا من المال وتصاريح توسع كافية."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "يحدد إعداد الطابع العام النمط الافتراضي للمباني والطرق.\nيمكنك دائمًا تغيير هذا داخل اللعبة إذا أردت."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "بناء مجموعتين من الطرق أو السكك بجانب بعضهما.\nيتيح لك الوضع المتوازي في خيارات الأداة"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "إلى موقع جديد عن طريق فتح لوحة معلومات المبنى واختيار نقل.\nيمكن نقل مباني الخدمة البلدية والمباني المميزة الموجودة"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "تتوفر الحافلات الكهربائية من خلال ترقية مستودع الحافلات."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "افتح لوحة معلومات المبنى واختر مناطق التشغيل.\nإذا أردت أن تعمل خدمة بلدية داخل منطقة معينة فقط،"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "انتبه عند بناء محطات ضخ المياه.\nالمياه الملوثة تُمرض السكان."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "يتأثر عدد مسارات انعطاف في التقاطع بأنواع الطرق.\nجرّب استخدام الطرق غير المتماثلة حيث تحتاج إلى مسارات انعطاف أكثر.")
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
