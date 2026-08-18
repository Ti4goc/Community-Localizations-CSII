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

namespace TurkishLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(TurkishLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "turkish-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/TurkishLocale/tr.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "tr-TR",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== TurkishLocale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/tr.jpg";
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
                    title: "Çeviri sorunları, tutarsızlıklar, hatalar mı var, yoksa sadece yardım etmek mi istiyorsunuz?",
                    text: "Crowdin'deki çeviriyi geliştirmeye yardımcı olmak için buraya tıklayın.",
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
                    "tr-TR",
                    "Vanilla",
                    "tr-TR.json");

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
                    log.Warn("Failed to deserialize Vanilla/tr-TR.json");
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
                    "tr-TR",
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
        // subfolder under Localization/tr-TR/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "tr-TR");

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
                                "tr-TR",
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
            "Yükleniyor..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Tramvay rayları doğrudan mevcut yolların üzerine inşa edilebilir. Hiçbir şeyi yeniden yapmaya gerek yok."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "İnşaat için yerin tükendiğini düşünüyorsan, yeni bir Harita Karosu satın alıp alamayacağına bak!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Bir Şehir Hizmeti binası yerleştirirken, aynı türdeki mevcut binaların hizmet kapsama alanı sana gösterilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Dış Bağlantılar, şehrinden çıkan her türlü kara, deniz veya hava rotasıdır. İhracat, ithalat ve turist trafiğini yönetirler."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Birçok araç farklı modlarda kullanılabilir. Seçenekler için ekranın sol alt kısmına bak."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Konut bölgeleri, iş yerlerine yakın olduğunda en iyi şekilde çalışır."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Ticari bölgeler, potansiyel müşterilere yakın olduğunda en iyi şekilde çalışır."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Endüstriyel bölgeler kaynaklara yakın olduğunda en iyi şekilde çalışır, ancak kirlilik de yaratır."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Mevcut bölgeler, eskisinin üzerine yeni bir bölge türü atanarak yeniden bölgelendirilebilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Yeni Kilometre Taşlarına ulaşmak, yeni Şehir Hizmetlerine erişim sağlar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Vergileri ayarlayarak, sakinlerin, şirketlerin ve endüstrilerin şehir bütçesine ne kadar katkıda bulunacağına karar verebilirsin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Her Şehir Hizmetinin bütçesi, Şehir Ekonomisi ekranında ayrı ayrı ayarlanabilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Her çalışma vardiyasından sonra, Şehir Hizmeti araçlarının yakıt ikmali, bakım vb. için bir süre görev dışı kalması gerekir. Bazı yükseltmeler bu süreyi kısaltır."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Zemin seviyesine ek olarak, yollar ve raylar yükseltilmiş platformlarda ve yer altında da inşa edilebilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Tatlı su, yer altı yataklarından olduğu kadar nehir ve göllerden de pompalanabilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Bilgi Görünümleri, şehir hakkındaki bilgileri görsel katmanlarla gösterir. Bunlar, neler olduğunu ve nerede olduğunu anlamana yardımcı olur."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Bölgelenmiş binaların 5 gelişim seviyesi vardır. Daha yüksek seviyeli binaların bakım maliyetleri daha fazladır, ancak daha az çöp ve kirlilik üretirler. Ayrıca daha az su ve elektrik tüketirler."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Doğal afetler şehre rastgele şekilde çarpabilir. Uyarı sistemleri ve acil durum sığınakları, bu gerçekleştiğinde vatandaşlarına yardımcı olabilir. Doğal Afetler, seçenekler menüsünden de devre dışı bırakılabilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Doğal kaynaklar yerel endüstri tarafından kullanılır. Aktif Tarım, Ormancılık, Petrol Sondajı veya Madencilik endüstrilerin olduğunda, diğer ilgili endüstriler de ortaya çıkar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Her vatandaş, araç ve bina ayrı ayrı seçilebilir. Bu, sana daha fazla bilgi gösteren bir bilgi paneli açar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Şehir Hizmeti binalarının gelişmiş biçimlerinin kilidi, Kilometre Taşı panelinde, kendi gelişim ağaçları altında açılabilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Sosyal medya akışı Chirper'ı takip et. Vatandaşların işler iyi giderken de kötü giderken de mutlaka bir şeyler yazar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Gerektiğinde zamanın akışını duraklatabilir veya hızlandırabilirsin. Kontroller ekranının sol alt köşesindedir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Çoğu Şehir Hizmeti binası, inşa edildikten sonra daha da yükseltilebilir. Yükseltmeler, binanın çalışma kapasitesini artırır veya ek işlevler sağlar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Şehirdeki belirli şeylerin nasıl işlediğini değiştirmek için Politikalar uygulayabilirsin. Şehir geneli politikalar Şehir Bilgisi panelinden, bölge politikaları ise her bölgenin kendi Bilgi Panelinden etkinleştirilebilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Hava koşulları ve trafik yollarda aşınmaya neden olur, bu da daha düşük sürüş hızlarına yol açar ve kazaları daha olası hale getirir. Yol onarımları, Yol Bakım şehir hizmeti tarafından yürütülür."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Tıbbi, Polis ve İtfaiye helikopterlerine erişim, ilgili Şehir Hizmeti binalarına Helikopter Pisti yükseltmesi inşa edilerek sağlanır."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Çoğu binanın bir yol bağlantısına ihtiyacı vardır, çünkü yollar entegre elektrik ve su altyapısıyla birlikte gelir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Endüstriyel bölgeler veya yakıt yakan enerji santralleri yerleştirirken yer altı suyu yataklarını kirletmemek için konumlarına dikkat et."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Tüm oyun içi rehberlik metinleri, ekranının sağ üst köşesindeki Danışman panelinde toplanır, böylece ihtiyaç duyduğunda onlara geri dönebilirsin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Yeni Harita Karoları satın almak hem para hem de yeterli Genişleme İzni gerektirir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Genel Tema ayarın, binaların ve yolların varsayılan stilini belirler. İstersen bunu oyun içinde her zaman değiştirebilirsin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Araç seçeneklerindeki paralel mod, birbirinin yanına iki yol veya ray seti inşa etmeni sağlar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Mevcut Şehir Hizmeti ve İkonik binalar, bina bilgi paneli açılıp Yeniden Konumlandır seçilerek yeni bir konuma taşınabilir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Elektrikli otobüsler bir Otobüs Garajı yükseltmesi aracılığıyla kullanılabilir hale gelir."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Bir Şehir Hizmetinin yalnızca belirli bir bölge içinde çalışmasını istiyorsan, bina bilgi panelini aç ve Çalışma Bölgelerini seç."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Su pompalama istasyonları inşa ederken dikkatli ol. Kirlenmiş su, vatandaşları hasta eder."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Bir kavşaktaki dönüş şeridi sayısı yol türlerinden etkilenir. Daha fazla dönüş şeridine ihtiyaç duyduğun yerlerde asimetrik yollar kullanmayı dene.")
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
