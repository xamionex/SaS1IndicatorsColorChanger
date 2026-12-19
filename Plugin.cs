using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Timers;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.NET.Common;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace SaS1IndicatorsColorChanger
{
    [BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
    [BepInDependency("amione.SaS1ModOptions", BepInDependency.DependencyFlags.SoftDependency)]
    public class SaS1IndicatorsColorChanger : BasePlugin
    {
        internal static SaS1IndicatorsColorChanger Instance;

        internal static ConfigEntry<string> MainPlayerColor;
        internal static ConfigEntry<string> CoopPlayerColor;

        /// <summary>Marker color of the main player, also readable from other mods.</summary>
        public static Color MainPlayerMarkerColor { get; private set; } = new(255, 128, 102, 255);

        /// <summary>Marker color of the co-op player, also readable from other mods.</summary>
        public static Color CoopPlayerMarkerColor { get; private set; } = new(102, 128, 255, 255);

        /// <summary>
        ///     Raised after a marker color changed. It can run on a background thread when the config file was edited.
        /// </summary>
        public static event Action ColorsChanged;

        private static readonly Color DefaultMainPlayerColor = new(255, 128, 102, 255);
        private static readonly Color DefaultCoopPlayerColor = new(102, 128, 255, 255);

        private FileSystemWatcher _configWatcher;
        private Timer _debounceTimer;

        public override void Load()
        {
            Instance = this;

            MainPlayerColor = Config.Bind("Colors", "MainPlayerColor", "255,128,102,1",
                "Color used for the main player's coop marker and the glow on the enemy holding the main player's salt. Format R,G,B,A with R,G,B 0-255 and A 0-1.");
            CoopPlayerColor = Config.Bind("Colors", "CoopPlayerColor", "102,128,255,1",
                "Color used for the coop player's marker and the glow on the enemy holding the coop player's salt. Format R,G,B,A with R,G,B 0-255 and A 0-1.");
            Config.Remove(new ConfigDefinition("Colors", "HideInMenus"));

            MigrateLegacyColor(MainPlayerColor, "MainPlayerColor");
            MigrateLegacyColor(CoopPlayerColor, "CoopPlayerColor");
            RepairColor(MainPlayerColor, DefaultMainPlayerColor, "MainPlayerColor");
            RepairColor(CoopPlayerColor, DefaultCoopPlayerColor, "CoopPlayerColor");
            UpdateColorsFromConfig();

            MainPlayerColor.SettingChanged += OnColorSettingChanged;
            CoopPlayerColor.SettingChanged += OnColorSettingChanged;

            StartConfigWatcher();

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

        private static void OnColorSettingChanged(object sender, EventArgs e)
        {
            UpdateColorsFromConfig();
        }

        private static void UpdateColorsFromConfig()
        {
            var oldMain = MainPlayerMarkerColor;
            var oldCoop = CoopPlayerMarkerColor;
            MainPlayerMarkerColor = ParseColor(MainPlayerColor, MainPlayerMarkerColor, "MainPlayerColor");
            CoopPlayerMarkerColor = ParseColor(CoopPlayerColor, CoopPlayerMarkerColor, "CoopPlayerColor");
            if (oldMain != MainPlayerMarkerColor || oldCoop != CoopPlayerMarkerColor)
                ColorsChanged?.Invoke();
        }

        private static Color ParseColor(ConfigEntry<string> entry, Color previous, string label)
        {
            if (entry == null)
                return previous;

            if (TryParseColor(entry.Value, out var color))
                return color;

            Instance?.Log.LogWarning("Failed to parse " + label + " value '" + entry.Value +
                                    "'. Using the previous color.");
            return previous;
        }

        private static void MigrateLegacyColor(ConfigEntry<string> entry, string label)
        {
            var value = entry.Value;
            if (string.IsNullOrWhiteSpace(value) || TryParseColor(value, out _))
                return;

            if (!Enum.TryParse<IndicatorColor>(value, true, out var legacy))
                return;

            var rgb = IndicatorPalette.Get(legacy);
            var migrated = FormatColor(rgb.X * 255f, rgb.Y * 255f, rgb.Z * 255f, 0.5f);
            entry.Value = migrated;
            entry.ConfigFile.Save();
            Instance?.Log.LogInfo("Migrated " + label + " from " + value + " to " + migrated + ".");
        }

        private static void RepairColor(ConfigEntry<string> entry, Color fallback, string label)
        {
            if (entry == null || TryParseColor(entry.Value, out _))
                return;

            var original = entry.Value;
            var repaired = FormatColor(fallback.R, fallback.G, fallback.B, fallback.A / 255f);
            entry.Value = repaired;
            entry.ConfigFile.Save();
            Instance?.Log.LogWarning("Reset invalid " + label + " value '" + original + "' to " +
                                    repaired + ".");
        }

        private static bool TryParseColor(string text, out Color color)
        {
            color = default;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var parts = text.Split(',');
            if (parts.Length != 4)
                return false;

            if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var g) ||
                !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var b) ||
                !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var a))
                return false;

            if (r is < 0f or > 255f || g is < 0f or > 255f ||
                b is < 0f or > 255f || a is < 0f or > 1f)
                return false;

            color = new Color(r / 255f, g / 255f, b / 255f, a);
            return true;
        }

        private static string FormatColor(float r, float g, float b, float a)
        {
            r = ClampFloat(r, 0f, 255f);
            g = ClampFloat(g, 0f, 255f);
            b = ClampFloat(b, 0f, 255f);
            a = ClampFloat(a, 0f, 1f);

            return Math.Round(r, MidpointRounding.AwayFromZero)
                       .ToString("0", CultureInfo.InvariantCulture) + "," +
                   Math.Round(g, MidpointRounding.AwayFromZero)
                       .ToString("0", CultureInfo.InvariantCulture) + "," +
                   Math.Round(b, MidpointRounding.AwayFromZero)
                       .ToString("0", CultureInfo.InvariantCulture) + "," +
                   a.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static float ClampFloat(float value, float min, float max)
        {
            if (value < min)
                return min;
            return value > max ? max : value;
        }

        private void StartConfigWatcher()
        {
            var configDirectory = Path.GetDirectoryName(Config.ConfigFilePath);
            var configFileName = Path.GetFileName(Config.ConfigFilePath);
            if (string.IsNullOrEmpty(configDirectory) || string.IsNullOrEmpty(configFileName))
                return;

            _configWatcher = new FileSystemWatcher(configDirectory, configFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _configWatcher.Changed += OnConfigFileChanged;

            _debounceTimer = new Timer(1000.0) { AutoReset = false };
            _debounceTimer.Elapsed += OnConfigReload;
        }

        private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
        {
            if (_debounceTimer == null)
                return;

            _debounceTimer.Stop();
            _debounceTimer.Start();
        }

        private void OnConfigReload(object sender, ElapsedEventArgs e)
        {
            try
            {
                Config.Reload();
                UpdateColorsFromConfig();
                Log.LogInfo("Configuration reloaded.");
            }
            catch (Exception ex)
            {
                Log.LogError("Configuration reload failed: " + ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryRegisterModOptions()
        {
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(MainPlayerColor, "Indicators", "Colors", "Main Player Color", 1);
            SaS1ModOptions.SaS1ModOptions.RegisterConfig(CoopPlayerColor, "Indicators", "Colors", "Coop Player Color", 2);
        }

        public override bool Unload()
        {
            if (_configWatcher != null)
            {
                _configWatcher.Dispose();
                _configWatcher = null;
            }

            if (_debounceTimer != null)
            {
                _debounceTimer.Dispose();
                _debounceTimer = null;
            }

            HarmonyInstance.UnpatchSelf();
            return true;
        }
    }
}
