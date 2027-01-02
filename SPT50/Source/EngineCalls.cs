// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using EFT.EnvironmentEffect;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FogSix.Source
{
    // Engine calls the shared code makes that need another way in one of the SPT versions: SPT41 has the same methods, there Unity's
    // own calls. In this one the game's code is native and a plugin sees its objects through wrappers.
    internal static class EngineCalls
    {
        private const int CachedPointer = 0x10;   // UnityEngine.Object.m_CachedPtr
        private const int UnusedFrames = 60;      // a one-frame target nobody took for this long is freed

        //--- what the build puts in place of plain C# (FitToGame.targets) ------------------------------------------
        // "is" and "as": C#'s own only know the wrapper's type
        public static T AsGame<T>(object thing) where T : Il2CppObjectBase => thing is Il2CppObjectBase known ? known.TryCast<T>() : null;
        // new Dictionary / HashSet with the game's objects as keys: not the wrappers
        public static Dictionary<TKey, TValue> Table<TKey, TValue>() where TKey : Il2CppObjectBase => new Dictionary<TKey, TValue>(SameObject<TKey>.Test);
        public static HashSet<T> Set<T>() where T : Il2CppObjectBase => new HashSet<T>(SameObject<T>.Test);

        //--- objects ---------------------------------------------------------------------------------------------
        // Every object of a type that is loaded, assets included / that is active in a scene. Each gets its wrapper when it
        // is its turn: that is most of the work, and who spreads a search over frames spreads that too.
        public static IEnumerable<T> FindAll<T>() where T : Object
        {
            Il2CppReferenceArray<Object> found = Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>());
            for (int index = 0; index < found.Length; index++) yield return found[index].TryCast<T>();
        }

        public static IEnumerable<T> FindInScenes<T>() where T : Component
        {
            foreach (T component in FindAll<T>())
                if (component != null && component.gameObject.activeInHierarchy) yield return component;   // not prefabs
        }

        // They all hang under the game's manager of them. Looking for a script of the game's in the whole map takes long
        // (60 ms on Customs): the engine goes through every script there is.
        public static IEnumerable<IndoorBox> FindIndoorBoxes()
        {
            EnvironmentManagerBase manager = EnvironmentManagerBase.Instance;
            IEnumerable<IndoorTrigger> triggers;
            if (manager != null)
            {
                List<IndoorTrigger> under = new List<IndoorTrigger>();
                Under(manager, false, under);
                triggers = under;
            }
            else triggers = FindInScenes<IndoorTrigger>();
            foreach (IndoorTrigger trigger in triggers) yield return new IndoorBox(trigger);
        }

        // The components of a type on this object and everything under it, in place of what the list held
        public static void Under<T>(Component root, bool switchedOffToo, List<T> into) where T : Component
        {
            into.Clear();
            foreach (Component found in root.GetComponentsInChildren(Il2CppType.Of<T>(), switchedOffToo))
                into.Add(found.TryCast<T>());
        }

        // Unity's own "is it gone" test, without the call into the game
        public static unsafe bool Gone(Object thing) => *(IntPtr*)(thing.Pointer + CachedPointer) == IntPtr.Zero;

        // Reading a name copies the text out of the game, and a map's materials share few shaders. By address: that can be
        // another shader's in a later frame.
        private static readonly Dictionary<IntPtr, string> _shaderNames = new Dictionary<IntPtr, string>();
        private static int _namesFrame = -1;
        public static string NameOf(Shader shader)
        {
            if (Time.frameCount != _namesFrame)
            {
                _namesFrame = Time.frameCount;
                _shaderNames.Clear();
            }
            if (!_shaderNames.TryGetValue(shader.Pointer, out string name)) _shaderNames[shader.Pointer] = name = shader.name;
            return name;
        }

        public static bool HasProperty(Material material, string name) => material.HasProperty(FogMaterial.Id(name));

        // Unity does not see references held by a plugin: without this a map change unloads the object.
        public static void Hold(Object thing) => thing.hideFlags |= HideFlags.DontUnloadUnusedAsset;

        public static void Prepare(RenderTexture target)
        {
            Hold(target);
            target.Create();
        }

        //--- cameras ---------------------------------------------------------------------------------------------
        public static Camera CameraOf(GameScattering fog) => fog.Camera;
        public static Camera DrawingCamera() => null;   // the fog is recorded before its camera draws

        //--- the sky ---------------------------------------------------------------------------------------------
        // A moon that is down has no glow: its colour is always the same here
        public static void FadeMoonGlow(GameSky sky, ref float glow) => glow *= Mathf.InverseLerp(-0.05f, 0.1f, sky.MoonDirection.y);

        //--- drawing ---------------------------------------------------------------------------------------------
        // A value that changes between the draws of one frame. Not on the material: there only the last one would count.
        public static void SetPerDraw(FogMaterial material, int id, float value) => Graphics.Buffer.SetGlobalFloat(id, value);

        // The picture without fog, in the texture the game's own fog keeps for that / nothing to draw over it
        public static void TakePicture(RenderTexture into) => Graphics.Buffer.Blit(Graphics.Target(null), new RenderTargetIdentifier(into));
        public static void PassThrough(RenderTexture source, RenderTexture destination) { }

        // Half precision targets for one frame. Not Unity's temporary ones: those would be free again before the buffer runs.
        private class FrameTarget
        {
            public RenderTexture texture;
            public bool taken;
            public int frame;
        }
        private static readonly List<FrameTarget> _frameTargets = new List<FrameTarget>();

        public static RenderTexture TakeTarget(int width, int height)
        {
            FrameTarget free = null;
            for (int index = _frameTargets.Count - 1; index >= 0; index--)
            {
                FrameTarget target = _frameTargets[index];
                if (target.taken) continue;
                if (target.texture.width == width && target.texture.height == height) free = target;
                else if (Time.frameCount - target.frame > UnusedFrames)
                {
                    FogFroxels.DestroyRT(target.texture);
                    _frameTargets.RemoveAt(index);
                }
            }
            if (free == null)
            {
                free = new FrameTarget { texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGBHalf) };
                free.texture.name = "FogSix March";
                Prepare(free.texture);
                _frameTargets.Add(free);
            }
            free.taken = true;
            free.frame = Time.frameCount;
            return free.texture;
        }

        public static void GiveBack(RenderTexture texture)
        {
            foreach (FrameTarget target in _frameTargets)
                if (ReferenceEquals(target.texture, texture)) target.taken = false;
        }

        // After an error in the middle of a frame
        public static void GiveBackAll()
        {
            foreach (FrameTarget target in _frameTargets) target.taken = false;
        }

        //--- shader globals --------------------------------------------------------------------------------------
        // From the fog's place in the frame on
        public static void Publish(int id, float value) => Graphics.Buffer.SetGlobalFloat(id, value);
        public static void Publish(string name, Vector4 value) => Graphics.Buffer.SetGlobalVector(FogMaterial.Id(name), value);
        public static void Publish(string name, Texture value) => Graphics.Buffer.SetGlobalTexture(FogMaterial.Id(name), new RenderTargetIdentifier(value));
        // At once
        public static void SetGlobalFloat(string name, float value) => Shader.SetGlobalFloat(FogMaterial.Id(name), value);

        public static float GetGlobalFloat(string name) => Shader.GetGlobalFloat(FogMaterial.Id(name));
        public static Vector4 GetGlobalVector(string name) => Shader.GetGlobalVector(FogMaterial.Id(name));
        public static Texture GetGlobalTexture(string name) => Shader.GetGlobalTexture(FogMaterial.Id(name));

        //--- the noise texture -----------------------------------------------------------------------------------
        // On worker threads the game's runtime does not know: fields only
        public static Color32 Pixel(byte red, byte green) => new Color32 { r = red, g = green, a = 255 };

        public static void SetPixels(Texture3D texture, Color32[] pixels)
        {
            Il2CppStructArray<Color32> colors = new Il2CppStructArray<Color32>(pixels.Length);
            pixels.CopyTo(colors.AsSpan());
            texture.SetPixels32(colors);
        }
    }

    // The game's objects as keys, not the wrappers
    internal sealed class SameObject<T> : IEqualityComparer<T> where T : Il2CppObjectBase
    {
        public static readonly SameObject<T> Test = new SameObject<T>();
        public bool Equals(T a, T b) => ReferenceEquals(a, b) || !ReferenceEquals(a, null) && !ReferenceEquals(b, null) && a.Pointer == b.Pointer;
        public int GetHashCode(T of) => of.Pointer.GetHashCode();
    }
}
