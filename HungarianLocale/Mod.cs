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

namespace HungarianLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(HungarianLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "hungarian-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/HungarianLocale/hu.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "hu-HU",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== HungarianLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/hu.jpg";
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
                    title: "Fordítási problémák, következetlenségek, hibák, vagy csak segíteni szeretnél?",
                    text: "Kattints ide, hogy segíts javítani a fordítást a Crowdinon.",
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
                    "hu-HU",
                    "Vanilla",
                    "hu-HU.json");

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
                    log.Warn("Failed to deserialize Vanilla/hu-HU.json");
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
                    "hu-HU",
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
            "Betöltés..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "A villamossínek közvetlenül a meglévő utakra is megépíthetők. Nem kell mindent újrakezdened."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Ha elfogy az építésre használható hely, nézd meg, vásárolhatsz-e új térképcsempét!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Városi szolgáltatóépület elhelyezésekor láthatod az azonos típusú meglévő épületek szolgáltatási lefedettségét."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "A külső kapcsolatok a városból kivezető szárazföldi, tengeri és légi útvonalak. Ezek bonyolítják az exportot, az importot és a turistaforgalmat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Számos eszköz többféle módban használható. A lehetőségeket a képernyő bal alsó sarkában találod."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "A lakóövezetek a munkahelyek közelében működnek a leghatékonyabban."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "A kereskedelmi övezetek a lehetséges vásárlók közelében működnek a leghatékonyabban."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Az ipari övezetek az erőforrások közelében működnek a leghatékonyabban, de szennyezést is okoznak."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "A meglévő övezetek egyszerűen átminősíthetők egy új övezettípus kijelölésével a régi helyén."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Az új mérföldkövek elérésével új városi szolgáltatások válnak elérhetővé."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Az adók módosításával meghatározhatod, hogy a lakosok, vállalatok és iparágak mennyivel járuljanak hozzá a város költségvetéséhez."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Az egyes városi szolgáltatások költségvetése külön-külön módosítható a Városi gazdaság képernyőn."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Minden műszak után a városi szolgáltatások járműveinek egy ideig üzemen kívül kell maradniuk tankolás, karbantartás és egyéb feladatok miatt. Bizonyos fejlesztések lerövidítik ezt az időt."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Az utak és sínek a felszínen kívül magasított pályán és a föld alatt is megépíthetők."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Édesvíz föld alatti vízkészletekből, valamint folyókból és tavakból is szivattyúzható."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Az információs nézetek vizuális rétegek segítségével jelenítenek meg adatokat a városról. Segítségükkel könnyebben megértheted, hogy mi és hol történik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Az övezetekben épülő épületeknek 5 fejlettségi szintjük van. A magasabb szintű épületek fenntartása drágább, ugyanakkor kevesebb hulladékot és szennyezést termelnek, valamint kevesebb vizet és villamos energiát fogyasztanak."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Természeti katasztrófák véletlenszerűen sújthatják a várost. A riasztórendszerek és óvóhelyek segíthetnek a polgároknak. A természeti katasztrófák a beállítások között ki is kapcsolhatók."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "A természeti erőforrásokat a helyi ipar használja fel. Ha aktív mezőgazdasági, erdészeti, olajkitermelő vagy bányászati iparágaid vannak, más kapcsolódó iparágak is megjelennek."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Minden polgár, jármű és épület külön kijelölhető. Ezzel megnyílik egy további információkat tartalmazó adatpanel."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "A városi szolgáltatóépületek fejlettebb változatai a Mérföldkövek panel megfelelő fejlesztési fáin oldhatók fel."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Tartsd szemmel a Chirpert, a közösségi hírfolyamot. A polgárok biztosan írni fognak, amikor jól mennek a dolgok. Vagy amikor nem."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Az idő múlását bármikor szüneteltetheted vagy felgyorsíthatod. A vezérlőgombokat a képernyő bal alsó sarkában találod."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "A legtöbb városi szolgáltatóépület az elkészülte után tovább fejleszthető. A fejlesztések növelhetik az épület kapacitását, vagy további funkciókat adhatnak hozzá."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Rendeletekkel módosíthatod a város bizonyos működési szabályait. A városi szintű rendeletek a Városi információk panelen, a kerületi rendeletek pedig az egyes kerületek adatpaneljén aktiválhatók."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Az időjárás és a forgalom elhasználja az utakat, ami csökkenti a haladási sebességet és növeli a balesetek valószínűségét. Az utak javításáról az útkarbantartási szolgálat gondoskodik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Orvosi, rendőrségi és tűzoltó helikopterek használatához helikopter-leszállóhely fejlesztést kell építeni a megfelelő városi szolgáltatóépületeknél."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "A legtöbb épületnek közúti kapcsolatra van szüksége, mivel az utak beépített villamosenergia- és vízhálózattal rendelkeznek."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Ipari övezetek és tüzelőanyagot égető erőművek elhelyezésekor ügyelj a felszín alatti vízkészletekre, nehogy beszennyezd őket."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "A játék összes útmutató szövege megtalálható a képernyő jobb felső sarkában lévő Tanácsadó panelen, így később bármikor visszatérhetsz hozzájuk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Új térképcsempék vásárlásához pénzre és elegendő terjeszkedési engedélyre is szükség van."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "A globális téma határozza meg az épületek és utak alapértelmezett stílusát. Ezt játék közben bármikor megváltoztathatod."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Az eszközbeállítások párhuzamos módjával két egymás melletti út- vagy sínpályát építhetsz."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "A meglévő városi szolgáltatóépületek és jellegzetes épületek áthelyezhetők az adatpaneljük megnyitásával és az Áthelyezés lehetőség kiválasztásával."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Az elektromos buszok a buszgarázs megfelelő fejlesztésével válnak elérhetővé."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Ha azt szeretnéd, hogy egy városi szolgáltatás csak egy bizonyos kerületben működjön, nyisd meg az épület adatpaneljét, és válaszd a Működési kerületek lehetőséget."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Vízkivételi állomások építésekor ügyelj a víz minőségére. A szennyezett víz megbetegíti a polgárokat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "A kereszteződések kanyarodósávjainak számát az úttípusok határozzák meg. Használj aszimmetrikus utakat ott, ahol több kanyarodósávra van szükség.")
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
