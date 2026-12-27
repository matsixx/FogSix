// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using UnityEngine;
using UnityEngine.Rendering;

namespace FogSix.Source
{
    // Captures the sun's cascade shadow map into a global texture (_FogSunShadowMap) for the god rays. Unity draws that map
    // into a temporary texture before the lighting; a command buffer on the light keeps hold of it. The matrices to sample
    // it with are Unity's own globals (unity_WorldToShadow etc.), declared in the shader. The game has one light for sun
    // and moon and only turns it.
    internal static class FogShadows
    {
        private static readonly int IdShadowMap = Shader.PropertyToID("_FogSunShadowMap");

        private static Light _sun;
        private static CommandBuffer _capture;

        // False: no light with shadows, so the map would be an old one.
        public static bool Active { get; private set; }

        public static void Update(GameSky sky)
        {
            Light sun = sky?.Sun;
            bool wanted = FogConfig.SunShadows.Value && sun != null && sun.shadows != LightShadows.None;
            if (!wanted || _sun == null || _sun.Pointer != sun.Pointer) Detach();
            if (wanted && _capture == null) Attach(sun);
            Active = wanted;
        }

        private static void Attach(Light sun)
        {
            _sun = sun;
            _capture = new CommandBuffer();
            _capture.name = "FogSix Sun Shadow Map";
            _capture.SetGlobalTexture(IdShadowMap, new RenderTargetIdentifier(BuiltinRenderTextureType.CurrentActive));
            _sun.AddCommandBuffer(LightEvent.AfterShadowMap, _capture);
        }

        private static void Detach()
        {
            if (_capture == null) return;
            if (_sun != null) _sun.RemoveCommandBuffer(LightEvent.AfterShadowMap, _capture);   // null: destroyed with its map
            _capture.Release();
            _capture = null;
            _sun = null;
        }
    }
}
