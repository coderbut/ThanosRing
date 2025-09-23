#nullable enable // 启用可空引用类型检查，提高代码安全性

// 引入Harmony库，用于运行时修改游戏代码
using HarmonyLib;
// 引入XNA框架，提供游戏开发基础功能（如Rectangle等）
using Microsoft.Xna.Framework;
// 引入星露谷物语模组API
using StardewModdingAPI;
// 引入星露谷物语主游戏命名空间
using StardewValley;
// 引入星露谷物语菜单相关类
using StardewValley.Menus;
// 引入星露谷物语物品对象相关类
using StardewValley.Objects;
// 引入泛型集合类
using System.Collections.Generic;
// 引入LINQ查询功能
using System.Linq;
// 引入基础系统类型
using System;

// 定义递归戒指融合模组的命名空间
namespace RecursiveRingFusion
{
    // 标记这个类包含Harmony补丁
    [HarmonyPatch]
    // 定义锻造补丁类，用于修改游戏的锻造菜单行为
    public class ForgePatch
    {
        // 定义常量：单个戒指中允许的最大戒指数量
        private const int MAX_RINGS_IN_ONE = 4;
        
        // 拦截ForgeMenu的receiveLeftClick方法 - 在点击时检查，避免消耗材料
        // 使用Harmony补丁拦截锻造菜单的左键点击方法
        [HarmonyPatch(typeof(ForgeMenu), "receiveLeftClick")]
        // 使用前缀补丁，在原方法执行前运行
        [HarmonyPrefix]
        // 定义左键点击前缀方法，返回false可以阻止原方法执行
        public static bool ReceiveLeftClick_Prefix(ForgeMenu __instance, int x, int y)
        {
            // 获取模组助手实例，用于反射访问私有字段
            var helper = ModEntry.ModHelper;
            // 获取模组监视器实例，用于日志输出
            var monitor = ModEntry.ModMonitor;
            // 如果助手或监视器为空，则允许正常处理
            if (helper is null || monitor is null) return true;

            // 使用try-catch包装整个逻辑，防止异常导致游戏崩溃
            try
            {
                // 记录点击坐标信息
                monitor.Log($"=== receiveLeftClick called at ({x}, {y}) ===", LogLevel.Info);

                // 尝试获取所有可能的按钮
                // 尝试获取取消锻造按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段unforgeButton
                    var unforgeButton = helper.Reflection.GetField<ClickableComponent>(__instance, "unforgeButton").GetValue();
                    // 记录按钮边界信息
                    monitor.Log($"unforgeButton bounds: {unforgeButton?.bounds}", LogLevel.Info);
                } catch { } // 忽略获取失败的异常

                // 尝试获取确认按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段okButton
                    var okButton = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "okButton").GetValue();
                    // 记录按钮边界信息
                    monitor.Log($"okButton bounds: {okButton?.bounds}", LogLevel.Info);
                } catch { } // 忽略获取失败的异常

                // 尝试获取垃圾桶按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段trashCan
                    var trashCan = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "trashCan").GetValue();
                    // 记录按钮边界信息
                    monitor.Log($"trashCan bounds: {trashCan?.bounds}", LogLevel.Info);
                } catch { } // 忽略获取失败的异常

                // 检查是否有合成按钮相关的字段
                // 尝试获取所有可点击组件列表
                try 
                {
                    // 使用反射获取所有可点击组件的列表
                    var allComponents = helper.Reflection.GetField<List<ClickableComponent>>(__instance, "allClickableComponents").GetValue();
                    // 如果成功获取到组件列表
                    if (allComponents != null)
                    {
                        // 记录找到的组件数量
                        monitor.Log($"Found {allComponents.Count} clickable components:", LogLevel.Info);
                        // 遍历所有组件并记录其信息
                        for (int i = 0; i < allComponents.Count; i++)
                        {
                            // 获取当前组件
                            var comp = allComponents[i];
                            // 记录组件的名称和边界
                            monitor.Log($"  Component {i}: name='{comp.name}', bounds={comp.bounds}", LogLevel.Info);
                        }
                    }
                } catch (Exception ex) { // 捕获并记录获取组件时的异常
                    monitor.Log($"Error getting allClickableComponents: {ex.Message}", LogLevel.Info); 
                }

                // 根据观察到的点击坐标，合成按钮大概在 (430-600, 270-290) 区域
                // 让我们检测这个区域的点击
                // 定义合成按钮的大致区域（宽松检测）
                var craftButtonArea = new Rectangle(430, 270, 170, 20); // 宽松的区域检测
                
                // 如果点击不在合成按钮区域内
                if (!craftButtonArea.Contains(x, y)) 
                {
                    // 记录点击不在合成按钮区域
                    monitor.Log($"Click not in craft button area (430-600, 270-290)", LogLevel.Info);
                    return true; // 不是合成按钮点击，正常处理
                }

                // 记录可能的合成按钮点击
                monitor.Log("=== Potential craft button clicked ===", LogLevel.Info);

                // 获取左侧材料槽中的物品
                var leftItem = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "leftIngredientSpot").GetValue()?.item;
                // 获取右侧材料槽中的物品
                var rightItem = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "rightIngredientSpot").GetValue()?.item;

                // 检查两个物品是否都是戒指，如果不是则允许正常处理
                if (leftItem is not Ring left_ring || rightItem is not Ring right_ring)
                {
                    // 记录不是双戒指组合
                    monitor.Log("Not both rings, allowing normal click", LogLevel.Info);
                    return true;
                }

                // 记录正在检查的戒指信息
                monitor.Log($"Checking rings: {left_ring.Name} (ID: {left_ring.ParentSheetIndex}) + {right_ring.Name} (ID: {right_ring.ParentSheetIndex})", LogLevel.Info);

                // 递归获取所有基础戒指的方法
                // 定义本地函数，用于递归获取戒指中包含的所有基础戒指
                List<Ring> GetAllBaseRings(Ring ring)
                {
                    // 创建基础戒指列表
                    var baseRings = new List<Ring>();
                    // 如果当前戒指是组合戒指
                    if (ring is CombinedRing combinedRing)
                    {
                        // 使用反射获取组合戒指中的子戒指列表
                        var subRings = helper.Reflection.GetField<Netcode.NetList<Ring, Netcode.NetRef<Ring>>>(combinedRing, "combinedRings").GetValue();
                        // 如果成功获取到子戒指列表
                        if (subRings != null)
                        {
                            // 遍历每个子戒指
                            foreach (var subRing in subRings)
                            {
                                // 递归处理每个子戒指，将结果添加到基础戒指列表中
                                baseRings.AddRange(GetAllBaseRings(subRing)); // 递归处理
                            }
                        }
                    }
                    else
                    {
                        // 如果是基础戒指，直接添加到列表中
                        baseRings.Add(ring); // 基础戒指
                    }
                    // 返回所有基础戒指的列表
                    return baseRings;
                }

                // 收集所有戒指（递归展开所有嵌套的CombinedRing）
                // 创建用于存储所有组成戒指的列表
                var allConstituentRings = new List<Ring>();
                
                // 处理左边的戒指
                // 获取左侧戒指的所有基础戒指
                var leftBaseRings = GetAllBaseRings(left_ring);
                // 将左侧的基础戒指添加到总列表中
                allConstituentRings.AddRange(leftBaseRings);
                // 记录左侧戒指展开后的信息
                monitor.Log($"Left ring expanded to {leftBaseRings.Count} base rings: [{string.Join(", ", leftBaseRings.Select(r => r.ParentSheetIndex))}]", LogLevel.Info);

                // 处理右边的戒指
                // 获取右侧戒指的所有基础戒指
                var rightBaseRings = GetAllBaseRings(right_ring);
                // 将右侧的基础戒指添加到总列表中
                allConstituentRings.AddRange(rightBaseRings);
                // 记录右侧戒指展开后的信息
                monitor.Log($"Right ring expanded to {rightBaseRings.Count} base rings: [{string.Join(", ", rightBaseRings.Select(r => r.ParentSheetIndex))}]", LogLevel.Info);

                // 获取所有不同类型的戒指（用于显示信息）
                // 按戒指ID分组，每种类型只保留一个，去除重复
                var distinctRings = allConstituentRings.GroupBy(r => r.ParentSheetIndex).Select(g => g.First()).ToList();
                
                // 记录总的组成戒指数量
                monitor.Log($"Total constituent rings: {allConstituentRings.Count}", LogLevel.Info);
                // 记录不同类型戒指的数量
                monitor.Log($"Distinct ring types: {distinctRings.Count}", LogLevel.Info);
                // 记录所有戒指的ID列表
                monitor.Log($"Ring IDs: [{string.Join(", ", distinctRings.Select(r => r.ParentSheetIndex))}]", LogLevel.Info);

                // 检查是否会超过戒指数量上限
                // 检查总的戒指数量（而不是去重后的类型数量）
                if (allConstituentRings.Count > MAX_RINGS_IN_ONE)
                {
                    // 记录阻止融合的警告信息
                    monitor.Log($"BLOCKING FUSION: Total rings {allConstituentRings.Count} > {MAX_RINGS_IN_ONE}", LogLevel.Warn);
                    // 显示游戏内的红色错误消息
                    Game1.showRedMessage(Game1.content.LoadString("Strings\\UI:Forge_Items_Maxed"));
                    return false; // 阻止点击事件，材料不会被消耗
                }

                // 记录允许戒指融合的信息
                monitor.Log("Ring fusion ALLOWED - proceeding with normal click", LogLevel.Info);
                return true;
            }
            catch (System.Exception ex)
            {
                // 捕获并记录任何异常，防止模组崩溃影响游戏
                monitor.Log($"Recursive Ring Fusion CRASHED: {ex.Message}\n{ex.StackTrace}", LogLevel.Error);
                return true;
            }
        }
        
        // 我们依然需要这个补丁来让UI允许我们自由放置戒指
        // 使用Harmony补丁拦截锻造菜单的合成验证方法
        [HarmonyPatch(typeof(ForgeMenu), "IsValidCraft")]
        // 使用后缀补丁，在原方法执行后运行
        [HarmonyPostfix]
        // 定义合成验证后缀方法，修改原方法的返回值
        public static void IsValidCraft_Postfix(ref bool __result, Item left_item, Item right_item)
        {
            var helper = ModEntry.ModHelper;
            var monitor = ModEntry.ModMonitor;

            // 仅当左右都是戒指时才介入；否则不改动 __result
            if (left_item is Ring leftRing && right_item is Ring rightRing)
            {
                try
                {
                    // 递归展开基础戒指
                    List<Ring> GetAllBaseRings(Ring ring)
                    {
                        var baseRings = new List<Ring>();
                        if (ring is CombinedRing combinedRing)
                        {
                            var subRings = helper?.Reflection.GetField<Netcode.NetList<Ring, Netcode.NetRef<Ring>>>(combinedRing, "combinedRings").GetValue();
                            if (subRings != null)
                            {
                                foreach (var sub in subRings)
                                    baseRings.AddRange(GetAllBaseRings(sub));
                            }
                        }
                        else
                        {
                            baseRings.Add(ring);
                        }
                        return baseRings;
                    }

                    var all = new List<Ring>();
                    all.AddRange(GetAllBaseRings(leftRing));
                    all.AddRange(GetAllBaseRings(rightRing));

                    var distinct = all.GroupBy(r => r.ParentSheetIndex).Select(g => g.First()).ToList();

                    monitor?.Log($"IsValidCraft check: total={all.Count}, distinct={distinct.Count}, limit={MAX_RINGS_IN_ONE}", LogLevel.Debug);

                    if (all.Count > MAX_RINGS_IN_ONE)
                    {
                        __result = false;
                        // Game1.showRedMessage(Game1.content.LoadString("已达合成上限"));
                        monitor?.Log($"BLOCK craft: Total rings {all.Count} > {MAX_RINGS_IN_ONE}", LogLevel.Warn);
                    }
                    else
                    {
                        // 放宽原版限制：只要是戒指+戒指且不超上限，就允许
                        __result = true;
                    }
                }
                catch (Exception ex)
                {
                    // 出错时保守：不阻止，但记录日志
                    monitor?.Log($"IsValidCraft_Postfix error: {ex.Message}", LogLevel.Error);
                }
            }
        }
    }
}