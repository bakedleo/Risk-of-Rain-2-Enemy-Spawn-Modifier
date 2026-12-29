using System;
using BepInEx;
using HarmonyLib;

namespace EnemySpawnModifier
{
    // Changing the GUID renames the config file and resets everyone's settings.
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.enemyspawnmodifier.plugin";
        public const string Name = "EnemySpawnModifier";
        public const string Version = "1.1.0";

        private void Awake()
        {
            Harmony harmony = new Harmony(Guid);
            SpawnRates.Init(Config, Logger, harmony);
            try
            {
                harmony.CreateClassProcessor(typeof(LobbyControl.ViewerPatch)).Patch();
            }
            catch (Exception e)
            {
                Logger.LogError("The lobby setting is off. The game may have updated. " + e);
            }
        }
    }
}
