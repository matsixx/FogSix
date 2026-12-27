// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;
using System.IO;
using UnityEngine;

namespace FogSix.Source
{
    internal static partial class FogRenderer
    {
        private static bool _triedLoad;

        // The map's LevelSettings VALUES, captured by FogLevelSettingsPatch. Not the object: SPT 4.1 destroys the
        // map's LevelSettings right after raid start (log-confirmed: Awake -> OnDestroy at spawn, no second
        // instance), so every object lookup — FindObjectOfType, Singleton<LevelSettings>, a tracked reference —
        // comes back null for the whole raid and the fog fell back to camPos.y: Ground Fog following the camera.
        // ZeroLevel/HeightFalloff are serialized map data with no runtime writers, so the last capture holds.
        private static LevelSettings _level;
        private static bool _haveLevel;
        private static float _levelZero, _levelFalloff;
        private static bool _warnedNoLevel;

        internal static void SetLevel(LevelSettings level)
        {
            _level = level;
            Capture(level);
        }

        internal static void ClearLevel(LevelSettings level)
        {
            if (!ReferenceEquals(_level, level)) return;
            Capture(level);   // keep its values: the raid continues after 4.1 destroys it
            _level = null;
        }

        private static void Capture(LevelSettings level)
        {
            _haveLevel = true;
            _levelZero = level.ZeroLevel;
            _levelFalloff = level.HeightFalloff;
            _warnedNoLevel = false;
        }

        private static bool LevelValues(out float zeroLevel, out float heightFalloff)
        {
            if (_level != null) Capture(_level);
            zeroLevel = _levelZero;
            heightFalloff = _levelFalloff;
            if (!_haveLevel && !_warnedNoLevel)
            {
                _warnedNoLevel = true;
                Plugin.MyLog.LogWarning("[FogSix] No LevelSettings captured — world-anchored fog falls back to the camera height.");
            }
            return _haveLevel;
        }

        public static void LoadShader()
        {
            if (_mat != null || _triedLoad) return;
            _triedLoad = true;
            try
            {
                string bundlePath = Path.Combine(BepInEx.Paths.PluginPath, "FogSix", "Assets", "volfog");
                AssetBundle bundle = AssetBundle.LoadFromFile(bundlePath);
                if (bundle == null)
                {
                    Plugin.MyLog.LogError("[VolFog] Failed to load AssetBundle at " + bundlePath);
                    return;
                }
                _mat = bundle.LoadAsset<Material>("volFogMat");
                if (_mat == null)
                    Plugin.MyLog.LogError("[FogSix] 'volFogMat' material not found in bundle.");
                else
                    Plugin.MyLog.LogInfo("[FogSix] Material loaded.");
                FogGlass.TakeShaders(bundle.LoadAllAssets<Shader>());   // the window-shader port, if the bundle has it
                bundle.Unload(false); // keep the shader/material in memory
            }
            catch (Exception ex)
            {
                Plugin.MyLog.LogError("[VolFog] " + ex.Message);
            }
        }
    }
}
