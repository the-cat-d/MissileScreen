using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using MissileScreen.Patches;
using MissileScreen.UI;
using System;
using UnityEngine;

namespace MissileScreen
{
    

    public static class PluginInfo
    {
        
        public const string PLUGIN_GUID = "MissileScreen";
        public const string PLUGIN_NAME = "Missile Screen";
        public const string PLUGIN_VERSION = "2.0.0";
    }


    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource logger;
        private Harmony _harmony;

        private void Awake()
        {

            // Plugin startup logic
            
            logger = base.Logger;
            logger.LogInfo($"{PluginInfo.PLUGIN_GUID} is loading...");

            logger.LogInfo("Patching Harmony...");

            _harmony = new Harmony(PluginInfo.PLUGIN_GUID);
            _harmony.PatchAll();


            logger.LogInfo($"Harmony Patched!");


            // Sprite Loading
            PluginSprites.LoadSprites();
            
           
            // Config Initialization

            PluginConfig.BindConfig(Config);
            

            // Profile Loading

            ProfileManager.LoadProfiles();


            logger.LogInfo($"{PluginInfo.PLUGIN_GUID} Loaded");
        }

        private const float _errorFrequency = 3;
        private static int _errCount;
        private static float _timeSinceErr = 0;
        
        private void Update()
        {
            if (!SceneSingleton<CombatHUD>.i) return;
            Aircraft aircraft = SceneSingleton<CombatHUD>.i.aircraft;
            if (!aircraft) return;
            
            try
            {

                MissileScreenUIPatching.Update();
                        
                _timeSinceErr = 0;
                _errCount = 0;

            } catch (Exception error)
            {
                _errCount += 1;
                _timeSinceErr -= Time.deltaTime;

                if (_timeSinceErr <= 0)
                {

                    string finalErrCount = _errCount > 1 ? "x" + _errCount : "";

                    logger.LogError($"Missile Screen Update Failure {finalErrCount} ({aircraft.definition.name}): {error.Message}{error.StackTrace}");
                            

                    _timeSinceErr = _errorFrequency;
                }

            }

        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf(); // why am i doing this
        }
    }
}
