using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RoR2;
using UnityEngine;

namespace EnemySpawnModifier
{
    public static class SpawnRates
    {
        private const string RateSection = "Spawn Rates";

        private static ConfigEntry<float> drizzle;
        private static ConfigEntry<float> rainstorm;
        private static ConfigEntry<float> monsoon;
        private static ConfigEntry<float> eclipse;
        private static ConfigEntry<float> other;
        private static ConfigEntry<bool> affectStageStart;
        private static ManualLogSource log;

        public static void Init(ConfigFile config, ManualLogSource logger, Harmony harmony)
        {
            log = logger;
            drizzle = BindRate(config, "Drizzle", "Drizzle");
            rainstorm = BindRate(config, "Rainstorm", "Rainstorm");
            monsoon = BindRate(config, "Monsoon", "Monsoon");
            eclipse = BindRate(config, "Eclipse", "Eclipse (all levels)");
            other = BindRate(config, "Other", "difficulties added by other mods");
            affectStageStart = config.Bind("General", "Affect Stage Start", true,
                "Also apply the spawn rate to the enemies already on the map when a stage begins.");

            // Patched separately so a game update that breaks one leaves the other working.
            TryPatch(harmony, typeof(OngoingSpawnsPatch));
            TryPatch(harmony, typeof(StageStartPatch));
        }

        private static ConfigEntry<float> BindRate(ConfigFile config, string key, string label)
        {
            return config.Bind(RateSection, key, 1f, new ConfigDescription(
                "Enemy spawn budget multiplier on " + label + ". 1 = normal, 2 = double, 0.5 = half, 0 = none.",
                new AcceptableValueRange<float>(0f, 10f)));
        }

        private static void TryPatch(Harmony harmony, Type patch)
        {
            try
            {
                harmony.CreateClassProcessor(patch).Patch();
            }
            catch (Exception e)
            {
                log.LogError(patch.Name + " could not be applied. The game may have updated. " + e);
            }
        }

        public static float CurrentRate()
        {
            Run run = Run.instance;
            if (!run)
            {
                return 1f;
            }

            DifficultyIndex difficulty = run.selectedDifficulty;
            switch (difficulty)
            {
                case DifficultyIndex.Easy: return drizzle.Value;
                case DifficultyIndex.Normal: return rainstorm.Value;
                case DifficultyIndex.Hard: return monsoon.Value;
            }

            bool isEclipse = difficulty >= DifficultyIndex.Eclipse1 && difficulty <= DifficultyIndex.Eclipse8;
            return isEclipse ? eclipse.Value : other.Value;
        }

        // Combat directors earn credits over time and spend them on enemies.
        [HarmonyPatch(typeof(CombatDirector.DirectorMoneyWave), nameof(CombatDirector.DirectorMoneyWave.Update))]
        private static class OngoingSpawnsPatch
        {
            private static void Postfix(ref float __result)
            {
                __result *= CurrentRate();
            }
        }

        // The scene director spends a one-off budget on enemies when a stage loads.
        [HarmonyPatch(typeof(SceneDirector), nameof(SceneDirector.PopulateScene))]
        private static class StageStartPatch
        {
            private static void Prefix(SceneDirector __instance)
            {
                float rate = CurrentRate();
                if (affectStageStart.Value)
                {
                    __instance.monsterCredit = Mathf.RoundToInt(__instance.monsterCredit * rate);
                }

                if (Run.instance)
                {
                    log.LogInfo("Stage loaded on difficulty " + Run.instance.selectedDifficulty + ", spawn rate x" + rate);
                }
            }
        }
    }
}
