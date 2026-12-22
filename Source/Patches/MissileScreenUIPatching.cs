using HarmonyLib;
using MissileScreen.UI;
using UnityEngine;
using UnityEngine.Rendering;



namespace MissileScreen.Patches
{
    public static class MissileScreenUIPatching
    {


        public static RenderTexture renderTexture;


        public static bool isPlaneCompatible;


        //// Patches \\\\

        
        public static class MissileScreenUIPatches
        {

            // Runs when the player enters the aircraft
            // All the UI related work from the mod is done in this patch
            [HarmonyPatch(typeof(Aircraft), "OnStartClient")]
            public class MissileScreenInit
            {

                static void Postfix(Aircraft __instance)
                {
                    Aircraft playerAircraft = GameUtils.GetAircraft();
                    if (__instance == null || playerAircraft == null || __instance != playerAircraft) return;

                    if (ProfileManager.currentProfile != null) ProfileManager.currentProfile.Destroy();
                    ProfileManager.currentProfile = null;
 
                    TacScreen screen = __instance.cockpit.GetComponentInChildren<TacScreen>();

                    if (!PluginConfig.hmdMissileScreen.Value && screen)
                    {
                        InitUI(__instance,screen.gameObject);
                    } else
                    { 
                        InitUI(__instance,SceneSingleton<FlightHud>.i.HMDCenter.gameObject,true);
                    }
                   


                }


            }



            

            [HarmonyPatch(typeof(Aircraft), "OnDestroy")]
            public class TacScreenDestroy
            {
                public static void Postfix(Aircraft __instance)
                {
                    if (__instance == SceneSingleton<CombatHUD>.i.aircraft) ProfileManager.currentProfile = null;
                }
            }
           
            
        }


        //---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

        //// Functions \\\\




        public static void Update()
        {
            if (isPlaneCompatible == false && ProfileManager.currentProfile == null) return;
           

            if (Input.GetKeyDown(PluginConfig.cycleUpKey.Value))
            {

                MissilePatching.CycleMissileViewUp();

            }

            if (Input.GetKeyDown(PluginConfig.cycleDownKey.Value))
            {
                MissilePatching.CycleMissileViewDown();
            }



            if (MissilePatching.missiles.Count > 0 && MissilePatching.currentMissileIndex < MissilePatching.missiles.Count) // If there are any active missiles
            {
                Missile currentMissile = MissilePatching.missiles[MissilePatching.currentMissileIndex];
               
                
                if (currentMissile)
                {

                    Camera missileCam = currentMissile.transform.GetComponentInChildren<Camera>(true);

   

                    if (missileCam)
                    {
                        int lockboxMinSize = ProfileManager.currentProfile.lockboxMinSize;




                        Vector3 screenCenter = new Vector3(ProfileManager.currentProfile.missilePanelSize.x / 2, ProfileManager.currentProfile.missilePanelSize.y / 2, 0);
                        ProfileManager.currentProfile.ToggleElements(true);
                        
                        Unit target = currentMissile.target;
                        Vector3 targetPosition;
                        Renderer targetRenderer;


                        if (target)
                        {
                            targetPosition = target.transform.position;
                            targetRenderer = target.gameObject.GetComponentInChildren<Renderer>();
                        }
                        else
                        {
                            var aimPoint = currentMissile.aimPoint;
                            targetPosition = aimPoint.ToLocalPosition();
                            targetRenderer = null;
                            if (ProfileManager.currentProfile.lockBox) ProfileManager.currentProfile.lockBox.SetActive(false);
                        }
                        
                        if (ProfileManager.currentProfile.lockBox)
                        {
                            // LockBox (Size)
                            
                            Vector2 minLockbox = new Vector2(lockboxMinSize, lockboxMinSize);
                            
                            Vector3 viewportTargetPosition = missileCam.WorldToScreenPoint(targetPosition);


                            Vector2 lockboxSize = minLockbox;
                            
                            RectTransform lockBoxRect = ProfileManager.currentProfile.lockBox.GetComponent<RectTransform>();
                            if (targetRenderer && PluginConfig.fixedLockBox.Value == false)
                            {
                                Bounds targetBounds = targetRenderer.bounds;

                                Vector3[] corners = new Vector3[8];

                                Vector3 min = targetBounds.min;
                                Vector3 max = targetBounds.max;

                                corners[0] = new Vector3(min.x, min.y, min.z);
                                corners[1] = new Vector3(max.x, min.y, min.z);
                                corners[2] = new Vector3(min.x, max.y, min.z);
                                corners[3] = new Vector3(max.x, max.y, min.z);

                                corners[4] = new Vector3(min.x, min.y, max.z);
                                corners[5] = new Vector3(max.x, min.y, max.z);
                                corners[6] = new Vector3(min.x, max.y, max.z);
                                corners[7] = new Vector3(max.x, max.y, max.z);

                                Vector3 minScreen = new Vector3(float.MaxValue, float.MaxValue, 0);
                                Vector3 maxScreen = new Vector3(float.MinValue, float.MinValue, 0);

                                foreach (Vector3 corner in corners)
                                {
                                    Vector3 screenPoint = missileCam.WorldToScreenPoint(corner);

                                    
                                    if (screenPoint.z < 0)
                                        continue;

                                    minScreen = Vector3.Min(minScreen, screenPoint);
                                    maxScreen = Vector3.Max(maxScreen, screenPoint);
                                }

                               
                                Vector3 size = maxScreen - minScreen;



                                lockBoxRect.sizeDelta = new Vector2(
                                   Mathf.Max(size.x, lockboxMinSize),
                                   Mathf.Max(size.y, lockboxMinSize)
                                );
                                lockboxSize = lockBoxRect.sizeDelta;

                            }
                            else if (lockBoxRect.sizeDelta != minLockbox)
                            {


                                lockBoxRect.sizeDelta = new Vector2(lockboxMinSize, lockboxMinSize);
                                lockboxSize = lockBoxRect.sizeDelta;
                            }

                            // Lockbox (Position)
           

                            if (viewportTargetPosition.z > 0 && viewportTargetPosition != Vector3.zero && target)
                            {
                                ProfileManager.currentProfile.lockBox.SetActive(true);
                                Vector3 targetUiPos = Vector3.Scale(viewportTargetPosition, new Vector3(1, 1, 0)) - screenCenter;

                                targetUiPos = GameUtils.ClampToScreen(targetUiPos, ProfileManager.currentProfile.missilePanelSize, lockboxSize);


                                ProfileManager.currentProfile.lockBox.transform.localPosition = targetUiPos;
                                
                            }
                            else
                            {
                                if (ProfileManager.currentProfile.lockBox) ProfileManager.currentProfile.lockBox.SetActive(false);
                            }
                        }


                        // Pitch Indicator
                        
                        ProfileManager.currentProfile.UpdatePitchIndicator(missileCam.transform);
                        ProfileManager.currentProfile.UpdateHeadingIndicator(missileCam.transform);


                        if (target)
                        {
                            Color targetTeamColor = Color.white;; 
                            
                            if (ProfileManager.currentProfile.missileTargetName != null)
                            {
                                if (target.NetworkHQ)
                                {
                                    targetTeamColor = target.NetworkHQ == GameUtils.GetPlayerTeam() ? GameAssets.i.HUDFriendly : GameAssets.i.HUDHostile;
                                }
                               
                           

                                ProfileManager.currentProfile.SetMissileTarget(target is Aircraft ? target.definition.unitName : target.unitName,targetTeamColor);

                            }
                            
                            float targetDistance = FastMath.Distance(targetPosition.ToGlobalPosition(), currentMissile.transform.GlobalPosition());

                            ProfileManager.currentProfile.SetMissileRange(targetDistance);

                            if (target.GetComponent<Rigidbody>())
                            {
                                ProfileManager.currentProfile.leadIcon?.SetActive(true);

                                Vector3 targetVelocity = target.rb.velocity;

                                Vector3 predictedPosition = targetPosition + targetVelocity * (targetDistance / currentMissile.rb.velocity.magnitude);

                                Vector3 leadUiPos = Vector3.Scale(missileCam.WorldToScreenPoint(predictedPosition) - screenCenter, new(1, 1, 0));



                                if (ProfileManager.currentProfile.leadIcon != null) leadUiPos = GameUtils.ClampToScreen(leadUiPos, ProfileManager.currentProfile.missilePanelSize, ProfileManager.currentProfile.leadIcon.GetGameObject().GetComponent<RectTransform>().sizeDelta / ProfileManager.currentProfile.leadIconThing);

                                ProfileManager.currentProfile.leadIcon?.GetGameObject().transform.localPosition = leadUiPos;
                            }
                            else
                            {

                                
                                ProfileManager.currentProfile.leadIcon?.SetActive(false);
                                
                            }
                        }
                        else
                        {
                           
                            
                            ProfileManager.currentProfile.SetMissileTarget("No Target");
                            ProfileManager.currentProfile.SetMissileRange();
                            ProfileManager.currentProfile.leadIcon?.SetActive(false);

                        }

                        currentMissile.UpdateRadarAlt();
                        
                        
                        ProfileManager.currentProfile.SetMissileIndex(MissilePatching.currentMissileIndex, MissilePatching.missiles.Count,false);
                        ProfileManager.currentProfile.SetMissileSpeed(currentMissile.speed);
                        ProfileManager.currentProfile.SetMissileToF(target,currentMissile);
                        ProfileManager.currentProfile.SetMissileAltitude(currentMissile.radarAlt);
            

                        // Velocity Vector

                       
                            Vector3 position = missileCam.transform.position + currentMissile.rb.velocity * 6;


                            Vector3 vector = Vector3.Scale(missileCam.WorldToScreenPoint(position), new Vector3(1f, 1f, 0f)) - screenCenter;
                            if (ProfileManager.currentProfile.velocityVector != null) vector = GameUtils.ClampToScreen(vector, ProfileManager.currentProfile.missilePanelSize, ProfileManager.currentProfile.velocityVector.GetGameObject().GetComponent<RectTransform>().sizeDelta / ProfileManager.currentProfile.velocityVectorThing);
                            ProfileManager.currentProfile.velocityVector?.GetGameObject().transform.localPosition = vector;

                        
                        
                        // Orientation Indicator

                        ProfileManager.currentProfile.orientationIndicator?.GetGameObject().transform.localRotation = Quaternion.Euler(0, 0, -missileCam.transform.parent.rotation.eulerAngles.z);

                        missileCam.transform.rotation = Quaternion.LookRotation(missileCam.transform.forward, Vector3.up);


                    }




                }
                else
                {
                    ProfileManager.currentProfile.ToggleElements(false);

                }

            }
            else
            {
                ProfileManager.currentProfile.ToggleElements(false);
            }
        }


        public static void InitUI(Unit aircraft, GameObject mainInstance,bool useDefault = false)
        {
            Plugin.logger.LogInfo($"Trying to initialize UI... ({aircraft.definition.name})");
           

            try
            {
                isPlaneCompatible = false;
                
               
                // Create Missile Screen UI 
                
                Plugin.logger.LogDebug(mainInstance.name);
                
                
                bool injectionSuccessful = ProfileManager.InjectProfileUI(useDefault ? "" : aircraft.definition.name, mainInstance,useDefault);

                if (!injectionSuccessful)
                {
                    return;
                }

                // Clear missile data on start up
                
                MissilePatching.DisableAllMissileCams(); 
                MissilePatching.currentMissileIndex = 0;
                MissilePatching.missiles.Clear();
                
                if (ProfileManager.currentProfile != null) ProfileManager.currentProfile.NoMissileDisplay();
                
                Plugin.logger.LogDebug(ProfileManager.currentProfile.screen);
                
                Plugin.logger.LogDebug("Loaded TacScreen");

            }
            catch (System.Exception error)
            {
                Plugin.logger.LogError($"Failed to inject UI ({aircraft.definition.name}): {error.Message}\n{error.StackTrace}");
            }
        }
        
    }
}