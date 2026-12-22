using MissileScreen.Patches;
using MissileScreen.Source;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;


namespace MissileScreen.UI
{
    internal class ProfileManager
    {
        public static Profile currentProfile;
        private static readonly Profile _defaultProfile = new Profile();
       

        private static readonly Dictionary<string,Profile> _loadedProfiles = new Dictionary<string,Profile>(StringComparer.Ordinal);

        public static void AddProfile(Profile profile,string aircraftName)
        {
  
            if (profile == null)
            {
                Plugin.logger.LogError($"Aircraft Profile is null!");
            }
            else
            {
                _loadedProfiles[aircraftName] = profile;
                Plugin.logger.LogDebug($"Profile For \"{aircraftName}\" Added");
            }
        }

        public static void LoadProfiles()
        {

            List<MethodInfo> profiles = typeof(ProfileManager).Assembly.GetTypes().Where(val => val.Namespace == "MissileScreen.UI_Profiles.AircraftProfiles").Select(method => method.GetMethod("Load")).ToList();


            for (int i = 0; i < profiles.Count; i++)
            {
               try 
               { 
                    profiles[i].Invoke(null, null);
               }
               catch
               {
                   // ignored
               }
            }
        }

        private static Profile GetProfileFromName(string name)
        {

            if (_loadedProfiles.TryGetValue(name,out Profile profile))
            {
                Plugin.logger.LogDebug($"Found \"{name}\" Profile, Loading...");
                return profile;
            } else
            {
                Plugin.logger.LogWarning($"Couldn't find Profile \"{name}\". Referring to Default Profile");
                return _defaultProfile;
                
            }
        }

        public static bool InjectProfileUI(string aircraftName, GameObject mainInterface,bool backup = false)
        {
            
  
            Profile profile = GetProfileFromName(aircraftName);

            //// Validation Checks \\\\

            if (profile == null )
            {
                Plugin.logger.LogError($"Couldn't find Profile \"{aircraftName}\" ");
               
                return false; // If the default profile is somehow not returned, then exit
            }


            

            profile.weaponPanel = GameUtils.FindChildRecursive(mainInterface.transform,profile.replacePanelName);

            if (profile.weaponPanel == null && (!PluginConfig.hmdMissileScreen.Value | !backup) )
            { 
                Plugin.logger.LogError($"Couldn't find Panel \"{aircraftName}\" ");
                if (PluginConfig.useHMDAsBackup.Value) MissileScreenUIPatching.InitUI(SceneSingleton<FlightHud>.i.aircraft,SceneSingleton<FlightHud>.i.HMDCenter.gameObject,true);
                return false; // If the plane doesn't have the panel, then exit

            }


            Transform foundPanelHUD = SceneSingleton<FlightHud>.i.HMDCenter.transform.Find("missilePanel"); 
            
            if (foundPanelHUD)
            {
                Object.Destroy(foundPanelHUD.gameObject);
            }
            
            MissileScreenUIPatching.isPlaneCompatible = true;



            //// Missile Panel Creation \\\\

            // Missile Panel GameObject

            if (!PluginConfig.hmdMissileScreen.Value && !backup)
            {
                // TacScreen Panel Creation
                
                profile.missilePanel = UnityEngine.Object.Instantiate(profile.weaponPanel, profile.weaponPanel.transform.parent);
                profile.missilePanel.name = "missilePanel";
                
                // Clear Missile Panel Children

                foreach (Transform child in profile.missilePanel)
                {
                    Object.Destroy(child.gameObject); 
                }
                
                // Clear Missile Panel Components (besides RectTransform and CanvasRenderer)


                foreach (Component component in profile.missilePanel.GetComponents<Component>())
                {
                    if (component is not RectTransform && component is not CanvasRenderer && component is not Image) {
                        Object.Destroy(component);
                    }
                }

                // Clearing of the old panel that was instantiated from (if the profile is set to do so)

                if (profile.clearOldPanel)
                {
                    profile.weaponPanel.gameObject.SetActive(true);
                }
                
                // Getting hideGameObject (if the profile is set to do so)
            
                if (profile.hideGameObjectNames.Count > 0)
                {
                    for (int i = 0; i < profile.hideGameObjectNames.Count; i++)
                    {
                        Transform hideGameObject = GameUtils.FindChildRecursive(mainInterface.transform, profile.hideGameObjectNames[i]);
                        if (hideGameObject != null)
                        {
                            profile.hideGameObjects.Add(hideGameObject.gameObject);
                        
                        }
                    }
                
                }
                
            }
            else
            {
                // HMD Panel Creation
                
                GameObject newPanel = new GameObject("missilePanel",typeof(RectTransform));
                newPanel.transform.SetParent(mainInterface.transform);  
                newPanel.transform.localPosition = Vector3.zero;
                newPanel.transform.localRotation = Quaternion.identity;
                newPanel.transform.localScale = Vector3.one * PluginConfig.hmdMissileScreenScale.Value;
                
                newPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(430,250);
                newPanel.GetComponent<RectTransform>().anchoredPosition = PluginConfig.hmdMissileScreenPosition.Value;
                
                
                profile.missilePanel = newPanel.transform;
            }

            //// Panel Configuration \\\\
            // These will just use the values it had before if the profile values are unassigned

            // Missile Panel Size
            profile.missilePanel.GetComponent<RectTransform>().sizeDelta = profile.missilePanelRectSize != Vector2.zero ? profile.missilePanelRectSize : profile.missilePanel.GetComponent<RectTransform>().sizeDelta;

            // Missile Panel Position
            profile.missilePanel.GetComponent<RectTransform>().anchoredPosition = profile.missilePanelRectPosition != Profile._positionDefault ? profile.missilePanelRectPosition : profile.missilePanel.GetComponent<RectTransform>().anchoredPosition;

            // Missile Panel Rotation
            profile.missilePanel.localRotation = profile.missilePanelRectRotation != Profile._rotationDefault ? profile.missilePanelRectRotation : profile.missilePanel.localRotation;
            
            
            //Hierarchy - currently unused, keeping it just in case if I need it
            profile.missilePanel.SetSiblingIndex(profile.hierarchyOrder != -1 ? profile.hierarchyOrder : profile.missilePanel.GetSiblingIndex());

            profile.missilePanelSize = profile.missilePanel.GetComponent<RectTransform>().sizeDelta;

            //// Panel Creation \\\\

            
            // Screen

            MissileScreenUIPatching.renderTexture = new((int)profile.missilePanelSize.x, (int)profile.missilePanelSize.y, 16, RenderTextureFormat.ARGB32);

            profile.screen = new("missileScreen")
            {
                transform =
                {
                    parent = profile.missilePanel,
                    localPosition = Vector3.zero,
                    localRotation = Quaternion.Euler(0, 0, 0),
                    localScale = new Vector3(1, 1, 0),
                },
            };
            profile.screen.SetActive(false);

            RectTransform screenRect = profile.screen.AddComponent<RectTransform>();
            screenRect.anchorMin = Vector2.zero;
            screenRect.anchorMax = Vector2.one;
            screenRect.sizeDelta = Vector2.zero;


            profile.screenImage = profile.screen.AddComponent<RawImage>();
            profile.screenImage.texture = MissileScreenUIPatching.renderTexture;
            profile.screenImage.color = new(1, 1, 1, (PluginConfig.hmdMissileScreen.Value | backup) ? PluginConfig.hmdMissileScreenTransparency.Value : 1);

            // Icons \\

            // Flight Path

            profile.velocityVector = new(
                newName: "FlightPath",
                uiParent: profile.missilePanel.transform,
                sprite: PluginSprites.attackSprite,
                imageColor: PluginConfig.velocityVectorColor.Value,
                imageScale: new(profile.velocityVectorIconScale, profile.velocityVectorIconScale),
                createOutline: true,
                outlineColor: PluginConfig.velocityVectorOutlineColor.Value,
                outlineThickness: new(PluginConfig.velocityVectorOutlineThickness.Value, PluginConfig.velocityVectorOutlineThickness.Value),
                hide: PluginConfig.hideVelocityVector.Value,
                useTransparency: backup | PluginConfig.hmdMissileScreen.Value
            );
            




            // Orientation Indicator

            if (!PluginConfig.hideOrientationIndicator.Value)
            {
                profile.orientationIndicator = new(
                    newName: "orientationIndicator",
                    uiParent: profile.velocityVector.GetGameObject().transform,
                    sprite: PluginSprites.orientationSprite,
                    imageColor: PluginConfig.orientationIndicatorColor.Value,
                    imageScale: new Vector3(3, 1, 0),
                    createOutline: true,
                    outlineColor: PluginConfig.orientationIndicatorOutlineColor.Value,
                    outlineThickness: new(PluginConfig.orientationIndicatorOutlineThickness.Value, PluginConfig.orientationIndicatorOutlineThickness.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                    );
            }
          


            // Lead Icon

            if (!PluginConfig.hideLeadIndicator.Value)
            {
                profile.leadIcon = new(
                    newName:"leadIcon",
                    uiParent:profile.missilePanel.transform,
                    sprite:PluginSprites.leadSprite,
                    imageColor:PluginConfig.leadIconColor.Value,
                    imageScale:new(profile.leadIconScale, profile.leadIconScale),
                    createOutline:true,
                    outlineColor:PluginConfig.leadIconOutlineColor.Value,
                    outlineThickness:new(PluginConfig.leadIconOutlineThickness.Value, PluginConfig.leadIconOutlineThickness.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                    );
            }


            // Lockbox

            

            if (!PluginConfig.hideLockbox.Value)
            {
                profile.lockBox = new GameObject("lockBox", typeof(RectTransform), typeof(Outline))
                {
                    transform =
                    {
                        parent = profile.missilePanel.transform,
                        localPosition = Vector3.zero,
                        localRotation = Quaternion.Euler(0, 0, 0),
                        localScale = new Vector3(profile.leadIconScale, profile.leadIconScale, 0),
                    },
                };
                profile.lockBox.GetComponent<RectTransform>().sizeDelta = new(profile.lockboxMinSize, profile.lockboxMinSize);

                
                CreateLockBoxCorner(profile.lockBox.transform, new(profile.lockboxCornerScale, profile.lockboxCornerScale, 0), new(0, 1), new(0, 1),profile,backup);
                CreateLockBoxCorner(profile.lockBox.transform, new(-profile.lockboxCornerScale, profile.lockboxCornerScale, 0), new(1, 1), new(0, 1),profile,backup);

                CreateLockBoxCorner(profile.lockBox.transform, new(-profile.lockboxCornerScale, -profile.lockboxCornerScale, 0), new(1, 0), new(0, 1),profile,backup);
                CreateLockBoxCorner(profile.lockBox.transform, new(profile.lockboxCornerScale, -profile.lockboxCornerScale, 0), new(0, 0), new(0, 1),profile,backup);

            }
            
            // Pitch Indicator

      
            
            if (!PluginConfig.hidePitchIndicator.Value)
            {
                GameObject pitchIndicator = new GameObject("PitchIndicator")
                {
                    transform =
                    {
                        localScale = Vector3.one,
                        localEulerAngles =  Vector3.zero,
                        localPosition =  Vector3.zero,
                    }
                };
                profile.pitchIndicator = pitchIndicator.AddComponent<RectTransform>();
                
                pitchIndicator.transform.SetParent(profile.missilePanel,false);
                profile.pitchIndicator.sizeDelta = new(30, (profile.missilePanelSize.y / PluginConfig.cameraFOV.Value) * profile.missilePanelSize.y);

                if (PluginConfig.simplePitchIndicator.Value)
                {
                    // Pitch Label
                    profile.pitchLabel = new(
                        newName: "pitchLabel",
                        uiParent: profile.velocityVector.GetRectTransform(),
                        text: "0°",PluginConfig.pitchIndicatorColor.Value,
                        fontSize: Mathf.RoundToInt((profile.fontSize * 1.5f) * PluginConfig.globalFontScale.Value),
                        outlineThickness: PluginConfig.pitchIndicatorOutlineThickness.Value,
                        outlineColor: PluginConfig.pitchIndicatorOutlineColor.Value,
                        useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                        );
                    profile.pitchLabel.SetAnchorPivot(new(0.5f,1.4f),new(0.5f,1.4f),new(0.5f,1));
                }
                else
                {
                    // Pitch ladder
                    
                    for (int i = 0; i < 180 / profile.pitchDegreeIncrement ; i++)
                    {
                        int degree = (i * profile.pitchDegreeIncrement) ;
                        int signedDegree = degree - 90;
               
                        if (signedDegree != 0 && PluginConfig.onlyShowHorizon.Value) continue;                    

                   
                        
                        UIDraw.UIRung pitchLadderRung = new (
                            degree: signedDegree,
                            newName: signedDegree.ToString(),
                            uiParent: profile.pitchIndicator,
                            text: $"{signedDegree}°",
                            textColor: PluginConfig.pitchIndicatorColor.Value,
                            fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                            outlineThickness: PluginConfig.pitchIndicatorOutlineThickness.Value,
                            outlineColor: PluginConfig.pitchIndicatorOutlineColor.Value,
                            useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                            );
                        pitchLadderRung.SetAnchorPivot(new (0.5f,0.5f),new (0.5f,0.5f),new (0.5f,0.5f));


                        if (signedDegree == 0)
                        {
                            pitchLadderRung.SetText("");
                            pitchLadderRung.GetGameObject().AddComponent<Image>().color = PluginConfig.pitchIndicatorColor.Value.WithAlpha((PluginConfig.hmdMissileScreen.Value | backup) ? PluginConfig.hmdMissileScreenTransparency.Value : 1);
                            pitchLadderRung.GetRectTransform().sizeDelta = new(40 * PluginConfig.horizonLineWidthScale.Value, 3);
                        }
                    
                        profile.pitchRungs.Add(pitchLadderRung);
                    }
                }

                profile.useSimplePitchIndicator = PluginConfig.simplePitchIndicator.Value;
            }
            
            
            // Heading Indicator

            if (!PluginConfig.hideHeadingIndicator.Value)
            {
                GameObject headingIndicator = new GameObject("headingIndicator")
                {
                    transform =
                    {
                        localScale = Vector3.one,
                        localEulerAngles =  Vector3.zero,
                        localPosition =  Vector3.zero,
                    }
                };
                profile.headingIndicator = headingIndicator.AddComponent<RectTransform>();
                
                
                headingIndicator.transform.SetParent(profile.missilePanel,false);
                headingIndicator.AddComponent<Image>();
                headingIndicator.AddComponent<Mask>().showMaskGraphic = false;
                
                profile.headingIndicator.sizeDelta = new(200,40);
                profile.headingIndicator.anchorMin = new Vector2(0.5f, 0.11f);
                profile.headingIndicator.anchorMax = new Vector2(0.5f, 0.11f);

                if (PluginConfig.simpleHeadingIndicator.Value)
                {
                    // Heading Label
                    profile.headingLabel = new(
                        newName:"headingLabel",
                        uiParent: profile.missilePanel.transform,
                        text:"0°",
                        textColor: PluginConfig.headingIndicatorColor.Value,
                        fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                        outlineThickness: PluginConfig.headingIndicatorOutlineThickness.Value,
                        outlineColor: PluginConfig.headingIndicatorOutlineColor.Value,
                        useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                        );
                    
                        profile.headingLabel.SetAnchorPivot(new Vector2(0.5f, 0.11f),new Vector2(0.5f, 0.11f),new Vector2(0.5f, 0.5f));
                    
                }
                else
                {
                    // Heading Tape
                    for (int degree = 0; degree < 360; degree += profile.yawDegreeIncrement)
                    {
                        UIDraw.UIRung rung = new (
                            degree: degree,
                            newName: degree.ToString(),
                            uiParent: headingIndicator.transform,
                            text: $"{degree / 10}°",
                            textColor: PluginConfig.headingIndicatorColor.Value,
                            fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                            outlineThickness: PluginConfig.headingIndicatorOutlineThickness.Value,
                            outlineColor: PluginConfig.headingIndicatorOutlineColor.Value,
                            useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                            );
                        profile.headingRungs.Add(rung);
                    }
                }


                profile.useSimpleHeadingIndicator = PluginConfig.simpleHeadingIndicator.Value;
            }
            
            // Labels \\
            
            // Missile Name 

            if (!PluginConfig.hideMissileName.Value)
            {
                profile.missileName = new(

                    newName: "missileName",
                    position: new(5, -5),
                    uiParent: profile.missilePanel,
                    text: "No Missile",
                    fontSize: Mathf.RoundToInt(profile.fontSize * PluginConfig.globalFontScale.Value),
                    textColor: PluginConfig.missileNameColor.Value,
                    alignElement: false,
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value

                    );


                profile.missileName.SetAnchorPivot(
                    new(0, 1),
                    new(0, 1),
                    new(0, 1)
                    );

            } else
            {
                UIDraw.lastElement = null;
            }




            // Missile Index

           if (!PluginConfig.hideMissileIndex.Value)
           {
               profile.missileIndex = new(

                   newName:"missileIndex", 
                   position:new(5,-5),
                   uiParent:profile.missilePanel,
                   text:"0/0",
                   fontSize:Mathf.RoundToInt((profile.fontSize / 1.3f) * PluginConfig.globalFontScale.Value), 
                   textColor:Color.white,
                   useTransparency: backup | PluginConfig.hmdMissileScreen.Value
                   
                   );
            
               profile.missileIndex.SetAnchorPivot(
                   new(0, 1),
                   new(0, 1),
                   new(0, 1)
                   );

           } else
           {
               UIDraw.lastElement = null;
           }


           // Missile Target 
            
            if (!PluginConfig.hideTargetName.Value)
            {
                profile.missileTargetName = new(

                    newName: "missileTargetName",
                    position: new(-5, -5),
                    uiParent: profile.missilePanel,
                    text: "No Target",
                    fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                    textColor: Color.white,
                    alignElement: false,
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value

                    );

                
                
                profile.missileTargetName.SetAnchorPivot(
                    new(1, 1),
                    new(1, 1),
                    new(1, 1)
                    );
            }
            else
            {
                UIDraw.lastElement = null;
            }
            
          
            // Missile Speed
            
            if (!PluginConfig.hideMissileSpeed.Value)
            {
                profile.missileSpeed = new(

                    newName: "missileSpeed",
                    position: new(-5, -5),
                    uiParent: profile.missilePanel,
                    text: "SPD ---",
                    fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value
               
                    );
                
                profile.missileSpeed.SetAnchorPivot(
                    new(1, 1),
                    new(1, 1),
                    new(1, 1)
                    );
            } 
            
            // Missile ToF
            
            if (!PluginConfig.hideMissileToF.Value)
            {
                profile.missileToF = new(

                    newName: "missileToF",
                    position: new(-5, -5),
                    uiParent: profile.missilePanel,
                    text: "ToF ---",
                    fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value
               
                    );
                
                profile.missileToF.SetAnchorPivot(
                    new(1, 1),
                    new(1, 1),
                    new(1, 1)
                    );
            } 

            
            // Missile Altitude

            if (!PluginConfig.hideMissileAltitude.Value)
            {
                profile.missileAltitude = new(

                    newName: "missileAltitude",
                    position: new(-5, -5),
                    uiParent: profile.missilePanel,
                    text: "ALT ---",
                    fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value

                    );

                profile.missileAltitude.SetAnchorPivot(
                    new(1, 1),
                    new(1, 1),
                    new(1, 1)
                    );
            } 



            // Missile Range

            if (!PluginConfig.hideMissileRange.Value)
            {

                profile.missileRange = new(

                    newName: "missileRange",
                    position: new(-5, -5),
                    uiParent: profile.missilePanel,
                    text: "RNG ---",
                    fontSize: Mathf.RoundToInt((profile.fontSize / 1.5f) * PluginConfig.globalFontScale.Value),
                    useTransparency: backup | PluginConfig.hmdMissileScreen.Value

                    );

                profile.missileRange.SetAnchorPivot(
                    new(1, 1),
                    new(1, 1),
                    new(1, 1)
                    );
            }
    
            
            // Adding Mask 
            Image img = profile.missilePanel.gameObject.GetComponent<Image>();
            if (!img)
            {
                img = profile.missilePanel.gameObject.AddComponent<Image>();
            }
            

            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0,0,Color.white);
            texture.Apply();

            img.sprite = Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(0.5f,0.5f),1f);
            
            profile.missilePanel.gameObject.AddComponent<Mask>().showMaskGraphic = false;


            
            currentProfile = profile;
            Plugin.logger.LogInfo(currentProfile);

            return true;
        }
       
        
    


        private static void CreateLockBoxCorner(Transform parent, Vector3 Scale, Vector2 anchor, Vector2 pivot, Profile profile,bool backup)
        {
            GameObject lockCorner = new()
            {
                name = "lockBoxCorner",
                transform =
                {
                    parent = parent,
                    localPosition = Vector3.zero,
                    localRotation = Quaternion.Euler(0, 0, 0),
                    localScale = Scale,
                },
            };

            Image lockboxImage =  lockCorner.AddComponent<Image>();
            lockboxImage.sprite = PluginSprites.lockCornerSprite;
            lockboxImage.color = PluginConfig.lockBoxColor.Value.WithAlpha((PluginConfig.hmdMissileScreen.Value | backup) ? PluginConfig.hmdMissileScreenTransparency.Value : 1);
            RectTransform cornerTLRect = lockCorner.GetComponent<RectTransform>();
            cornerTLRect.anchorMin = anchor;
            cornerTLRect.anchorMax = anchor;
            cornerTLRect.pivot = pivot;
            Outline lockCornerOutline = lockCorner.AddComponent<Outline>();
            lockCornerOutline.effectColor = PluginConfig.lockBoxOutlineColor.Value;
            lockCornerOutline.effectDistance = new(PluginConfig.lockBoxOutlineThickness.Value, PluginConfig.lockBoxOutlineThickness.Value);
            
            profile.lockboxCorners.Add(lockboxImage);
        }

    }
}
