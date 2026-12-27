// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FogSix.Source
{
    // The scene searches FogSix needs (windows, lamps, indoor boxes). A map arrives as many scenes, so they run a few times
    // after the last one and then never again during the raid. Weapon lights that appear later register themselves
    // (FogLightSpawnPatch).
    internal static class FogMapScan
    {
        private static readonly float[] SecondsAfterLoad = { 2f, 5f, 13f, 28f };
        private const float NewMapPause = 5f;   // no fog drawn for this long = another map

        private static int _frame = -1;
        private static int _sceneCount = -1;
        private static int _nextScan;
        private static float _loadedAt, _lastTick = float.NegativeInfinity;

        // Every frame in which the game would draw fog
        public static void Tick()
        {
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;

            float now = Time.realtimeSinceStartup;
            int sceneCount = SceneManager.sceneCount;
            if (now - _lastTick > NewMapPause)
            {
                FogLights.WaitForScan();
                FogInteriors.Forget();   // the boxes of the map before
            }
            if (sceneCount != _sceneCount || now - _lastTick > NewMapPause)
            {
                _sceneCount = sceneCount;
                _loadedAt = now;
                _nextScan = 0;
            }
            _lastTick = now;

            if (_nextScan >= SecondsAfterLoad.Length || now < _loadedAt + SecondsAfterLoad[_nextScan]) return;
            _nextScan++;
            Scan();
            _lastTick = Time.realtimeSinceStartup;   // a slow scan is no pause
        }

        private static void Scan()
        {
            Stopwatch watch = Stopwatch.StartNew();
            FogRenderer.FixGlassQueues();
            double glass = watch.Elapsed.TotalMilliseconds;
            FogLights.Rescan();
            double lights = watch.Elapsed.TotalMilliseconds;
            FogInteriors.Rescan();
            double interiors = watch.Elapsed.TotalMilliseconds;
            Plugin.MyLog.LogInfo($"[FogSix] Map scan {_nextScan} of {SecondsAfterLoad.Length}: {FogLights.TrackedCount} lights, " +
                $"{FogInteriors.Count} indoor boxes. Took {interiors:0} ms (windows {glass:0}, lights {lights - glass:0}, boxes {interiors - lights:0}).");
        }
    }

    // Both search by themselves if nothing has by their first frame. Here that is up to FogMapScan alone.
    internal static partial class FogLights
    {
        public static void WaitForScan() => _scanned = true;
    }

    internal static partial class FogInteriors
    {
        public static int Count => _triggers.Count;

        public static void Forget()
        {
            _scanned = true;
            _triggers.Clear();
        }
    }
}
