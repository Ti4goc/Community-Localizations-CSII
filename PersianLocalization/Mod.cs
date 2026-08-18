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

namespace PersianLocalization
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(PersianLocalization)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "persian-localization-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/PersianLocalization/ir.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "fa-IR",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== PersianLocalization Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/ir.jpg";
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
                    title: "آیا اشتباهی در ترجمه پیدا کرده‌اید یا می‌خواهید کمک کنید؟",
                    text: "برای کمک به بهبود ترجمه در Crowdin اینجا کلیک کنید.",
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
                    "fa-IR",
                    "Vanilla",
                    "fa-IR.json");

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
                    log.Warn("Failed to deserialize Vanilla/fa-IR.json");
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
                    "fa-IR",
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
            "در حال بارگذاری..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "مسیرهای تراموا را می توان مستقیماً در بالای جاده های موجود ساخت. نیازی به دوباره کاری نیست"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "اگر فضای کافی برای ساختن ندارید، ببینید آیا می‌توانید نقشه کاشی جدیدی بخرید یا خیر!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "هنگام قرار دادن یک ساختمان خدمات شهری، منطقه پوشش خدمات ساختمان های موجود از همان نوع به شما نشان داده می شود."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "بیرونی اتصالات هر مسیر زمینی، دریایی یا هوایی به خارج از شهر شما است. آنها صادرات، واردات و ترافیک توریستی را مدیریت می کنند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "بسیاری از ابزارها را می توان در حالت های مختلف استفاده کرد. پایین سمت چپ صفحه را برای گزینه ها بررسی کنید."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "مناطق مسکونی در نزدیکی محل کار بهترین عملکرد را دارند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "مناطق تجاری در نزدیکی مشتریان بالقوه بهترین عملکرد را دارند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "مناطق صنعتی به بهترین وجه در نزدیکی منابع کار می کنند، اما آلودگی نیز ایجاد می کنند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "مناطق موجود را می توان با اختصاص دادن یک نوع منطقه جدید در بالای منطقه قدیمی دوباره منطقه بندی کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "رسیدن به نقاط عطف جدید امکان دسترسی به خدمات جدید شهر را فراهم می کند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "با تعدیل مالیات، می توانید تصمیم بگیرید که ساکنان، شرکت ها و صنایع چقدر به بودجه شهر پرداخت می کنند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "بودجه هر سرویس شهری را می توان به صورت جداگانه در صفحه اقتصاد شهر تنظیم کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "پس از هر شیفت کاری، وسایل نقلیه سیتی سرویس باید مدتی را برای سوخت گیری، تعمیر و نگهداری و غیره صرف کنند. برخی ارتقاء این دوره را کوتاه می کند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "علاوه بر سطح زمین، جاده ها و مسیرها را می توان بر روی سکوهای مرتفع و همچنین زیرزمینی نیز ساخت."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "آب شیرین را می توان از ذخایر زیرزمینی و همچنین از رودخانه ها و دریاچه ها پمپ کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "ینفو ویِوس اطلاعات شهر را با پوشش های بصری نمایش می دهد. اینها به شما کمک می کند بفهمید چه اتفاقی می افتد و کجاست."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "ساختمان های منطقه بندی شده دارای 5 سطح توسعه هستند. ساختمان های سطح بالاتر هزینه های نگهداری را افزایش داده اند، اما زباله و آلودگی کمتری نیز تولید می کنند. همچنین آب و برق کمتری مصرف می کنند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "بلایای طبیعی ممکن است به طور تصادفی به شهر بیفتد. سیستم های هشدار دهنده و پناهگاه های اضطراری می توانند در صورت وقوع به شهروندان شما کمک کنند. بلایای طبیعی را نیز می توان از منوی گزینه ها غیرفعال کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "منابع طبیعی توسط صنایع محلی استفاده می شود. هنگامی که شما صنایع کشاورزی، جنگلداری، حفاری نفت یا معدن فعال دارید، سایر صنایع مرتبط نیز ظاهر می شوند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "هر شهروند، وسیله نقلیه و ساختمان را می توان به صورت جداگانه انتخاب کرد. با این کار یک پانل اطلاعاتی باز می شود که اطلاعات بیشتری را به شما نشان می دهد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "اشکال پیشرفته ساختمان های خدمات شهری را می توان در پانل میلِستونِ، در زیر درختان توسعه خاص آنها باز کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "مراقب چیرپِر، خوراک رسانه های اجتماعی باشید. شهروندان شما مطمئناً وقتی کارها خوب پیش می رود می نویسند. یا ضعیف."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "هر زمان لازم باشد می‌توانید زمان را متوقف کنید یا سرعت آن را افزایش دهید. کنترل‌ها در گوشهٔ پایینِ سمت چپ صفحه قرار دارند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "بیشتر ساختمان‌های خدمات شهری را می‌توان پس از ساخت بیشتر ارتقا داد. ارتقاء ظرفیت عملیاتی ساختمان را افزایش می دهد یا عملکردهای اضافی را ارائه می دهد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "می‌توانید سیاست‌هایی را برای تغییر نحوه عملکرد برخی چیزها در شهر وضع کنید. خط‌مشی‌های سراسر شهر را می‌توان در پانل اطلاعات شهر و خط‌مشی‌های منطقه را از پانل‌های اطلاعات مناطق جداگانه فعال کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "آب و هوا و ترافیک باعث سایش در جاده ها می شود که منجر به کاهش سرعت رانندگی و احتمال تصادفات می شود. تعمیرات جاده توسط خدمات شهری تعمیر و نگهداری جاده انجام می شود."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "دسترسی به هلیکوپترهای پزشکی، پلیس و آتش نشانی با ساخت ارتقاء هلی پد در ساختمان های مربوطه خدمات شهری امکان پذیر است."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "بیشتر ساختمان ها به اتصال جاده ای نیاز دارند، زیرا جاده ها دارای زیرساخت های یکپارچه برق و آب هستند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "هنگام قرار دادن مناطق صنعتی یا نیروگاه های سوخت سوز، به مکان های ذخیره آب زیرزمینی توجه کنید تا از آلودگی آنها جلوگیری شود."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "تمام متن‌های راهنمایی درون بازی در پنل ادویسور در گوشه سمت راست بالای صفحه جمع‌آوری می‌شوند، بنابراین می‌توانید در صورت لزوم به آنها بازگردید."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "خرید کاشی های نقشه جدید به پول و همچنین مجوزهای توسعه کافی نیاز دارد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "تنظیم تم جهانی شما سبک پیش‌فرض ساختمان‌ها و جاده‌ها را تعریف می‌کند. در صورت تمایل می توانید همیشه این را در بازی تغییر دهید."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "حالت موازی در گزینه های ابزار به شما امکان می دهد دو مجموعه جاده یا مسیر را در کنار یکدیگر بسازید."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "با باز کردن پانل اطلاعات ساختمان و انتخاب تغییر مکان، می‌توان ساختمان‌های موجود خدمات شهری و امضا را به مکان جدیدی منتقل کرد."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "اتوبوس های برقی از طریق ارتقاء انبار اتوبوس در دسترس هستند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "اگر می‌خواهید خدمات شهری فقط در یک منطقه خاص کار کند، پانل اطلاعات ساختمان را باز کنید و مناطق عملیاتی را انتخاب کنید."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "هنگام ساخت ایستگاه های پمپاژ آب توجه کنید. آب آلوده شهروندان را بیمار می کند."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "تعداد خطوط چرخش در یک تقاطع تحت تأثیر انواع جاده است. سعی کنید از جاده های نامتقارن در جایی که به خطوط چرخش بیشتری نیاز دارید استفاده کنید.")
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
