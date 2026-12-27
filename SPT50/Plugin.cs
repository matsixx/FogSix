// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using FogSix.Patches;
using FogSix.Source;

namespace FogSix
{
    [BepInPlugin("com.matsix.fogsix", "FogSix", ModVersion.Text)]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource MyLog;

        public override void Load()
        {
            MyLog = Log;
            FogConfig.Bind(Config);
            // Baked at startup: the first use would hitch a frame the moment the weather turns foggy.
            if (FogConfig.BakedNoise.Value)
                FogNoiseTex.EnsureBaked(FogConfig.MistDetail.Value);

            new FogScatteringPatch().Enable();
            new FogLightSpawnPatch().Enable();

            MyLog.LogInfo("FogSix loaded!");
        }
    }
}
