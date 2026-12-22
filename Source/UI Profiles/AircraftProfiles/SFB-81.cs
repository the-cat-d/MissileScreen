using MissileScreen.UI;
using UnityEngine;

namespace MissileScreen.UI_Profiles.AircraftProfiles
{
    internal class SFB // SFB-81 Darkreach
    {
        public static void Load()
        {
            ProfileManager.AddProfile(new Profile
            {

                replacePanelName = "SystemStatus",
                hideGameObjectNames = ["SystemStatus"],
                
                fontSize = 26,
                velocityVectorIconScale = 0.3f,
                lockboxMinSize = 20,
                lockboxCornerScale = 0.2f,

                missilePanelRectSize = new(230.85f, 150.35f),
                missilePanelRectPosition = new(404, 84),

                missilePanelRectRotation = Quaternion.Euler(0, 0, -90),

                
                velocityVectorThing = 1,
                leadIconThing = 1,
            }, nameof(SFB));
        }
    }
}
