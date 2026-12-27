// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using Il2CppInterop.Runtime;
using RenderStackStructure.ScatteringStructure;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FogSix.Source
{
    internal static partial class FogRenderer
    {
        private const int MostErrors = 20;   // a map being unloaded may cause one or two, more is a real fault

        private static readonly GameScattering _gameFog = new GameScattering();
        private static bool _triedLoad;
        private static int _errors;

        // true = FogSix drew this camera's fog, false = the game's has to
        public static bool Draws(ScatteringRenderer renderer)
        {
            try
            {
                FogMapScan.Tick();
                if (_errors < MostErrors && FogConfig.Enabled.Value && LoadShader())
                {
                    FogSky.Update();
                    ReadGameFog(renderer);
                    renderer._commandBuffer.Clear();
                    Graphics.Buffer = renderer._commandBuffer;
                    if (Render(_gameFog, renderer._screenTex, null)) return false;
                    SayRunning(renderer);
                    return true;
                }
            }
            catch (Exception exception)
            {
                _errors++;
                Plugin.MyLog.LogError("[FogSix] The game's own fog draws this picture: " + exception);
                if (_errors == MostErrors) Plugin.MyLog.LogError("[FogSix] Too many errors: off until the game is restarted.");
                renderer._commandBuffer.Clear();   // nothing half recorded under the game's fog
                EngineCalls.GiveBackAll();
            }
            FogGlass.GameFog();
            return false;
        }

        private static void ReadGameFog(ScatteringRenderer renderer)
        {
            FogSettings settings = renderer._feature._value._baseline;
            _gameFog.Camera = renderer._featureContext.Camera;
            _gameFog.ZeroLevel = settings.BaseHeight;
            _gameFog.HeightFalloff = settings.FalloffEnabled ? 1f / Mathf.Max(settings.FalloffHeight, 0.01f) : 0f;
        }

        // The game's own fog floor, which is the map's ground level
        private static bool LevelValues(out float zeroLevel, out float heightFalloff)
        {
            zeroLevel = _gameFog.ZeroLevel;
            heightFalloff = _gameFog.HeightFalloff;
            return FogSky.HasWeather;
        }

        private static bool LoadShader()
        {
            if (_triedLoad) return _mat != null;
            _triedLoad = true;

            string path = Path.Combine(Path.GetDirectoryName(typeof(FogRenderer).Assembly.Location), "Assets", "volfog");
            AssetBundle bundle = File.Exists(path) ? AssetBundle.LoadFromFile(path) : null;
            if (bundle == null)
            {
                Plugin.MyLog.LogError("[FogSix] Shader bundle missing or broken: " + path + ". The game's own fog stays on.");
                return false;
            }
            List<Shader> others = new List<Shader>();
            foreach (UnityEngine.Object asset in bundle.LoadAllAssets(Il2CppType.Of<Shader>()))
            {
                Shader shader = asset.TryCast<Shader>();
                if (shader == null) continue;
                EngineCalls.Hold(shader);
                if (!shader.isSupported) Plugin.MyLog.LogError("[FogSix] Shader not supported here: " + shader.name);
                else if (shader.name == "Hidden/SPTVR/VolumetricFog") _mat = NewMaterial(shader);
                else others.Add(shader);
            }
            bundle.Unload(false);   // the shaders stay
            FogGlass.TakeShaders(others.ToArray());
            if (_mat == null) Plugin.MyLog.LogError("[FogSix] No usable fog shader in " + path + ". The game's own fog stays on.");
            return _mat != null;
        }

        private static FogMaterial NewMaterial(Shader shader)
        {
            Material material = new Material(shader);
            material.name = "FogSix";
            EngineCalls.Hold(material);
            return new FogMaterial(material);
        }

        private static readonly HashSet<int> _saidRunning = new HashSet<int>();

        // Once per camera, the first time it draws fog
        private static void SayRunning(ScatteringRenderer renderer)
        {
            Camera cam = _gameFog.Camera;
            if (FogSky.WeatherFog <= 0f && !FogConfig.GroundMist.Value || !_saidRunning.Add(cam.GetInstanceID())) return;
            RenderTexture screen = renderer._screenTex;
            Plugin.MyLog.LogInfo($"[FogSix] Fog runs on '{cam.name}' ({screen.width}x{screen.height}): weather fog {FogSky.WeatherFog:0.0000}, " +
                $"density {_mat.GetFloat("_FogDensity"):0.0000}, ground {_gameFog.ZeroLevel:0.0} m, camera {cam.transform.position.y:0.0} m, " +
                $"sun shadows {(FogShadows.Active ? "on" : "off")}, day sky {FogSky.SunSkyColor.ToString()}, night sky {FogSky.MoonSkyColor.ToString()}, " +
                $"sun height {FogSky.SunDirection.y:0.00}.");
        }
    }
}
