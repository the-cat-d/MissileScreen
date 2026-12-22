using MissileScreen.UI;

namespace MissileScreen.UI_Profiles.AircraftProfiles
{
    internal class Trainer // T/A-30 Compass
    {
        public static void Load()
        {
            ProfileManager.AddProfile(new Profile
            {

                replacePanelName = "frontProfile",
                hideGameObjectNames = ["EngPanel"],
                clearOldPanel = false,

                missilePanelRectSize = new(500, 305),
                missilePanelRectPosition = new(0, -50),
                fontSize = 45,
            }, nameof(Trainer));
        }

    }
}
