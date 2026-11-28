using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MapEdit;
using Microsoft.Xna.Framework;
using ProjectTower;
using ProjectTower.character;
using ProjectTower.character.draw;
using ProjectTower.director;
using ProjectTower.gamestate;
using ProjectTower.particles;
using ProjectTower.player;
using ProjectTower.texturesheet;

namespace SaS1IndicatorsColorChanger
{
    [HarmonyPatch]
    internal static class IndicatorPatches
    {
        private static readonly AccessTools.FieldRef<PlayerDraw, Player> DrawPlayer =
            AccessTools.FieldRefAccess<PlayerDraw, Player>("p");

        private static readonly AccessTools.FieldRef<PlayerDrawOverlays, Player> OverlayPlayer =
            AccessTools.FieldRefAccess<PlayerDrawOverlays, Player>("p");

        private static readonly AccessTools.FieldRef<CharDraw, Character> DrawChar =
            AccessTools.FieldRefAccess<CharDraw, Character>("c");

        private static Player _currentDrawPlayer;
        private static bool _saltGlowActive;
        private static Vector3 _saltGlowColor = Vector3.One;

        [HarmonyPatch(typeof(PlayerDraw), "Draw")]
        [HarmonyPrefix]
        // ReSharper disable once InconsistentNaming
        private static void PlayerDraw_Prefix(PlayerDraw __instance)
        {
            _currentDrawPlayer = DrawPlayer(__instance);
        }

        [HarmonyPatch(typeof(PlayerDraw), "Draw")]
        [HarmonyPostfix]
        private static void PlayerDraw_Postfix()
        {
            _currentDrawPlayer = null;
        }

        internal static Color CoopIndicator()
        {
            var local = _currentDrawPlayer;
            if (local == null || SaS1IndicatorsColorChanger.CoopPlayerColor == null)
                return new Color(1f, 1f, 1f, 0.5f);

            var color = local.ID == GameStateManager.mainPlayerIdx
                ? SaS1IndicatorsColorChanger.CoopPlayerColor.Value
                : SaS1IndicatorsColorChanger.MainPlayerColor.Value;

            var rgb = IndicatorPalette.Get(color);
            return new Color(rgb.X, rgb.Y, rgb.Z, 0.5f);
        }

        [HarmonyPatch(typeof(PlayerDraw), "Draw")]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> PlayerDraw_Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            var list = instructions.ToList();
            var colorCtor = AccessTools.Constructor(typeof(Color), [
                typeof(float), typeof(float), typeof(float), typeof(float)
            ]);
            var helper = AccessTools.Method(typeof(IndicatorPatches), "CoopIndicator");

            if (colorCtor == null || helper == null)
                return list;

            var replaced = 0;
            for (var i = 4; i < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Newobj || !Equals(list[i].operand, colorCtor))
                    continue;

                if (!IsFloat(list[i - 4], 1f) || !IsFloat(list[i - 3], 1f) ||
                    !IsFloat(list[i - 2], 1f) || !IsFloat(list[i - 1], 0.5f))
                    continue;

                list.RemoveRange(i - 4, 5);
                list.Insert(i - 4, new CodeInstruction(OpCodes.Call, helper));
                replaced++;
                i -= 4;
            }

            if (SaS1IndicatorsColorChanger.Instance != null)
                SaS1IndicatorsColorChanger.Instance.Log.LogInfo(
                    "Coop indicator color constructors replaced: " + replaced);

            return list;
        }

        private static bool IsFloat(CodeInstruction instruction, float value)
        {
            if (instruction.opcode != OpCodes.Ldc_R4)
                return false;

            return Math.Abs((float)instruction.operand - value) < 0.001f;
        }

        [HarmonyPatch(typeof(PlayerDrawOverlays), "DrawSaltOwner")]
        [HarmonyPrefix]
        // ReSharper disable once InconsistentNaming
        private static bool DrawSaltOwner_Prefix(PlayerDrawOverlays __instance, Character c)
        {
            var p = OverlayPlayer(__instance);
            if (p == null || c == null)
                return true;

            if (SaS1IndicatorsColorChanger.HideInMenus != null &&
                SaS1IndicatorsColorChanger.HideInMenus.Value && p.playerInv is { active: true })
                return false;

            try
            {
                DrawSaltOwner(p, c);
                return false;
            }
            catch
            {
                // Fall back to the vanilla marker if the copied draw ever fails.
                return true;
            }
        }

        private static void DrawSaltOwner(Player p, Character c)
        {
            var flag = false;
            if (p.lastSaltLocReserve.X != 0f && p.lastSaltLocReserve.Y != 0f)
            {
                p.lastSaltLoc = p.lastSaltLocReserve;
            }

            if (p.lastSaltLoc is { X: > 0f, Y: > 0f })
            {
                var vector = ScrollManager.GetScreenLoc(p.lastSaltLoc + new Vector2(0f, -40f), 0);
                if (vector.X <= 0f || vector.Y <= 0f || vector.X >= ScrollManager.screenSize.X ||
                    vector.Y >= ScrollManager.screenSize.Y)
                {
                    var vector2 = ScrollManager.screenSize / 2f - vector;
                    vector2.Normalize();
                    vector2.X *= ScrollManager.screenSize.X / 2f - 100f;
                    vector2.Y *= ScrollManager.screenSize.Y / 2f - 100f;
                    vector = ScrollManager.screenSize / 2f - vector2;
                    p.saltBitDrawLoc = vector;
                    flag = true;
                }

                p.lastSaltLoc.X = (p.lastSaltLoc.Y = 0f);
            }

            if (!c.stats.GetRingFlag(30))
                flag = false;

            if (flag)
            {
                if (p.saltBitDrawAlpha < 1f)
                    p.saltBitDrawAlpha += Game1.frameTime;

                var saltBitDrawFrame = p.saltBitDrawFrame;
                p.saltBitDrawFrame += Game1.frameTime;
                if (p.saltBitDrawFrame > 1f)
                    p.saltBitDrawFrame -= 1f;

                if ((int)(saltBitDrawFrame * 20f) != (int)(p.saltBitDrawFrame * 20f))
                {
                    for (var i = 0; i < p.saltBit.Length; i++)
                    {
                        if (!(p.saltBit[i].frame <= 0f)) continue;
                        
                        p.saltBit[i].Init(p.saltBitDrawLoc);
                        break;
                    }
                }
            }
            else if (p.saltBitDrawAlpha > 0f)
            {
                p.saltBitDrawAlpha -= Game1.frameTime;
            }

            var rgb = GetOwnerColor(p.ID);
            for (var j = 0; j < p.saltBit.Length; j++)
            {
                if (p.saltBit[j].frame > 0f)
                    DrawSaltBit(p.saltBit[j], rgb);
            }

            if (p.saltBitDrawAlpha <= 0f)
                return;

            Textures.tex[ParticleManager.spritesTexIdx].Draw(p.saltBitDrawLoc, 0,
                new Vector2(1f, 1f), 0f, rgb.X, rgb.Y, rgb.Z, p.saltBitDrawAlpha * 0.65f);
            Textures.tex[ParticleManager.spritesTexIdx].Draw(p.saltBitDrawLoc, 0,
                new Vector2(1f, 1f) * 0.2f, 0f, 1f, 1f, 1f, p.saltBitDrawAlpha * 0.6f);
        }

        private static void DrawSaltBit(Player.SaltBit bit, Vector3 rgb)
        {
            var num = bit.frame;
            if (bit.frame > 0.9f)
                num *= (1f - bit.frame) / 0.1f;

            var num2 = 1f;
            if (bit.frame > 0.7f)
                num2 += (bit.frame - 0.7f) / 0.3f * 0.5f;

            Textures.tex[ParticleManager.spritesTexIdx].Draw(bit.loc, bit.idx,
                new Vector2(1f, 1f) * bit.scale * num2, 0f,
                rgb.X * bit.brite, rgb.Y * bit.brite, rgb.Z * bit.brite,
                bit.frame * num * 0.5f);
        }

        internal static Vector3 GetOwnerColor(int playerId)
        {
            var color = playerId == GameStateManager.mainPlayerIdx
                ? SaS1IndicatorsColorChanger.MainPlayerColor.Value
                : SaS1IndicatorsColorChanger.CoopPlayerColor.Value;
            return IndicatorPalette.Get(color);
        }

        private static Player FindSaltOwner(Character c)
        {
            if (c == null || PlayerMgr.player == null)
                return null;

            const float tolerance = 0.001f;
            return PlayerMgr.player.Where(p => p is { active: true }).FirstOrDefault(p => p.saltOwnerVec is { X: > 0f, Y: > 0f } && Math.Abs(c.origVec.X - p.saltOwnerVec.X) < tolerance && Math.Abs(c.origVec.Y - p.saltOwnerVec.Y) < tolerance);
        }

        [HarmonyPatch(typeof(CharDraw), "DrawSaltTint")]
        [HarmonyPrefix]
        // ReSharper disable once InconsistentNaming
        private static void DrawSaltTint_Prefix(CharDraw __instance)
        {
            _saltGlowActive = true;
            _saltGlowColor = Vector3.One;

            var owner = FindSaltOwner(DrawChar(__instance));
            if (owner != null)
                _saltGlowColor = GetOwnerColor(owner.ID);
        }

        [HarmonyPatch(typeof(CharDraw), "DrawSaltTint")]
        [HarmonyPostfix]
        private static void DrawSaltTint_Postfix()
        {
            _saltGlowActive = false;
        }

        [HarmonyPatch(typeof(CharEffects), "StartSaltTint")]
        [HarmonyPrefix]
        private static void StartSaltTint_Prefix(ref float r, ref float g, ref float b)
        {
            if (!_saltGlowActive)
                return;

            r = _saltGlowColor.X;
            g = _saltGlowColor.Y;
            b = _saltGlowColor.Z;
        }
    }
}
