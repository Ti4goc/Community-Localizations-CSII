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

namespace HindiLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(HindiLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "hindi-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/HindiLocale/in.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "hi-IN",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== HindiLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/in.jpg";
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
                    title: "क्या आपको ट्रांसलेशन में कोई गलती, गड़बड़ी मिली या आप इसमें मदद करना चाहेंगे?",
                    text: "क्राउडिन पर ट्रांसलेशन को बेहतर बनाने में मदद के लिए यहां क्लिक करें।",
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
                    "hi-IN",
                    "Vanilla",
                    "hi-IN.json");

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
                    log.Warn("Failed to deserialize Vanilla/hi-IN.json");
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
                    "hi-IN",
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
            "लोड हो रहा है..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "ट्राम पटरियाँ मौजूदा सड़कों के ऊपर सीधे बनाई जा सकती हैं। सब कुछ दोबारा बनाने की आवश्यकता नहीं है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "यदि निर्माण के लिए जगह कम पड़ रही है, तो देखें कि क्या आप नई मानचित्र टाइल खरीद सकते हैं!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "शहर सेवा भवन रखते समय उसी प्रकार के मौजूदा भवनों का सेवा कवरेज क्षेत्र दिखाया जाता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "बाहरी कनेक्शन आपके शहर से बाहर जाने वाले किसी भी भूमि, समुद्री या हवाई मार्ग को कहते हैं। ये निर्यात, आयात और पर्यटक यातायात संभालते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "कई टूल अलग-अलग मोड में उपयोग किए जा सकते हैं। विकल्पों के लिए स्क्रीन के नीचे बाएँ हिस्से को देखें।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "आवासीय ज़ोन कार्यस्थलों के पास सबसे अच्छा काम करते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "वाणिज्यिक ज़ोन संभावित ग्राहकों के पास सबसे अच्छा काम करते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "औद्योगिक ज़ोन संसाधनों के पास सबसे अच्छा काम करते हैं, लेकिन प्रदूषण भी पैदा करते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "मौजूदा ज़ोन को पुराने ज़ोन के ऊपर नया ज़ोन प्रकार लगाकर आसानी से दोबारा ज़ोन किया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "नए मील के पत्थर हासिल करने पर नई शहर सेवाएँ उपलब्ध होती हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "कर समायोजित करके आप तय कर सकते हैं कि निवासी, कंपनियाँ और उद्योग शहर के बजट में कितना योगदान दें।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "हर शहर सेवा का बजट शहर अर्थव्यवस्था स्क्रीन में अलग-अलग समायोजित किया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "हर कार्य पाली के बाद शहर सेवा वाहनों को ईंधन भरने, रखरखाव आदि के लिए कुछ समय सेवा से बाहर रहना पड़ता है। कुछ अपग्रेड इस अवधि को कम करते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "भूमि स्तर के अलावा सड़कें और पटरियाँ ऊँचे प्लेटफ़ॉर्म पर और भूमिगत भी बनाई जा सकती हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "मीठा पानी भूमिगत भंडारों के साथ-साथ नदियों और झीलों से भी पंप किया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "जानकारी दृश्य दृश्य ओवरले के माध्यम से शहर की जानकारी दिखाते हैं। इससे समझने में मदद मिलती है कि क्या हो रहा है और कहाँ।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "ज़ोन वाली इमारतों के 5 विकास स्तर होते हैं। उच्च स्तर की इमारतों का रखरखाव अधिक महँगा होता है, लेकिन वे कम कचरा और प्रदूषण पैदा करती हैं तथा कम पानी और बिजली उपयोग करती हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "प्राकृतिक आपदाएँ शहर पर अचानक आ सकती हैं। चेतावनी प्रणालियाँ और आपातकालीन आश्रय नागरिकों की मदद कर सकते हैं। प्राकृतिक आपदाओं को विकल्प मेनू से अक्षम भी किया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "प्राकृतिक संसाधनों का उपयोग स्थानीय उद्योग करते हैं। सक्रिय कृषि, वानिकी, तेल ड्रिलिंग या खनन उद्योग होने पर संबंधित अन्य उद्योग भी दिखाई देते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "हर नागरिक, वाहन और इमारत को अलग से चुना जा सकता है। इससे अधिक जानकारी वाला जानकारी पैनल खुलता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "उन्नत शहर सेवा भवनों को मील का पत्थर पैनल में उनके संबंधित विकास वृक्षों से अनलॉक किया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Chirper, सोशल मीडिया फीड पर नजर रखें। अपने नागरिकों को अच्छी तरह से लिखने के लिए सुनिश्चित कर रहे हैं। या खराब।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "आप आवश्यकता अनुसार समय को रोक या तेज़ कर सकते हैं। नियंत्रण स्क्रीन के नीचे बाएँ कोने में हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "अधिकांश शहर सेवा भवनों को निर्माण के बाद और अपग्रेड किया जा सकता है। अपग्रेड उनकी संचालन क्षमता बढ़ाते हैं या अतिरिक्त सुविधाएँ देते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "नीतियों के माध्यम से शहर की कुछ व्यवस्थाएँ बदली जा सकती हैं। पूरे शहर की नीतियाँ शहर जानकारी पैनल में और जिला नीतियाँ संबंधित जिले के जानकारी पैनल में सक्रिय की जा सकती हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "मौसम और यातायात सड़कों को घिसते हैं, जिससे गति कम होती है और दुर्घटना की संभावना बढ़ती है। सड़क मरम्मत सड़क रखरखाव शहर सेवा संभालती है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "मेडिकल, पुलिस और फायरफाइटिंग हेलीकॉप्टर तक पहुंच प्रासंगिक सिटी सर्विस इमारतों पर हेलीपैड उन्नयन के निर्माण द्वारा प्रदान की जाती है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "अधिकांश इमारतों को सड़क कनेक्शन चाहिए, क्योंकि सड़कों में बिजली और पानी की बुनियादी संरचना एकीकृत होती है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "औद्योगिक ज़ोन या ईंधन जलाने वाले बिजली संयंत्र रखते समय भूजल भंडारों का स्थान ध्यान में रखें ताकि वे प्रदूषित न हों।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "सभी इन-गेम मार्गदर्शन ग्रंथों को आपकी स्क्रीन के शीर्ष दाहिने कोने में सलाहकार पैनल में एकत्र किया जाता है, इसलिए आप उन्हें जब भी आवश्यक हो वापस आ सकते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "नई मानचित्र टाइलें खरीदने के लिए धन के साथ पर्याप्त विस्तार परमिट भी आवश्यक हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "आपका ग्लोबल थीम सेटिंग इमारतों और सड़कों की डिफ़ॉल्ट शैली को परिभाषित करता है। यदि आप चाहें तो हमेशा इस गेम को बदल सकते हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "टूल विकल्पों का समानांतर मोड आपको दो सड़कें या पटरियाँ एक-दूसरे के बगल में बनाने देता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "मौजूदा शहर सेवा और विशिष्ट इमारतों को जानकारी पैनल खोलकर और स्थान बदलें चुनकर नई जगह ले जाया जा सकता है।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "इलेक्ट्रिक बसें बस डिपो अपग्रेड के माध्यम से उपलब्ध होती हैं।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "यदि आप चाहते हैं कि कोई शहर सेवा केवल एक निश्चित जिले के भीतर काम करे, तो भवन का जानकारी पैनल खोलें और संचालन जिले चुनें।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "जल पंपिंग स्टेशन बनाते समय सावधान रहें। प्रदूषित पानी नागरिकों को बीमार कर देगा।"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "चौराहे पर मुड़ने वाली लेनों की संख्या सड़क के प्रकार से प्रभावित होती है। जहाँ अधिक मुड़ने वाली लेन चाहिए वहाँ असममित सड़कें आज़माएँ।")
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
