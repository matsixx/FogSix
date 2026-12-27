// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using System;

namespace FogSix.Source
{
    // Unity's Mathf in plain C#: from a plugin, every UnityEngine.Mathf function is a call into the game (slow in a loop, and
    // not allowed on a worker thread).
    internal static class Mathf
    {
        public const float Deg2Rad = MathF.PI / 180f, Epsilon = float.Epsilon;

        public static float Abs(float value) => MathF.Abs(value);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Exp(float power) => MathF.Exp(power);
        public static float Log(float value) => MathF.Log(value);
        public static float Cos(float angle) => MathF.Cos(angle);
        public static int FloorToInt(float value) => (int)MathF.Floor(value);
        public static int CeilToInt(float value) => (int)MathF.Ceiling(value);
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        public static float Clamp(float value, float least, float most) => value < least ? least : value > most ? most : value;
        public static int Clamp(int value, int least, int most) => value < least ? least : value > most ? most : value;
        public static float Lerp(float from, float to, float share) => from + (to - from) * Clamp01(share);
        public static float InverseLerp(float from, float to, float value) => from != to ? Clamp01((value - from) / (to - from)) : 0f;
        public static float Repeat(float value, float length) => Clamp(value - MathF.Floor(value / length) * length, 0f, length);
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), Epsilon * 8f);
    }
}
