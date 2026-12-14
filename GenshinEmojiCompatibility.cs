using System.Linq;
using BepInEx.Bootstrap;
using GenshinImpactOverhaulRepo;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ElsaPetMod
{
    internal static class GenshinEmojiCompatibility
    {
        internal static void Apply(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.TryGetValue("GenshinImpactOverhaul", out var overhaul) ||
                overhaul.Metadata.Version != new System.Version(2, 0, 5) ||
                AccessTools.DeclaredField(typeof(TMP_Asset), "material") != null)
                return;

            var legacyPatchType = typeof(GenshinImpactOverhaul).Assembly.GetType("GenshinImpactOverhaulRepo.EmojiPatch");
            if (legacyPatchType == null)
                return;

            var extractionStart = AccessTools.DeclaredMethod(typeof(ExtractionPoint), "Start");
            var legacyPostfix = AccessTools.DeclaredMethod(legacyPatchType, "ReplaceEmojis");
            if (extractionStart == null || legacyPostfix == null ||
                Harmony.GetPatchInfo(extractionStart)?.Postfixes.Any(patch => patch.PatchMethod == legacyPostfix) != true)
            {
                return;
            }

            harmony.Unpatch(extractionStart, legacyPostfix);
            harmony.Patch(extractionStart, postfix: new HarmonyMethod(typeof(GenshinEmojiCompatibility), nameof(ApplyDoriEmojis)));
            Plugin.Log.LogInfo("[AiSystem] Adapted Genshin Overhaul's extraction emojis to this TextMeshPro version.");
        }

        private static void ApplyDoriEmojis(ExtractionPoint __instance)
        {
            if (GenshinImpactOverhaul.DoriEmojiReplacement?.Value != true)
                return;

            TextMeshPro screen = __instance.emojiScreen;
            Texture2D texture = GenshinImpactOverhaul.DoriEmojis;
            TMP_SpriteAsset spriteAsset = screen != null ? screen.spriteAsset : null;
            if (spriteAsset == null || texture == null)
                return;

            spriteAsset.spriteSheet = texture;
            Material material = spriteAsset.material;
            if (material != null && material.HasProperty("_albedo"))
                material.SetTexture("_albedo", texture);

            Transform originalOverlay = screen.transform.parent?.Find("Grossup");
            if (originalOverlay != null && originalOverlay.TryGetComponent(out MeshFilter mesh))
                Object.Destroy(mesh);
        }
    }
}
