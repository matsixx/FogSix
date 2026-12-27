// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using FogSix.Source;
using HarmonyLib;
using RenderStackStructure.ScatteringStructure;
using System.Reflection;

namespace FogSix.Patches
{
    // The game's own fog: one renderer per camera (the main one and the scope's), only on maps that have fog. It records
    // its command buffer every frame, right before its camera draws. FogSix records its passes into that same buffer
    // instead, so they run where the game's fog would: after the sky, clouds and reflections, before glass.
    internal class FogScatteringPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ScatteringRenderer), nameof(ScatteringRenderer.Render));
        }

        [PatchPrefix]
        private static bool Prefix(ScatteringRenderer __instance)
        {
            return !FogRenderer.Draws(__instance);
        }
    }
}
