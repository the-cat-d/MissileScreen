using MissileScreen.UI;
using System;
using System.Collections.Generic;
using System.Text;

namespace MissileScreen.UI_Profiles.AircraftProfiles
{
    internal class VTOLTrainer1 // VT-7 Vagrant
    {
        public static void Load()
        {
            ProfileManager.AddProfile(new Profile
            {

                replacePanelName = "frontProfile",


                missilePanelRectSize = new(500, 305),
                missilePanelRectPosition = new(0, -50),

                hideGameObjectNames = ["nozzleGauge"],

                
            }, nameof(VTOLTrainer1));
        }

    }
}
