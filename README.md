# SaS1IndicatorsColorChanger

Note: AI was used for writing some of the code in this mod

Recolors the existing co-op player marker and carried salt owner marker in Salt and Sanctuary.
No new markers are added and marker positions are unchanged.

Settings live in Mod Options under the Indicators tab, or in the BepInEx config file.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Settings

- Main Player Color: color of the main player marker, dropped salt bits and the salt glow on the
  enemy holding that salt.
- Coop Player Color: the same for the co-op player.
- Hide In Menus: hide the salt marker while the inventory or pause menu is open.

Available colors: Grey, White, Gold, Yellow, Red, Cyan, Green, Magenta and Blue. Both players
default to White.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1IndicatorsColorChanger.dll` into `BepInEx/plugins`.
3. Start the game and edit the Indicators rows in Mods, or edit
   `BepInEx/config/amione.SaS1IndicatorsColorChanger.cfg`.

## Notes

- The marker color is from the local player's point of view.
- Edge arrow size and shape are not changed. The offscreen preview uses the same color.
- The salt marker is recolored with the vanilla timing, clamp and fade.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1IndicatorsColorChanger.zip`.
