// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using EFT.Weather;
using RenderStackStructure.Core;
using RenderStackStructure.PbrSkyStructure;
using UnityEngine;

namespace FogSix.Source
{
    // The game's weather and sky, read once a frame.
    internal static class FogSky
    {
        // The value the game's own fog and the bots' vision follow
        public static float WeatherFog { get; private set; }
        public static float Cloudiness { get; private set; }   // -1..1
        public static Vector2 Wind { get; private set; }
        public static bool HasWeather { get; private set; }

        public static bool HasSky { get; private set; }
        public static Vector3 SunDirection { get; private set; }    // world space, toward it
        public static Vector3 MoonDirection { get; private set; }
        public static Color SunSkyColor { get; private set; }
        public static Color MoonSkyColor { get; private set; }
        public static Color SunLightColor { get; private set; }
        public static Light Sun { get; private set; }               // also the moon's light at night

        private static RenderStack _renderStack;
        private static PbrSky _sky;
        private static int _frame = -1;

        public static void Update()
        {
            if (Time.frameCount == _frame) return;
            _frame = Time.frameCount;
            ReadWeather();
            ReadSky();
        }

        private static void ReadWeather()
        {
            IWeatherController controller = WeatherController.Instance;
            IWeatherCurve curve = controller?.WeatherCurve;
            HasWeather = curve != null;
            WeatherFog = HasWeather ? curve.Fog : 0f;
            Cloudiness = HasWeather ? curve.Cloudiness : -1f;
            Wind = HasWeather ? curve.Wind : default;
        }

        private static void ReadSky()
        {
            FindSky();
            HasSky = _sky != null;
            Sun = HasSky ? _sky.Sun : null;
            if (!HasSky) return;

            SunDirection = _sky.SunDirection;
            MoonDirection = _sky.MoonDirection;
            ColorValues colors = _sky._colorValues;
            SunSkyColor = colors.SunSkyColor;
            MoonSkyColor = colors.MoonSkyColor;
            SunLightColor = colors.SunLightColor;
        }

        // One render stack per map; it keeps the same sky for its whole life.
        private static void FindSky()
        {
            RenderStack renderStack = RenderStackInstance.Instance;
            if (renderStack != null && _renderStack != null && renderStack.Pointer == _renderStack.Pointer) return;
            _renderStack = renderStack;
            _sky = null;
            if (renderStack == null) return;

            var features = renderStack._features._features;
            for (int index = 0; index < features.Count && _sky == null; index++)
                _sky = features[index].TryCast<PbrSky>();
        }
    }
}
