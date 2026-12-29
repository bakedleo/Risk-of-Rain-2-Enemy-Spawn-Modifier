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
        public const string Version = "1.0.0";

        private void Awake()
        {
            SpawnRates.Init(Config, Logger, new Harmony(Guid));
        }
    }
}
