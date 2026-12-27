// FogSix - volumetric fog for Single Player Tarkov
// Copyright (C) 2026 matsix
//
// This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
// License version 3 as published by the Free Software Foundation. It is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.
// See LICENSE.txt for the full license, or <https://www.gnu.org/licenses/>.

// Game and loader types the shared code uses by one name
global using SPT.Reflection.Patching;
global using FogMaterial = UnityEngine.Material;
global using GameScattering = TOD_Scattering;
global using GameSky = TOD_Sky;
global using GameWeather = EFT.Weather.WeatherController;
global using IndoorBox = EFT.EnvironmentEffect.IndoorTrigger;
global using RainMap = DepthPhotograper;
global using GameScenes = UnityEngine.SceneManagement.SceneManager;
