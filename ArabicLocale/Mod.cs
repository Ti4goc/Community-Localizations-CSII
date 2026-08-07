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
using System.Text;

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
            log.Info("=== Arabic Locale Mod Loading ===");

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
            {
                var modDirectory = Path.GetDirectoryName(asset.path);

                if (!string.IsNullOrEmpty(modDirectory))
                {
                    TryAddVanillaSource(modDirectory);
                    _crowdinThumbnailUri =
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/ar.jpg";
                }
            }

            GameManager.instance.localizationManager.LoadAvailableLocales();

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

        private void TryAddVanillaSource(string modDir)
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

                GameManager.instance.localizationManager.AddSource(
                    "ar-SA",
                    new VanillaLocaleSource(allEntries, indexCounts));

                log.Info(
                    $"Added {allEntries.Count} entries, " +
                    $"{indexCounts.Count} indexed categories");

                TryRefreshLoadingHints();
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

                foreach (var kv in _entries)
                {
                    yield return new KeyValuePair<string, string>(kv.Key, FixBidi(kv.Value));
                }
            }

            public void Unload()
            {
            }

            private static readonly System.Text.RegularExpressions.Regex PlaceholderPattern =
                new System.Text.RegularExpressions.Regex(
                    "\\{[A-Za-z0-9_]+\\}",
                    System.Text.RegularExpressions.RegexOptions.Compiled);

            private static string FixBidi(string text)
            {
                if (string.IsNullOrEmpty(text)) return text;

                // Processa o texto linha a linha. Permite quebrar frases longas no JSON
                // usando \n sem destruir a lógica RTL e o alinhamento no COHTML.
                string[] lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                for (int i = 0; i < lines.Length; i++)
                {
                    lines[i] = FixBidiLine(lines[i]);
                }
                return string.Join("\n", lines);
            }

            private static string FixBidiLine(string text)
            {
                if (string.IsNullOrEmpty(text) || text.Length < 2) return text;

                var tokens = new List<string>();
                int lastEnd = 0;
                foreach (System.Text.RegularExpressions.Match m in PlaceholderPattern.Matches(text))
                {
                    if (m.Index > lastEnd) tokens.Add(text.Substring(lastEnd, m.Index - lastEnd));
                    tokens.Add(m.Value);
                    lastEnd = m.Index + m.Length;
                }
                if (lastEnd < text.Length) tokens.Add(text.Substring(lastEnd));

                var runs = new List<(bool isArabic, StringBuilder text)>();
                bool? currentIsArabic = null;

                foreach (var token in tokens)
                {
                    bool isPlaceholder = token.Length > 0 && token[0] == '{';
                    if (isPlaceholder)
                    {
                        if (currentIsArabic == null || currentIsArabic != false)
                        {
                            runs.Add((false, new StringBuilder()));
                            currentIsArabic = false;
                        }
                        runs[runs.Count - 1].text.Append(token);
                        continue;
                    }

                    foreach (char c in token)
                    {
                        bool? strongType = GetStrongDirection(c);

                        if (strongType.HasValue)
                        {
                            if (currentIsArabic == null || currentIsArabic != strongType)
                            {
                                runs.Add((strongType.Value, new StringBuilder()));
                                currentIsArabic = strongType;
                            }
                        }
                        else if (runs.Count == 0)
                        {
                            runs.Add((false, new StringBuilder()));
                            currentIsArabic = false;
                        }

                        runs[runs.Count - 1].text.Append(c);
                    }
                }

                // CORREÇÃO DA PONTUAÇÃO: Separa a pontuação neutra no fim da frase árabe
                // e cria um bloco separado. Ao inverter os runs, a pontuação vai para a esquerda!
                if (runs.Count > 0 && runs[runs.Count - 1].isArabic)
                {
                    var lastRunText = runs[runs.Count - 1].text.ToString();
                    int trailingNeutrals = 0;
                    for (int i = lastRunText.Length - 1; i >= 0; i--)
                    {
                        if (GetStrongDirection(lastRunText[i]) == null && !IsPlaceholderEnd(lastRunText, i)) trailingNeutrals++;
                        else break;
                    }

                    if (trailingNeutrals > 0)
                    {
                        string neutrals = lastRunText.Substring(lastRunText.Length - trailingNeutrals);
                        runs[runs.Count - 1].text.Length -= trailingNeutrals;
                        runs.Add((false, new StringBuilder(neutrals)));
                    }
                }

                bool hasArabic = false;
                foreach (var run in runs) if (run.isArabic) { hasArabic = true; break; }

                // Se a frase não tiver árabe, o jogo renderiza normalmente (ex: se o idioma reverter para inglês)
                if (!hasArabic) return text;

                runs.Reverse();

                var result = new StringBuilder();
                foreach (var run in runs) result.Append(run.text);

                return result.ToString();
            }

            private static bool IsPlaceholderEnd(string text, int index)
            {
                return text[index] == '}';
            }

            private static bool? GetStrongDirection(char c)
            {
                if ((c >= '؀' && c <= 'ۿ') || (c >= 'ݐ' && c <= 'ݿ')) return true;
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) return false;
                return null;
            }
        }
    }
}