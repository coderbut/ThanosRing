#nullable enable

using HarmonyLib;
using StardewModdingAPI;
using System.Reflection;

namespace RecursiveRingFusion
{
    public class ModEntry : Mod
    {
        public static IModHelper? ModHelper { get; private set; }
        public static IMonitor? ModMonitor { get; private set; }

        public override void Entry(IModHelper helper)
        {
            ModHelper = helper;
            ModMonitor = this.Monitor;

            ModMonitor.Log("ModEntry loaded and services assigned.", LogLevel.Info);

            var harmony = new Harmony(this.ModManifest.UniqueID);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }
    }
}