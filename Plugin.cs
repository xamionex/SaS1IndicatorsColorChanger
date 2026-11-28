using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;

namespace SaS1IndicatorsColorChanger
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1IndicatorsColorChanger : BasePlugin
    {
        internal static SaS1IndicatorsColorChanger Instance;

        internal static ConfigEntry<IndicatorColor> MainPlayerColor;
        internal static ConfigEntry<IndicatorColor> CoopPlayerColor;
        internal static ConfigEntry<bool> HideInMenus;

        public override void Load()
        {
            Instance = this;

            MainPlayerColor = Config.Bind("Colors", "MainPlayerColor", IndicatorColor.White,
                "Color used for the main player's coop marker and the glow on the enemy holding the main player's salt.");
            CoopPlayerColor = Config.Bind("Colors", "CoopPlayerColor", IndicatorColor.White,
                "Color used for the coop player's marker and the glow on the enemy holding the coop player's salt.");
            HideInMenus = Config.Bind("Colors", "HideInMenus", false,
                "Hide the salt owner marker while the inventory or pause menu is open.");

            var modOptionsType = Type.GetType("SaS1ModOptions.SaS1ModOptions, amione.SaS1ModOptions");
            if (modOptionsType != null)
            {
                TryRegisterModOptions();
                Log.LogInfo("Registered configs with SaS1ModOptions.");
            }
            else
            {
                Log.LogInfo("SaS1ModOptions not present, config file only.");
            }

            HarmonyInstance.PatchAll();
            Log.LogInfo(PluginInfo.PluginName + " v" + PluginInfo.PluginVersion + " loaded.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterModOptions()
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(MainPlayerColor, "Indicators", "Colors", "Main Player Color", 1);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(CoopPlayerColor, "Indicators", "Colors", "Coop Player Color", 2);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(HideInMenus, "Indicators", "Colors", "Hide In Menus", 3);
        }

        public override bool Unload()
        {
            HarmonyInstance.UnpatchSelf();
            return true;
        }
    }
}
