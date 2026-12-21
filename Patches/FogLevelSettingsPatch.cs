// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;
using FogSix.Source;

namespace FogSix.Patches
{
    // Captures the map's LevelSettings values (ZeroLevel/HeightFalloff for world-anchored Ground Fog + the glass
    // _Density) from its own lifecycle. SPT 4.1 DESTROYS the map's LevelSettings right after raid start
    // (log-confirmed), so no object lookup works mid-raid — FindObjectOfType, Singleton<LevelSettings> (whose
    // Release also clears unconditionally) — and the fog fell back to the camera height ("Ground Fog follows my
    // height"). FogRenderer keeps the captured values after OnDestroy.
    internal class FogLevelSettingsAwakePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LevelSettings), "Awake");
        }

        [PatchPostfix]
        private static void Postfix(LevelSettings __instance)
        {
            FogRenderer.SetLevel(__instance);
        }
    }

    internal class FogLevelSettingsDestroyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(LevelSettings), "OnDestroy");
        }

        [PatchPostfix]
        private static void Postfix(LevelSettings __instance)
        {
            FogRenderer.ClearLevel(__instance);
        }
    }
}
