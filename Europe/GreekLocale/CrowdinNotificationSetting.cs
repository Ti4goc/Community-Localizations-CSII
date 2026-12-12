using Colossal.IO.AssetDatabase;
using Colossal.Localization;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using System.Collections.Generic;

namespace GreekLocale
{
    // Options page with a single switch that hides the "help translate on Crowdin" card.
    [FileLocation("ModsSettings/GreekLocale/GreekLocale")]
    public class CrowdinNotificationSetting : ModSetting
    {
        private static CrowdinNotificationSetting s_Instance;

        public static bool Disabled => s_Instance != null && s_Instance.DisableCrowdinNotification;

        public CrowdinNotificationSetting(IMod mod) : base(mod) { }

        [SettingsUISection("General", "Crowdin")]
        public bool DisableCrowdinNotification { get; set; }

        public override void SetDefaults() => DisableCrowdinNotification = false;

        public static void Register(IMod mod)
        {
            var setting = new CrowdinNotificationSetting(mod);
            var labels = new Dictionary<string, string>
            {
                { setting.GetSettingsLocaleID(), "GreekLocale" },
                { setting.GetOptionTabLocaleID("General"), "General" },
                { setting.GetOptionGroupLocaleID("Crowdin"), "Crowdin" },
                { setting.GetOptionLabelLocaleID(nameof(DisableCrowdinNotification)), "Disable Crowdin notification" },
                { setting.GetOptionDescLocaleID(nameof(DisableCrowdinNotification)), "Hides the card on the main menu that invites you to help improve this translation on Crowdin." },
            };
            // shortcut: labels are English in every language, translate them per locale if players ask.
            var manager = GameManager.instance.localizationManager;
            foreach (var localeId in manager.GetSupportedLocales())
                manager.AddSource(localeId, new MemorySource(labels));
            AssetDatabase.global.LoadSettings("GreekLocale", setting, new CrowdinNotificationSetting(mod));
            setting.RegisterInOptionsUI();
            s_Instance = setting;
        }
    }
}
