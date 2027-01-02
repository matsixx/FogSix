// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using BepInEx;
using BepInEx.Logging;
using FogSix.Patches;
using FogSix.Source;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FogSix
{
    [BepInPlugin("com.matsix.fogsix", "FogSix", ModVersion.Text)]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource MyLog;

        private void Awake()
        {
            MyLog = Logger;
            MyLog.LogInfo("FogSix loaded!");

            FogConfig.Bind(Config);
            // Prewarm the noise-texture bake during startup — a first-use bake would hitch a frame mid-raid
            // the moment the weather turns foggy.
            if (FogConfig.BakedNoise.Value)
                FogNoiseTex.EnsureBaked(FogConfig.MistDetail.Value);
            new FogScatteringPatch().Enable();
            new FogLightSpawnPatch().Enable();
            new FogLevelSettingsAwakePatch().Enable();
            new FogLevelSettingsDestroyPatch().Enable();

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // At raid LOAD, do the heavy scans (glass render queues, static map lights, the sun, the IndoorTrigger
        // shelter boxes) a few times over the first seconds — the map streams in after the scene "loads", so a
        // few passes catch late arrivals. This is the ONLY FindObjectsOfType scanning FogSix ever does — no
        // periodic re-scan runs during the raid. Dynamic per-weapon tac-lights (incl. bots that spawn
        // mid-raid) don't need one either: they self-register the moment their weapon is equipped
        // (FogLightSpawnPatch). Harmless on non-raid scenes.
        // A map loads as many sub-scenes: each restarts the wait, so the scans run once after the last of them.
        // The first pass must wait too - a pass at 0 s runs inside StartCoroutine, once per sub-scene.
        private Coroutine _loadScan;
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_loadScan != null) StopCoroutine(_loadScan);
            _loadScan = StartCoroutine(RaidLoadScans());
        }

        private IEnumerator RaidLoadScans()
        {
            float[] delays = { 2f, 3f, 8f, 15f }; // ~2/5/13/28 s after the last scene load, then done
            foreach (float d in delays)
            {
                yield return new WaitForSeconds(d);
                yield return StartCoroutine(FogRenderer.FixGlassQueues());   // a frame each, or several: no hitch
                yield return StartCoroutine(FogLights.Rescan());
                yield return null;
                FogShadows.Rescan();
                yield return null;
                FogInteriors.Rescan();
            }
            _loadScan = null;
        }
    }
}
