// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace FogSix.Source
{
    // The fog's material, called as Unity's own is. By name a call has the text copied into the game every time, so names go in as
    // their numbers; a C# array goes in as the game's kind, one kept for each.
    internal sealed class FogMaterial
    {
        private static readonly Dictionary<string, int> _ids = new Dictionary<string, int>();
        private static readonly ConditionalWeakTable<object, object> _gameArrays = new ConditionalWeakTable<object, object>();

        private readonly Dictionary<string, int> _passes = new Dictionary<string, int>();

        public Material Material { get; }

        public FogMaterial(Material material)
        {
            Material = material;
        }

        public static int Id(string name)
        {
            if (!_ids.TryGetValue(name, out int id)) _ids[name] = id = Shader.PropertyToID(name);
            return id;
        }

        public int FindPass(string name)
        {
            if (!_passes.TryGetValue(name, out int pass)) _passes[name] = pass = Material.FindPass(name);
            return pass;
        }

        public bool HasProperty(int id) => Material.HasProperty(id);
        public float GetFloat(string name) => Material.GetFloat(Id(name));

        public void SetFloat(string name, float value) => Material.SetFloat(Id(name), value);
        public void SetFloat(int id, float value) => Material.SetFloat(id, value);
        public void SetInt(string name, int value) => Material.SetInt(Id(name), value);
        public void SetColor(string name, Color value) => Material.SetColor(Id(name), value);
        public void SetVector(string name, Vector3 value) => Material.SetVector(Id(name), new Vector4 { x = value.x, y = value.y, z = value.z });
        public void SetVector(string name, Vector4 value) => Material.SetVector(Id(name), value);
        public void SetVector(int id, Vector4 value) => Material.SetVector(id, value);
        public void SetMatrix(string name, Matrix4x4 value) => Material.SetMatrix(Id(name), value);
        public void SetTexture(string name, Texture value) => Material.SetTexture(Id(name), value);
        public void SetTexture(int id, Texture value) => Material.SetTexture(id, value);
        public void SetVectorArray(string name, Vector4[] values) => Material.SetVectorArray(Id(name), ForGame(values));

        // The game's build has no Material.SetMatrixArray.
        public void SetMatrixArray(string name, Matrix4x4[] values) => Graphics.Buffer.SetGlobalMatrixArray(Id(name), ForGame(values));

        private static Il2CppStructArray<T> ForGame<T>(T[] values) where T : unmanaged
        {
            if (!_gameArrays.TryGetValue(values, out object kept)) _gameArrays.Add(values, kept = new Il2CppStructArray<T>(values.Length));
            Il2CppStructArray<T> array = Unsafe.As<Il2CppStructArray<T>>(kept);
            values.CopyTo(array.AsSpan());
            return array;
        }
    }
}
