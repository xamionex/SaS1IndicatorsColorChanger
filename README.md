# SaS1IndicatorsColorChanger

Note: AI was used for writing some of the code in this mod

Recolors the existing co-op player marker and carried salt owner marker in Salt and Sanctuary.
No new markers are added and marker positions are unchanged.

Settings live in Mod Options under the Indicators tab, or in the BepInEx config file.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Settings

- Main Player Color: RGBA color of the main player marker, dropped salt bits and the salt glow on
  the enemy holding that salt.
- Coop Player Color: the same for the co-op player.

Colors use `R,G,B,A` with R, G and B in 0-255 and A in 0-1. Both players accept any RGBA value.
The defaults are orange `255,128,102,1` for the main player and blue `102,128,255,1` for the
co-op player. Existing Grey, White, Gold, Yellow, Red, Cyan, Green, Magenta and Blue values are
migrated to the matching RGBA color with alpha 0.5 on first load.

The indicators are gameplay-only. The base game does not draw the co-op marker in menus and draws
the salt marker behind the inventory panel, so there is no menu visibility setting.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1IndicatorsColorChanger.dll` into `BepInEx/plugins/SaS1IndicatorsColorChanger/`.
3. Start the game and edit the Indicators rows in Mods, or edit
   `BepInEx/config/amione.SaS1IndicatorsColorChanger.cfg`.

## Notes

- The marker above each player uses that player's color. Main Player Color applies to the main
  player and Coop Player Color applies to the sellsword.
- The marker uses the configured alpha. The salt bits, salt ring and enemy tint use the configured
  RGB and keep the vanilla draw alpha.
- Edge arrow size and shape are not changed. The offscreen preview uses the same color.
- The salt marker is recolored with the vanilla timing, clamp and fade.

## For other mods

Reference the DLL, add `[BepInDependency("amione.SaS1IndicatorsColorChanger")]` and read the colors:

    var main = SaS1IndicatorsColorChanger.SaS1IndicatorsColorChanger.MainPlayerMarkerColor;
    var coop = SaS1IndicatorsColorChanger.SaS1IndicatorsColorChanger.CoopPlayerMarkerColor;
    SaS1IndicatorsColorChanger.SaS1IndicatorsColorChanger.ColorsChanged += OnColorsChanged;

`ColorsChanged` can run on a background thread when the config file was edited.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1IndicatorsColorChanger.zip`.
