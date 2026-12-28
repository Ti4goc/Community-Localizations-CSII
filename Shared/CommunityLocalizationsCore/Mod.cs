using Colossal.Logging;

using Game;
using Game.Modding;

namespace CommunityLocalizationsCore
{
    public class Mod : IMod
    {
        public static ILog log = LogManager
            .GetLogger($"{nameof(CommunityLocalizationsCore)}.{nameof(Mod)}")
            .SetShowsErrorsInUI(false);

        public void OnLoad(UpdateSystem updateSystem)
        {
            updateSystem.UpdateAt<FixedTextUISystem>(SystemUpdatePhase.UIUpdate);
            log.Info("Mod loaded successfully");
        }

        public void OnDispose()
        {
        }
    }
}
