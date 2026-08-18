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

namespace EuropeanPortugueseLocale
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(EuropeanPortugueseLocale)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        private const string CrowdinNotificationId =
            "european-portuguese-locale-crowdin-notification";

        private const string CrowdinUrl =
            "https://crowdin.com/project/community-localizations-csii";

        private static string _crowdinThumbnailUri =
            "assetdb://user/Mods/EuropeanPortugueseLocale/pt.jpg";

        private static bool _crowdinNotificationShown;

        public void OnLoad(UpdateSystem updateSystem)
        {
            // Register a tiny in-memory locale before doing any logging, asset
            // lookup, file I/O, JSON deserialization or reflection. This is the
            // earliest point available to a regular Paradox code mod.
            var localizationManager = GameManager.instance.localizationManager;
            localizationManager.AddSource(
                "pt-PT",
                BootstrapLocaleSource.Instance);
            localizationManager.LoadAvailableLocales();

            log.Info("=== European Portuguese Locale Mod Loading ===");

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
                        $"assetdb://user/Mods/{Path.GetFileName(modDirectory)}/pt.jpg";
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
                    title: "Problemas de tradução, incoerências, erros ou apenas queres ajudar?",
                    text: "Clica aqui para ajudar a melhorar a tradução no Crowdin.",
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
                    "pt-PT",
                    "Vanilla",
                    "pt-PT.json");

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
                    log.Warn("Failed to deserialize Vanilla/pt-PT.json");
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
                    "pt-PT",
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
        // subfolder under Localization/pt-PT/ with one or more JSON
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
                var localizationDir = Path.Combine(modDir, "Localization", "pt-PT");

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
                                "pt-PT",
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
            "A carregar..."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE",
            "38"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:0",
            "Podes construir trilhos de metro ligeiro diretamente nas estradas, sem precisares de refazer nada."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:1",
            "Se te falta espaço para construir, tenta adquirir uma nova área do mapa!"),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:2",
            "Ao colocares um edifício público, podes ver a área de cobertura dos serviços próximos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:3",
            "As ligações terrestres, marítimas e aéreas ligam a tua cidade ao mundo, facilitando exportações, importações e turismo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:4",
            "Muitas ferramentas têm modos de uso diferentes. Explora as opções no canto inferior esquerdo do ecrã."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:5",
            "As zonas residenciais prosperam quando próximas dos locais de trabalho, criando uma vida urbana mais vibrante."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:6",
            "As zonas comerciais funcionam melhor quando perto de potenciais clientes."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:7",
            "As zonas industriais operam melhor perto de recursos naturais, mas também geram poluição."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:8",
            "Podes substituir zonas existentes aplicando um novo tipo de zona por cima."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:9",
            "Atingir novas etapas desbloqueia novos serviços municipais, elevando a tua cidade para novos níveis."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:10",
            "Ajusta os impostos e define quanto os residentes, empresas e indústrias contribuem para o orçamento da cidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:11",
            "Gere o orçamento de cada serviço municipal individualmente no ecrã de Economia da Cidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:12",
            "Os veículos dos serviços municipais precisam de tempo para reabastecimento e manutenção após cada turno. Algumas melhorias podem reduzir esse tempo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:13",
            "As estradas e os trilhos podem ser construídos elevados ou subterrâneos, não se limitam ao nível do solo."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:14",
            "A água potável pode ser retirada de depósitos subterrâneos, rios e lagos."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:15",
            "Os painéis de informação oferecem dados valiosos sobre a cidade e ajudam-te a acompanhar o que se passa em cada zona."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:16",
            "Os edifícios zoneados têm 5 níveis de desenvolvimento. Níveis superiores têm custos de manutenção mais altos, mas produzem menos lixo e poluição, além de consumir menos água e eletricidade."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:17",
            "Os desastres naturais podem ocorrer aleatoriamente. Sistemas de alerta e abrigos de emergência são fundamentais para proteger os cidadãos. Podes desativar os desastres naturais no menu de definições."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:18",
            "Os recursos naturais são essenciais para a indústria local. Indústrias de agricultura, silvicultura, petróleo ou mineração atraem outras indústrias relacionadas."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:19",
            "Cada cidadão, veículo e edifício pode ser selecionado individualmente, abrindo um painel de informações com mais detalhes."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:20",
            "As versões avançadas dos edifícios de serviços municipais podem ser desbloqueadas no painel de Etapas, dentro dos seus ramos específicos de desenvolvimento."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:21",
            "Fica atento ao Chirper, a rede social da cidade. Os cidadãos partilham opiniões e preocupações, mantendo-te a par do que pensam."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:22",
            "Podes meter em pausa ou acelerar o tempo conforme necessário. Os controlos estão no canto inferior esquerdo do ecrã."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:23",
            "Muitos edifícios de serviços municipais podem ser melhorados após a construção. Atualizações aumentam a capacidade ou adicionam novas funcionalidades."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:24",
            "Aplica políticas para ajustar o funcionamento da cidade. Políticas gerais podem ser ativadas no painel de Informações da Cidade, enquanto políticas específicas podem ser aplicadas nos bairros."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:25",
            "O clima e o tráfego desgastam as estradas, diminuindo as velocidades de condução e aumentando o risco de acidentes. O serviço de manutenção da cidade cuida das reparações."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:26",
            "Para teres acesso a helicópteros médicos, da polícia e dos bombeiros, instala um heliporto nos respetivos edifícios de serviços."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:27",
            "A maioria dos edifícios precisa de uma ligação rodoviária, pois as estradas têm infraestruturas de eletricidade e água."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:28",
            "Tem atenção aos depósitos de água subterrâneos e evita poluí-los ao colocar zonas industriais ou centrais a combustível nas proximidades."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:29",
            "Todas as dicas de jogo estão no Painel de Conselhos no canto superior direito do ecrã, podes consultá-las sempre que precisares."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:30",
            "Comprar novas áreas do mapa exige dinheiro e licenças de expansão suficientes."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:31",
            "A configuração do Tema Global define o estilo padrão dos edifícios e estradas. Podes mudar isso durante o jogo, se quiseres."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:32",
            "O modo paralelo da ferramenta permite construir duas estradas ou trilhos lado a lado."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:33",
            "Podes mudar os edifícios de serviços municipais e os emblemáticos de lugar. Basta abrir o painel de informações e selecionar 'Reposicionar'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:34",
            "Os autocarros elétricos estão disponíveis após uma atualização do depósito de autocarros."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:35",
            "Para que um serviço municipal funcione apenas num bairro específico, abre o painel de informações do edifício e seleciona 'Bairros operativos'."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:36",
            "Tem cuidado ao construir estações de bombeamento de água. Água poluída pode deixar os cidadãos doentes."),

        new KeyValuePair<string, string>(
            "Loading.HINTMESSAGE:37",
            "O número de faixas de viragem numa interseção depende do tipo de estrada. Usa estradas assimétricas quando precisares de mais faixas de viragem.")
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
