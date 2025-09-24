#nullable enable
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using System;

namespace RecursiveRingFusion
{

    public class ModEntry : Mod
    {
        public static IModHelper ModHelper { get; private set; } = null!;
        public static IMonitor ModMonitor { get; private set; } = null!;
        public static ModConfig Config { get; set; } = new ModConfig();

        public override void Entry(IModHelper helper)
        {
            ModHelper = helper;
            ModMonitor = Monitor;

            // 读取配置
            Config = helper.ReadConfig<ModConfig>();

            // 应用 Harmony 补丁
            var harmony = new Harmony(this.ModManifest.UniqueID);
            harmony.PatchAll();

            // 改为等到 GameLaunched 事件后再注册第三方 API（如 GMCM）
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        }

        // 兼容性 Clamp（若目标框架没有 Math.Clamp）
        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);

        private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
        {
            // 在所有模组初始化完成后注册 GMCM
            RegisterGMCM(ModHelper);
        }

        private void RegisterGMCM(IModHelper helper)
        {
            var api = helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (api == null)
                return;

            api.Register(
                this.ModManifest,
                reset: () => Config = new ModConfig(),
                save: () => helper.WriteConfig(Config),
                titleScreenOnly: false
            );

            api.AddNumberOption(
                this.ModManifest,
                getValue: () => Config.MaxRingsInOne,
                setValue: v => Config.MaxRingsInOne = Clamp(v, 1, 10),
                name: () => "单个组合戒指的最大戒指数量",
                tooltip: () => "超过该数量将禁止合成；更改后即时生效。",
                min: 1,
                max: 10,
                interval: 1,
                fieldId: "MaxRingsInOne"
            );
        }
    }

    // GMCM API（软依赖接口，无需添加硬依赖）
    public interface IGenericModConfigMenuApi
    {
        // GMCM 1.15：增加了 titleScreenOnly 参数
        void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);

        // 使用 Func<string> 以支持本地化/动态文本；范围参数为可空
        void AddNumberOption(
            IManifest mod,
            Func<int> getValue,
            Action<int> setValue,
            Func<string> name,
            Func<string>? tooltip = null,
            int? min = null,
            int? max = null,
            int? interval = null,
            string? fieldId = null
        );
    }
}