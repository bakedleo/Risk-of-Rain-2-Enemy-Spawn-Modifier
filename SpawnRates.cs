using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using RoR2;
using UnityEngine;

namespace EnemySpawnModifier
{
    // Multiplies the number of monsters, not the credits the game buys them with. Extra copies are
    // free to the director, so it keeps choosing the same monsters and elites it normally would.
    public static class SpawnRates
    {
        private const string RateSection = "Spawn Rates";
        private const float MaxRate = 10f;
        private const int MaxFailedPlacements = 5;

        private static ConfigEntry<float> drizzle;
        private static ConfigEntry<float> rainstorm;
        private static ConfigEntry<float> monsoon;
        private static ConfigEntry<float> eclipse;
        private static ConfigEntry<float> other;
        private static ConfigEntry<bool> affectStageStart;
        private static ManualLogSource log;

        private static readonly HashSet<CombatDirector> bossDirectors = new HashSet<CombatDirector>();

        // Fractions of a monster still to be spawned, so 1.5 gives exactly 3 monsters for every 2.
        private static float owed;
        private static bool populatingStage;
        // The director whose spawns are being multiplied right now, if any.
        private static CombatDirector scaledDirector;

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

            try
            {
                harmony.CreateClassProcessor(typeof(StagePatch)).Patch();
                harmony.CreateClassProcessor(typeof(BossPatch)).Patch();
                harmony.CreateClassProcessor(typeof(SpawnPatch)).Patch();
                // Last, because the other patches do nothing until this one is in place.
                harmony.CreateClassProcessor(typeof(AttemptPatch)).Patch();
            }
            catch (Exception e)
            {
                log.LogError("Spawn rates are off. The game may have updated. " + e);
            }
        }

        private static ConfigEntry<float> BindRate(ConfigFile config, string key, string label)
        {
            return config.Bind(RateSection, key, 1f, new ConfigDescription(
                "Monster count multiplier on " + label + ". 1 = normal, 2 = twice as many, 0.5 = half, 0 = none.",
                new AcceptableValueRange<float>(0f, MaxRate)));
        }

        public static float CurrentRate()
        {
            Run run = Run.instance;
            if (!run)
            {
                return 1f;
            }

            return EntryFor(run.selectedDifficulty).Value;
        }

        public static bool IsEclipse(DifficultyIndex difficulty)
        {
            return difficulty >= DifficultyIndex.Eclipse1 && difficulty <= DifficultyIndex.Eclipse8;
        }

        public static ConfigEntry<float> EntryFor(DifficultyIndex difficulty)
        {
            switch (difficulty)
            {
                case DifficultyIndex.Easy: return drizzle;
                case DifficultyIndex.Normal: return rainstorm;
                case DifficultyIndex.Hard: return monsoon;
                default: return IsEclipse(difficulty) ? eclipse : other;
            }
        }

        // The next value up or down for the lobby buttons, in steps that get bigger with the rate.
        public static float NextRate(float rate, int direction)
        {
            bool up = direction > 0;
            float step = rate < 2f || (rate == 2f && !up) ? 0.25f : rate < 4f || (rate == 4f && !up) ? 0.5f : 1f;
            float steps = rate / step;
            float next = up ? Mathf.Floor(steps + 0.001f) + 1f : Mathf.Ceil(steps - 0.001f) - 1f;
            return Mathf.Clamp(next * step, 0f, MaxRate);
        }

        internal static void LogError(string message)
        {
            log.LogError(message);
        }

        private static bool ShouldScale(CombatDirector director)
        {
            if (populatingStage && !affectStageStart.Value)
            {
                return false;
            }

            // Combat shrines and scripted fights track their monsters in a squad.
            if (director.combatSquad || Run.instance is InfiniteTowerRun)
            {
                return false;
            }

            return !bossDirectors.Contains(director) && !director.GetComponentInParent<HalcyoniteShrineInteractable>();
        }

        private static bool AtCap(CombatDirector director)
        {
            TeamDef team = TeamCatalog.GetTeamDef(director.teamIndex);
            return !director.ignoreTeamSizeLimit && team != null
                && TeamComponent.GetTeamMembers(director.teamIndex).Count >= team.softCharacterLimit;
        }

        [HarmonyPatch(typeof(SceneDirector), nameof(SceneDirector.PopulateScene))]
        private static class StagePatch
        {
            private static void Prefix()
            {
                owed = 0f;
                bossDirectors.Clear();
                populatingStage = true;
                if (Run.instance)
                {
                    log.LogInfo("Stage loaded on difficulty " + Run.instance.selectedDifficulty
                        + ", monster count x" + CurrentRate());
                }
            }

            private static void Finalizer()
            {
                populatingStage = false;
            }
        }

        [HarmonyPatch(typeof(CombatDirector), nameof(CombatDirector.SetNextSpawnAsBoss))]
        private static class BossPatch
        {
            private static void Prefix(CombatDirector __instance)
            {
                bossDirectors.Add(__instance);
            }
        }

        // One attempt by a director to buy a monster. The game's cap on living monsters is scaled only
        // while this runs, so nothing else that uses the cap is affected.
        [HarmonyPatch(typeof(CombatDirector), nameof(CombatDirector.AttemptSpawnOnTarget))]
        private static class AttemptPatch
        {
            private static void Prefix(CombatDirector __instance, out int __state)
            {
                __state = -1;
                float rate = CurrentRate();
                if (rate == 1f || !ShouldScale(__instance))
                {
                    return;
                }

                scaledDirector = __instance;
                TeamDef team = TeamCatalog.GetTeamDef(__instance.teamIndex);
                if (team != null)
                {
                    __state = team.softCharacterLimit;
                    team.softCharacterLimit = Mathf.CeilToInt(__state * rate);
                }
            }

            private static void Finalizer(CombatDirector __instance, int __state)
            {
                scaledDirector = null;
                if (__state >= 0)
                {
                    TeamCatalog.GetTeamDef(__instance.teamIndex).softCharacterLimit = __state;
                }
            }
        }

        [HarmonyPatch(typeof(CombatDirector), nameof(CombatDirector.Spawn), typeof(SpawnCard), typeof(EliteDef),
            typeof(Transform), typeof(DirectorCore.MonsterSpawnDistance), typeof(bool), typeof(float),
            typeof(DirectorPlacementRule.PlacementMode), typeof(bool))]
        private static class SpawnPatch
        {
            // __state is how many monsters this spawn should become, or -1 to leave it alone.
            private static bool Prefix(CombatDirector __instance, ref bool __result, out int __state)
            {
                __state = -1;
                if (!ReferenceEquals(scaledDirector, __instance))
                {
                    return true;
                }

                float due = owed + CurrentRate();
                __state = Mathf.FloorToInt(due + 0.0001f);
                if (__state > 0)
                {
                    return true;
                }

                // Report success so the director pays for the monster and moves on.
                owed = due;
                __result = true;
                return false;
            }

            private static void Postfix(CombatDirector __instance, bool __result, int __state, SpawnCard spawnCard,
                EliteDef eliteDef, Transform spawnTarget, DirectorCore.MonsterSpawnDistance spawnDistance,
                bool preventOverhead, float valueMultiplier, DirectorPlacementRule.PlacementMode placementMode,
                bool singleScaledBoss)
            {
                if (__state < 1 || !__result)
                {
                    return;
                }

                // An exact position would stack the copies inside each other.
                if (placementMode == DirectorPlacementRule.PlacementMode.Direct
                    || placementMode == DirectorPlacementRule.PlacementMode.DirectWithoutRandomRotation)
                {
                    placementMode = DirectorPlacementRule.PlacementMode.NearestNode;
                }

                owed += CurrentRate() - 1f;
                int copies = __state - 1;
                int failures = 0;

                // Cleared so the copies are not multiplied themselves.
                scaledDirector = null;
                try
                {
                    while (copies > 0 && failures < MaxFailedPlacements && !AtCap(__instance))
                    {
                        if (__instance.Spawn(spawnCard, eliteDef, spawnTarget, spawnDistance, preventOverhead,
                            valueMultiplier, placementMode, singleScaledBoss))
                        {
                            copies--;
                            owed -= 1f;
                        }
                        else
                        {
                            failures++;
                        }
                    }

                    // Copies with no free spot are owed to the next spawn. Copies over the cap are dropped.
                    if (AtCap(__instance))
                    {
                        owed -= copies;
                    }
                }
                finally
                {
                    scaledDirector = __instance;
                }
            }
        }
    }
}
