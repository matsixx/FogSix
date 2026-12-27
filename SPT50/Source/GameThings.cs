// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

using EFT.EnvironmentEffect;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FogSix.Source
{
    // What the shared code reads from the game, under the names it has there. 4.1 has a class of the game's for each
    // (SPT41\GameTypes.cs), this game keeps the same values elsewhere.

    // 4.1's WeatherController; none without weather
    internal sealed class GameWeather
    {
        private static readonly GameWeather Now = new GameWeather();
        public static GameWeather Instance => FogSky.HasWeather ? Now : null;

        public GameWeather WeatherCurve => this;
        public float Fog => FogSky.WeatherFog;
        public float Cloudiness => FogSky.Cloudiness;
        public Vector2 Wind => FogSky.Wind;
    }

    // 4.1's TOD_Sky
    internal sealed class GameSky
    {
        // This game's moon light is black whenever clouds or fog hide the moon, so in fog always.
        private static readonly Color MoonGlowColor = new Color { r = 0.07f, g = 0.1f, b = 0.15f, a = 1f };

        public Vector3 LocalSunDirection => FogSky.SunDirection;   // only its height is used: the same in both
        public Vector3 SunDirection => FogSky.SunDirection;
        public Vector3 MoonDirection => FogSky.MoonDirection;
        public Color SunSkyColor => FogSky.SunSkyColor;
        public Color MoonSkyColor => FogSky.MoonSkyColor;
        public Color SunLightColor => FogSky.SunLightColor;
        public Color MoonLightColor => MoonGlowColor;
        public Light Sun => FogSky.Sun;                            // also the moon's light at night
    }

    // 4.1's TOD_Scattering: the game's own fog of one camera
    internal sealed class GameScattering
    {
        private static readonly GameSky Now = new GameSky();

        public Camera Camera;
        public float HeightFalloff, ZeroLevel;
        public bool FromLevelSettings => false;
        public GameSky Sky => FogSky.HasSky ? Now : null;
    }

    // 4.1's DepthPhotograper; none until the game has drawn its rain map. Without one the shader would read garbage.
    internal sealed class RainMap
    {
        private static readonly int IdMap = Shader.PropertyToID("_WeatherDepthMap");
        private static readonly int IdScale = Shader.PropertyToID("_MapScale");   // only known once the map is drawn
        private static readonly RainMap Drawn = new RainMap();

        public static RainMap Instance => Shader.GetGlobalTexture(IdMap) != null && Shader.GetGlobalVector(IdScale).x > 0f ? Drawn : null;
    }

    // The game's IndoorTrigger with its world bounds. They never move, so distances need no calls into the game.
    internal sealed class IndoorBox
    {
        private readonly IndoorTrigger _trigger;

        public Bounds Bounds { get; private set; }
        public Transform transform => _trigger.transform;

        public IndoorBox(IndoorTrigger trigger)
        {
            _trigger = trigger;
            Bounds = trigger.Bounds;
        }

        public void Reinit()
        {
            _trigger.Reinit();
            Bounds = _trigger.Bounds;
        }

        // As Unity's: a box that was destroyed with its map equals null.
        public static bool operator ==(IndoorBox a, IndoorBox b) => IsGone(a) ? IsGone(b) : ReferenceEquals(a, b);
        public static bool operator !=(IndoorBox a, IndoorBox b) => !(a == b);
        private static bool IsGone(IndoorBox box) => ReferenceEquals(box, null) || EngineCalls.Gone(box._trigger);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => base.GetHashCode();
    }

    // SceneManager, as far as FogSix needs it: a scene's handle is no plain number here
    internal static class GameScenes
    {
        internal readonly struct ActiveScene
        {
            public readonly int handle;
            public ActiveScene(int handle) { this.handle = handle; }
        }

        public static ActiveScene GetActiveScene() => new ActiveScene(SceneManager.GetActiveScene().handle.GetHashCode());
    }
}
