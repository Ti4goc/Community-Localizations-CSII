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

namespace IndonesianLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(IndonesianLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "indonesian-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/IndonesianLocale/id.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "id-ID",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== IndonesianLocale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(
                        localizationManager,
                        modDirectory);

                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/id.jpg";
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
                    title: "Masalah terjemahan, inkonsistensi, kesalahan, atau hanya ingin membantu?",
                    text: "Klik di sini untuk membantu meningkatkan terjemahan di Crowdin.",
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
                    "id-ID",
                    "Vanilla",
                    "id-ID.json");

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
                    log.Warn("Failed to deserialize Vanilla/id-ID.json");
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
                    "id-ID",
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
            "Memuat…"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Rel trem dapat dibangun langsung di atas jalan yang ada tanpa perlu membangunnya ulang."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Jika ruang pembangunan hampir habis, pertimbangkan untuk membeli Petak Peta baru!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Saat menempatkan bangunan Layanan Kota, area jangkauan bangunan sejenis yang sudah ada akan ditampilkan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "Koneksi Luar adalah rute darat, laut, atau udara yang keluar dari kota. Koneksi ini menangani ekspor, impor, dan wisatawan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Banyak alat memiliki beberapa mode. Lihat opsi di kiri bawah layar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "Zona permukiman bekerja paling baik di dekat tempat kerja."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "Zona komersial bekerja paling baik di dekat calon pelanggan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "Zona industri bekerja paling baik di dekat sumber daya, tetapi juga menghasilkan polusi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Zona yang ada dapat diubah dengan menempatkan jenis zona baru di atas zona lama."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Mencapai Tonggak baru akan membuka Layanan Kota baru."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Dengan menyesuaikan pajak, Anda menentukan kontribusi warga, perusahaan, dan industri pada anggaran kota."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Anggaran setiap Layanan Kota dapat disesuaikan secara terpisah di layar Ekonomi Kota."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Setelah setiap giliran kerja, kendaraan Layanan Kota memerlukan waktu untuk mengisi bahan bakar dan menjalani pemeliharaan. Beberapa peningkatan mempersingkat waktu ini."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "Selain di permukaan, jalan dan rel dapat dibangun di atas struktur layang maupun di bawah tanah."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "Air bersih dapat dipompa dari cadangan bawah tanah, sungai, dan danau."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Tampilan Informasi menunjukkan data kota melalui hamparan visual agar Anda memahami apa yang terjadi dan lokasinya."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Bangunan zona memiliki 5 tingkat perkembangan. Tingkat yang lebih tinggi memerlukan biaya pemeliharaan lebih besar, tetapi menghasilkan lebih sedikit sampah dan polusi serta memakai lebih sedikit air dan listrik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Bencana alam dapat melanda kota secara acak. Sistem peringatan dan tempat perlindungan darurat dapat membantu warga. Bencana Alam juga dapat dinonaktifkan dari menu opsi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Sumber daya alam digunakan oleh industri lokal. Industri terkait lain akan muncul saat pertanian, kehutanan, pengeboran minyak, atau pertambangan aktif."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Setiap warga, kendaraan, dan bangunan dapat dipilih untuk membuka panel informasi lebih lanjut."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "Bangunan Layanan Kota tingkat lanjut dapat dibuka dari pohon perkembangan masing-masing di panel Tonggak."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Perhatikan Chirper. Warga akan menulis saat keadaan berjalan baik maupun buruk."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Anda dapat menjeda atau mempercepat waktu kapan saja melalui kontrol di kiri bawah layar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Sebagian besar bangunan Layanan Kota dapat ditingkatkan untuk menambah kapasitas atau fungsi."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Kebijakan dapat mengubah cara kerja kota. Kebijakan seluruh kota tersedia di panel Informasi Kota, sedangkan kebijakan distrik berada di panel distrik."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "Cuaca dan lalu lintas menyebabkan jalan aus, menurunkan kecepatan dan meningkatkan risiko kecelakaan. Perbaikan ditangani Layanan Pemeliharaan Jalan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Helikopter medis, polisi, dan pemadam tersedia setelah membangun peningkatan Helipad pada bangunan layanan terkait."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "Sebagian besar bangunan memerlukan koneksi jalan karena jalan memiliki infrastruktur listrik dan air terpadu."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Perhatikan lokasi cadangan air tanah agar tidak tercemar oleh zona industri atau pembangkit listrik berbahan bakar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Semua panduan permainan dikumpulkan di panel Penasihat di kanan atas layar."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Membeli Petak Peta baru memerlukan uang dan Izin Ekspansi yang cukup."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "Tema Global menentukan gaya bawaan bangunan dan jalan, dan dapat diubah dalam permainan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "Mode paralel memungkinkan pembangunan dua jalan atau rel berdampingan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Bangunan Layanan Kota dan Bangunan Khas dapat dipindahkan melalui panel informasi bangunan dengan memilih Pindahkan."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Bus listrik tersedia melalui peningkatan Depo Bus."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Agar Layanan Kota hanya bekerja dalam distrik tertentu, buka panel informasi bangunan dan pilih Distrik Operasional."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Hati-hati saat membangun stasiun pompa air. Air tercemar membuat warga sakit."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "Jumlah lajur belok di persimpangan dipengaruhi jenis jalan. Gunakan jalan asimetris jika memerlukan lebih banyak lajur belok.")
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
