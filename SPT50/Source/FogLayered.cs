// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace FogSix.Source
{
    // Whether one draw can fill 32 slices of a volume at once (a geometry shader picks the slice), instead of one draw per
    // slice. Unity's documentation does not say so for volumes, so it is proven once, at the first fog of the session: a
    // small volume is filled that way and read back. Only if every slice holds its own number is the fast way used.
    internal static class FogLayered
    {
        public const int Batch = 32;   // = [instance(32)] in the shader's FOG_LAYER_GEOMETRY
        // By name: a bundle from before these passes gives -1 and the slow way stays on.
        public static int PassScatter = -1, PassInteg = -1, PassApplyInteg = -1;

        private const int TestSlices = 40;   // two batches, so the batch offset is proven too
        private const int TestSize = 4;

        private static readonly int IdSliceBase = Shader.PropertyToID("_FogSliceBase");
        private static readonly int IdVolumeParams = Shader.PropertyToID("_FogVolParams");
        private static bool _tested;

        public static bool Ok { get; private set; }

        // Live A/B: false forces one draw per slice even when proven.
        public static bool enabled = true;

        public static void EnsureTested(FogMaterial material)
        {
            if (_tested) return;
            _tested = true;

            PassScatter = material.FindPass("FROXEL_LAYERED");
            PassInteg = material.FindPass("FROXEL_INTEGRATE");
            PassApplyInteg = material.FindPass("FROXEL_APPLYINTEG");
            int passTest = material.FindPass("FROXEL_LAYERTEST");

            string problem;
            if (PassScatter < 0 || PassInteg < 0 || PassApplyInteg < 0 || passTest < 0) problem = "the shader bundle is too old";
            else if (SystemInfo.graphicsShaderLevel < 50) problem = "the graphics card has no shader model 5";
            else problem = Test(material, passTest);

            Ok = problem == null;
            if (Ok) Plugin.MyLog.LogInfo("[FogSix] Layered fog volume verified: one draw per 32 slices.");
            else Plugin.MyLog.LogWarning("[FogSix] Layered fog volume off (" + problem + "): one draw per slice.");
        }

        // null = proven
        private static string Test(FogMaterial material, int passTest)
        {
            RenderTexture volume = null, strip = null;
            CommandBuffer test = null, frame = Graphics.Buffer;
            try
            {
                volume = CreateTarget(TestSize, TextureDimension.Tex3D, TestSlices);
                test = new CommandBuffer();
                test.name = "FogSix Layer Test";
                Graphics.Buffer = test;   // the frame's own way of drawing, only into a buffer that runs at once
                Graphics.SetRenderTarget(volume, 0, CubemapFace.Unknown, -1);
                material.SetVector(IdVolumeParams, new Vector4(0.5f, 200f, TestSlices, 1f));   // the frame sets its own right after
                for (int slice = 0; slice < TestSlices; slice += Batch)
                {
                    EngineCalls.SetPerDraw(material, IdSliceBase, slice);
                    Graphics.Blit(null, material, passTest);
                }
                UnityEngine.Graphics.ExecuteCommandBuffer(test);

                // All slices side by side in a flat texture, the only kind that can be read back at once
                strip = CreateTarget(TestSize * TestSlices, TextureDimension.Tex2D, 1);
                for (int slice = 0; slice < TestSlices; slice++)
                    UnityEngine.Graphics.CopyTexture(volume, slice, 0, 0, 0, TestSize, TestSize, strip, 0, 0, slice * TestSize, 0);
                return Compare(strip);
            }
            catch (Exception exception)
            {
                return exception.Message;
            }
            finally
            {
                Graphics.Buffer = frame;
                test?.Release();
                FogFroxels.DestroyRT(volume);
                FogFroxels.DestroyRT(strip);
            }
        }

        private static RenderTexture CreateTarget(int width, TextureDimension dimension, int slices)
        {
            RenderTexture target = new RenderTexture(width, TestSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            target.name = "FogSix Layer Test";
            target.dimension = dimension;
            target.volumeDepth = slices;
            target.filterMode = FilterMode.Point;
            EngineCalls.Prepare(target);
            return target;
        }

        private static string Compare(RenderTexture strip)
        {
            Texture2D picture = new Texture2D(strip.width, strip.height, TextureFormat.RGBA32, false);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = strip;
            picture.ReadPixels(new Rect(0f, 0f, strip.width, strip.height), 0, 0);
            RenderTexture.active = previous;
            var pixels = picture.GetPixels32();
            UnityEngine.Object.Destroy(picture);

            for (int slice = 0; slice < TestSlices; slice++)
            {
                // the slice's first and last pixel
                int first = pixels[slice * TestSize].r;
                int last = pixels[(TestSize - 1) * TestSlices * TestSize + slice * TestSize + TestSize - 1].r;
                if (first != slice + 1 || last != slice + 1) return "slice " + slice + " holds " + (first - 1);
            }
            return null;
        }
    }
}
