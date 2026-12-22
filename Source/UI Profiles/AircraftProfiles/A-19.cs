using MissileScreen.UI;
using UnityEngine;


namespace MissileScreen.UI_Profiles.AircraftProfiles
{
    internal class CAS1 // A-19 Brawler
    {
        public static void Load()
        {
            ProfileManager.AddProfile(new Profile
            {

                replacePanelName = "frontProfile",
                clearOldPanel = false,

                missilePanelRectSize = new(500, 305),
                missilePanelRectPosition = new(0, -50),
                missilePanelRectRotation = Quaternion.identity
            }, "CAS1");
        }
    }
}
