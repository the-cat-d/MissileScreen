using MissileScreen.UI;

namespace MissileScreen.UI_Profiles.AircraftProfiles
{
    internal class COIN // cricket
    {
        public static void Load()
        {
            ProfileManager.AddProfile(new Profile
            {

                replacePanelName = "StatusPanel",
                hideGameObjectNames = ["StatusPanel"],
                clearOldPanel = false,

                lockboxMinSize = 36,
                fontSize = 24,

                // missilePanelRectSize = new(160, 220),
                // missilePanelRectPosition = new(407, 25.5f),
                velocityVectorIconScale = 0.3f,



            }, "CI-22");
        }

    }
}
