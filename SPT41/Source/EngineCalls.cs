// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace FogSix.Source
{
    // Engine calls the shared code makes that need another way in one of the SPT versions: SPT50 has the same methods. Here each
    // is Unity's own call and nothing else.
    internal static class EngineCalls
    {
        //--- objects ---------------------------------------------------------------------------------------------
        // Every object of a type that is loaded, assets included / that is active in a scene
        public static T[] FindAll<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>();
        public static T[] FindInScenes<T>() where T : Object => Object.FindObjectsOfType<T>();
        // They all hang under the game's manager of them. Looking for a script of the game's in the whole map takes long:
        // the engine goes through every script there is.
        public static IndoorBox[] FindIndoorBoxes()
        {
            EnvironmentManagerBase manager = EnvironmentManagerBase.Instance;
            return manager != null ? manager.GetComponentsInChildren<IndoorBox>() : Object.FindObjectsOfType<IndoorBox>();
        }

        // The components of a type on this object and everything under it, in place of what the list held
        public static void Under<T>(Component root, bool switchedOffToo, List<T> into) => root.GetComponentsInChildren(switchedOffToo, into);

        public static string NameOf(Shader shader) => shader.name;
        public static bool HasProperty(Material material, string name) => material.HasProperty(name);

        // SPT 5.0 would free what only a plugin still uses.
        [Conditional("SPT50")] public static void Hold(Object thing) { }
        [Conditional("SPT50")] public static void Prepare(RenderTexture target) { }

        //--- cameras ---------------------------------------------------------------------------------------------
        public static Camera CameraOf(GameScattering fog) => fog.GetComponent<Camera>();
        public static Camera DrawingCamera() => Camera.current;

        //--- the sky ---------------------------------------------------------------------------------------------
        // A moon that is down has no glow: here its colour says so already
        [Conditional("SPT50")] public static void FadeMoonGlow(GameSky sky, ref float glow) { }

        //--- drawing ---------------------------------------------------------------------------------------------
        // A value that changes between the draws of one frame
        public static void SetPerDraw(FogMaterial material, int id, float value) => material.SetFloat(id, value);

        // The picture without fog: here the game hands it over / nothing to draw over it
        [Conditional("SPT50")] public static void TakePicture(RenderTexture into) { }
        public static void PassThrough(RenderTexture source, RenderTexture destination) => Graphics.Blit(source, destination);

        // Half precision targets for one frame
        public static RenderTexture TakeTarget(int width, int height) => RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGBHalf);
        public static void GiveBack(RenderTexture target) => RenderTexture.ReleaseTemporary(target);

        //--- shader globals --------------------------------------------------------------------------------------
        // From the fog's place in the frame on
        public static void Publish(int id, float value) => Shader.SetGlobalFloat(id, value);
        public static void Publish(string name, Vector4 value) => Shader.SetGlobalVector(name, value);
        public static void Publish(string name, Texture value) => Shader.SetGlobalTexture(name, value);
        // At once
        public static void SetGlobalFloat(string name, float value) => Shader.SetGlobalFloat(name, value);

        public static float GetGlobalFloat(string name) => Shader.GetGlobalFloat(name);
        public static Vector4 GetGlobalVector(string name) => Shader.GetGlobalVector(name);
        public static Texture GetGlobalTexture(string name) => Shader.GetGlobalTexture(name);

        //--- the noise texture -----------------------------------------------------------------------------------
        public static Color32 Pixel(byte red, byte green) => new Color32(red, green, 0, 255);
        public static void SetPixels(Texture3D texture, Color32[] pixels) => texture.SetPixels32(pixels);
    }
}
