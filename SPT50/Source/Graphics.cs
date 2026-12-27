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
    // Unity's Graphics as the shared code calls it. This game's fog is a command buffer, so the draws are not made at once but
    // recorded into it, in the same order. A material's values count when the buffer runs, right after it is recorded: what
    // changes between two draws of one frame has to go through EngineCalls.SetPerDraw.
    internal static class Graphics
    {
        private static RenderTexture _target;
        private static int _slice;

        // The fog that is being recorded
        public static CommandBuffer Buffer { get; set; }

        // slice -1: all of a volume's
        public static void SetRenderTarget(RenderTexture target, int mip, CubemapFace face, int slice)
        {
            _target = target;
            _slice = slice;
        }

        // Into the target set last. The passes that are drawn like this read no source.
        public static void Blit(Texture source, FogMaterial material, int pass) => Fill(_target, material, pass, _slice);

        public static void Blit(Texture source, RenderTexture destination, FogMaterial material, int pass)
        {
            if (source == null) Fill(destination, material, pass, 0);
            else Buffer.Blit(new RenderTargetIdentifier(source), Target(destination), material.Material, pass);
        }

        public static void Blit(Texture source, RenderTexture destination) => Buffer.Blit(new RenderTargetIdentifier(source), Target(destination));

        private static void Fill(RenderTexture target, FogMaterial material, int pass, int slice) =>
            Buffer.Blit(new RenderTargetIdentifier(BuiltinRenderTextureType.None), Target(target), material.Material, pass, slice);

        // null = the camera's picture
        public static RenderTargetIdentifier Target(RenderTexture texture) =>
            texture == null ? new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget) : new RenderTargetIdentifier(texture);
    }
}
