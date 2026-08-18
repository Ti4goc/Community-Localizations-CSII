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

namespace FinnishLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(FinnishLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "finnish-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/FinnishLocale/fi.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "fi-FI",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== FinnishLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/fi.jpg";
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
                    title: "Löysitkö käännösvirheen tai epäjohdonmukaisuuden, vai haluatko auttaa?",
                    text: "Klikkaa tästä auttaaksesi käännöksen parantamisessa Crowdinissa.",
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
                    "fi-FI",
                    "Vanilla",
                    "fi-FI.json");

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
                    log.Warn("Failed to deserialize Vanilla/fi-FI.json");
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
                    "fi-FI",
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
            "Ladataan..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Raitiotiet voidaan rakentaa suoraan olemassa olevien teiden päälle. Mitään ei tarvitse tehdä uudelleen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Jos tila loppuu kesken, katso voitko ostaa uuden karttaruudun!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Kun sijoitat kaupunkipalvelurakennusta, näet samantyyppisten olemassa olevien rakennusten palvelualueen."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Ulkopuoliset yhteydet ovat mitä tahansa maa-, meri- tai ilmareittejä ulos kaupungistasi. Ne hoitavat vientiä, tuontia ja matkailuliikennettä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Monia työkaluja voi käyttää eri tiloissa. Tarkista näytön vasemmasta alakulmasta vaihtoehdot."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Asuinvyöhykkeet toimivat parhaiten lähellä työpaikkoja."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Kaupalliset vyöhykkeet toimivat parhaiten lähellä mahdollisia asiakkaita."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Teollisuusvyöhykkeet toimivat parhaiten lähellä resursseja, mutta ne myös aiheuttavat saastumista."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Olemassa olevia vyöhykkeitä voi kaavoittaa uudelleen asettamalla uuden vyöhyketyypin vanhan päälle."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Uusien virstanpylväiden saavuttaminen avaa pääsyn uusiin kaupunkipalveluihin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Säätämällä veroja voit päättää, kuinka paljon asukkaat, yritykset ja teollisuus maksavat kaupungin budjettiin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Jokaisen kaupunkipalvelun budjettia voi säätää erikseen Kaupungin talous -näytöllä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Jokaisen työvuoron jälkeen kaupunkipalveluajoneuvot tarvitsevat hetken poissa toiminnasta tankkausta, huoltoa ja muuta varten. Jotkin päivitykset lyhentävät tätä aikaa."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Maantasan lisäksi tiet ja radat voidaan rakentaa myös koholla oleville alustoille sekä maan alle."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Puhdasta vettä voidaan pumpata sekä maanalaisista esiintymistä että joista ja järvistä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Tietonäkymät näyttävät tietoa kaupungista graafisten tasojen avulla. Ne auttavat sinua ymmärtämään, mitä tapahtuu ja missä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Kaavoitetuilla rakennuksilla on 5 kehitystasoa. Korkeamman tason rakennuksilla on suuremmat ylläpitokulut, mutta ne tuottavat myös vähemmän jätettä ja saastetta. Ne kuluttavat myös vähemmän vettä ja sähköä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Luonnonkatastrofit voivat iskeä kaupunkiin satunnaisesti. Varoitusjärjestelmät ja väestönsuojat voivat auttaa asukkaitasi silloin. Luonnonkatastrofit voidaan myös poistaa käytöstä asetusvalikosta."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Paikallinen teollisuus käyttää luonnonvaroja. Kun sinulla on aktiivista maataloutta, metsätaloutta, öljynporausta tai kaivostoimintaa, myös muuta niihin liittyvää teollisuutta ilmestyy."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Jokainen asukas, ajoneuvo ja rakennus voidaan valita yksitellen. Tämä avaa tietopaneelin, joka näyttää lisätietoja."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Kaupunkipalvelurakennusten kehittyneempiä muotoja voi avata Virstanpylväät-paneelista niiden omien kehityspuiden alta."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Pidä silmällä Chirperiä, sosiaalisen median syötettä. Asukkaasi kirjoittavat varmasti, kun asiat menevät hyvin. Tai huonosti."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Voit pysäyttää tai nopeuttaa ajan kulkua tarpeen mukaan. Säätimet ovat näytön vasemmassa alakulmassa."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Useimpia kaupunkipalvelurakennuksia voidaan päivittää edelleen rakentamisen jälkeen. Päivitykset parantavat rakennuksen toimintakapasiteettia tai tarjoavat lisätoimintoja."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Voit ottaa käyttöön politiikkoja muuttaaksesi, miten tietyt asiat kaupungissa toimivat. Koko kaupungin kattavat politiikat voidaan aktivoida Kaupungin tiedot -paneelista, ja kaupunginosakohtaiset politiikat yksittäisten kaupunginosien tietopaneeleista."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Sää ja liikenne kuluttavat teitä, mikä johtaa alhaisempiin ajonopeuksiin ja lisää onnettomuusriskiä. Teiden korjauksista huolehtii tienhoidon kaupunkipalvelu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Pääsy lääkintä-, poliisi- ja palontorjuntahelikoptereihin saadaan rakentamalla helikopterikenttä-päivitys asianomaisiin kaupunkipalvelurakennuksiin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Useimmat rakennukset tarvitsevat tieyhteyden, koska tiet sisältävät integroidun sähkö- ja vesi-infrastruktuurin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Kiinnitä huomiota pohjavesiesiintymien sijaintiin välttääksesi niiden saastumisen sijoittaessasi teollisuusvyöhykkeitä tai polttoainetta käyttäviä voimalaitoksia."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Kaikki pelin sisäiset ohjetekstit on koottu Neuvonantaja-paneeliin näyttösi oikeaan yläkulmaan, joten voit palata niihin tarvittaessa."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Uusien karttaruutujen ostaminen vaatii sekä rahaa että tarpeeksi laajennuslupia."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Yleisteema-asetuksesi määrittää rakennusten ja teiden oletustyylin. Voit aina muuttaa tätä pelin sisällä halutessasi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Rinnakkaistila työkaluasetuksissa mahdollistaa kahden tie- tai ratasarjan rakentamisen vierekkäin."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Olemassa olevia kaupunkipalvelu- ja tunnusrakennuksia voi siirtää uuteen paikkaan avaamalla rakennuksen tietopaneelin ja valitsemalla Siirrä."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Sähköbussit ovat saatavilla bussivarikon päivityksen kautta."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Jos haluat kaupunkipalvelun toimivan vain tietyssä kaupunginosassa, avaa rakennuksen tietopaneeli ja valitse Toiminta-alueet."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Kiinnitä huomiota vedenpumppuasemien rakentamiseen. Saastunut vesi sairastuttaa asukkaat."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Risteyksen kääntymiskaistojen määrään vaikuttavat tietyypit. Kokeile epäsymmetrisiä teitä, jos tarvitset enemmän kääntymiskaistoja.")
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
