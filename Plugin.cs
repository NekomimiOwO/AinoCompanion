using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace ElsaPetMod
{
    [BepInPlugin(MODGUID, MODNAME, MODVERSION)]
    [BepInDependency("GenshinImpactOverhaul", "2.0.5")]
    [BepInDependency("nickklmao.menulib", "2.6.3")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string MODGUID = "com.neko3004.aichancompanion";
        public const string MODNAME = "Ai-Chan Companion";
        public const string MODVERSION = "1.0.7";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        public static bool IsPetAlive = true;

        private Harmony harmony;

        public enum LogCategory
        {
            AiNet,
            AiInteract,
            AiSystem
        }

        public static void LogDebug(LogCategory category, string message)
        {
            if (PetSettings.EnableDebugLogs != null && PetSettings.EnableDebugLogs.Value)
            {
                Log.LogInfo($"[{category}] {message}");
            }
        }

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            // CORREÇÃO: Anexando o Profiler diretamente ao Plugin. Assim ele nunca será destruído!
            gameObject.AddComponent<PetNetworkProfiler>();

            PetSettings.Initialize(Config);

            harmony = new Harmony(MODGUID);

            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                GenshinEmojiCompatibility.Apply(harmony);
                Log.LogInfo($"{MODNAME} v{MODVERSION} loaded successfully, yay! take good care of me! >.<");
            }
            catch (System.Exception ex)
            {
                Log.LogError($"[AiSystem] Failed to apply patches: {ex}");
            }
        }
    }
}
