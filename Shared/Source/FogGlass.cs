// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FogSix.Source
{
    // Volumetric glass: swaps FogSix's port of the game's window shader (FogSixGlass.shader) onto the window
    // materials, so windows fog from the froxel volume at their own depth instead of the game's analytic
    // vertex fog. The port keeps the game's property names, so material values carry over the swap.
    // Applied from the raid-load scans (FogRenderer.FixGlassQueues), restored on the config toggle.
    internal static class FogGlass
    {
        private const string GamePrefix = "Global Fog/";
        private const string OurPrefix = "FogSix/Glass/";
        private const string Canary = "_FogSixGlass";

        private static readonly Dictionary<string, Shader> _ours = new Dictionary<string, Shader>();   // suffix -> port
        // material id -> game shader. By id, not by Material: a list of the materials themselves kept every glass
        // material ever swapped (and its textures) loaded after its map was gone - the game frees a map with
        // Resources.UnloadUnusedAssets, which leaves alone what a static field still reaches.
        private static readonly Dictionary<int, Shader> _orig = new Dictionary<int, Shader>();
        private static bool _broken;
        private static int _swapped;
        private static int _histogramScene = -1;

        public static void TakeShaders(Shader[] shaders)
        {
            if (shaders == null) return;
            foreach (Shader s in shaders)
            {
                if (s == null || !EngineCalls.NameOf(s).StartsWith(OurPrefix)) continue;
                _ours[EngineCalls.NameOf(s).Substring(OurPrefix.Length)] = s;
            }
            if (_ours.Count > 0)
                Plugin.MyLog.LogInfo("[FogSix] Glass ports in bundle: " + string.Join(", ", _ours.Keys));
        }

        // A pass over every material: BeginPass, Take for each, EndPass. FixGlassQueues takes several frames for it.
        public static void BeginPass()
        {
            _swapped = 0;
            if (FogConfig.Debug.Value) LogHistogram();
            if (!FogConfig.VolumetricGlass.Value) RestoreAll();
        }

        public static void Take(Material m)
        {
            if (_broken || _ours.Count == 0 || !FogConfig.VolumetricGlass.Value) return;
            Shader previous = m.shader;
            if (previous == null) return;
            string name = EngineCalls.NameOf(previous);
            if (!name.StartsWith(GamePrefix, StringComparison.Ordinal)) return;
            if (!_ours.TryGetValue(name.Substring(GamePrefix.Length), out Shader port)) return;
            int queue = m.renderQueue;   // the swap resets the queue to the shader's default
            EngineCalls.Hold(previous);   // maybe no material uses it any more, RestoreAll needs it
            m.shader = port;
            m.renderQueue = queue;
            // A variant-stripped bundle shader has no native property data in the player (the POMSix
            // lesson): revert and stop, so a bad bundle fails safe to the game's glass.
            if (!EngineCalls.HasProperty(m, Canary))
            {
                m.shader = previous;
                m.renderQueue = queue;
                _broken = true;
                Plugin.MyLog.LogError("[FogSix] Glass port '" + port.name + "' has no usable compiled data in-game "
                    + "(shader stripping at bundle build?). Windows keep the game's shader.");
                RestoreAll();
                return;
            }
            _orig[m.GetInstanceID()] = previous;
            _swapped++;
        }

        public static void EndPass()
        {
            if (_swapped > 0 && !_broken)
                Plugin.MyLog.LogInfo("[FogSix] Volumetric glass shader swapped onto " + _swapped + " materials (" + _orig.Count + " total)");
        }

        public static void RestoreAll()
        {
            if (_orig.Count == 0) return;
            int n = 0;
            foreach (Material m in EngineCalls.FindAll<Material>())
            {
                if (m == null || m.shader == null || !_orig.TryGetValue(m.GetInstanceID(), out Shader orig) || orig == null) continue;
                if (!EngineCalls.NameOf(m.shader).StartsWith(OurPrefix)) continue;
                int queue = m.renderQueue;
                m.shader = orig;
                m.renderQueue = queue;
                n++;
            }
            _orig.Clear();
            if (n > 0) Plugin.MyLog.LogInfo("[FogSix] Restored the game's glass shader on " + n + " materials");
        }

        // Config toggle: re-run over the live materials.
        public static void OnToggle()
        {
            BeginPass();
            if (!FogConfig.VolumetricGlass.Value) return;
            foreach (Material m in EngineCalls.FindAll<Material>())
                if (m != null) Take(m);
            EndPass();
        }

        // Which transparent shaders this map actually uses, once per scene — tells us what else needs a port.
        private static void LogHistogram()
        {
            int scene = GameScenes.GetActiveScene().handle;
            if (scene == _histogramScene) return;
            _histogramScene = scene;
            var counts = new Dictionary<string, int>();
            foreach (Material m in EngineCalls.FindAll<Material>())
            {
                if (m == null || m.shader == null || m.renderQueue < 2500) continue;
                counts.TryGetValue(EngineCalls.NameOf(m.shader), out int c);
                counts[EngineCalls.NameOf(m.shader)] = c + 1;
            }
            var list = new List<KeyValuePair<string, int>>(counts);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            var sb = new StringBuilder("[FogSix] Transparent-queue shaders on this map (materials): ");
            int shown = 0;
            foreach (KeyValuePair<string, int> kv in list)
            {
                if (shown++ >= 30) { sb.Append("..."); break; }
                bool ported = kv.Key.StartsWith(GamePrefix) && _ours.ContainsKey(kv.Key.Substring(GamePrefix.Length));
                sb.Append(kv.Key).Append('=').Append(kv.Value).Append(ported ? "[ported] " : " ");
            }
            Plugin.MyLog.LogInfo(sb.ToString());
        }

        // _FogSixGlassOn, read by every glass shader that fogs from FogSix (the port, TraceSix's glass):
        // 1 = the integration volume below is this render's; 2 = FogSix drew this render without one and the
        // game's analytic values (_Density, _ScatteringTex) are stale - Fog Transparents off - so no fog on the
        // glass; 0 = the analytic values are live (Fog Transparents drives them, or the game's own fog runs).
        private static readonly int IdOn = Shader.PropertyToID("_FogSixGlassOn");

        // Called right after the froxel volume is built (FogFroxels.Render): hand the glass the integration
        // volume + the same distance/interior parameters the opaque apply pass uses. Published whatever
        // Volumetric Glass says (that setting swaps the port onto the game's windows; TraceSix's glass reads the
        // volume too). `integ` null = the volume isn't available this render (per-slice froxels): see Off.
        public static void Publish(FogMaterial mat, RenderTexture integ)
        {
            if (integ == null) { Off(); return; }
            EngineCalls.Publish(IdOn, 1f);
            EngineCalls.Publish("_FogSixIntegVol", integ);
            EngineCalls.Publish("_FogSixGlassParams", new Vector4(
                mat.GetFloat("_FogStartDist"), mat.GetFloat("_FogMaxDist"),
                mat.GetFloat("_FogInteriorOn"), mat.GetFloat("_FogInteriorReduction")));
            EngineCalls.Publish("_FogSixGlassParams2", new Vector4(
                mat.GetFloat("_FogInteriorMaxDist"), mat.GetFloat("_FogInteriorInsideness"),
                mat.GetFloat("_FogInteriorSoftness"), mat.GetFloat("_FogInteriorChannel")));
        }

        // Any render of FogSix's that doesn't build the volume (legacy path, clear-weather early-out, FogSix
        // off in VR: no fog drawn) must clear the flag, or the glass would read a stale volume from an earlier
        // camera/frame - and with Fog Transparents off the analytic values are stale too: no fog then.
        public static void Off()
        {
            Shader.SetGlobalFloat(IdOn, FogConfig.TransparentFog.Value ? 0f : 2f);
        }

        // The game's own fog draws this render (FogSix off on a flat screen, or not ready): its values are live.
        public static void GameFog()
        {
            Shader.SetGlobalFloat(IdOn, 0f);
        }
    }
}
