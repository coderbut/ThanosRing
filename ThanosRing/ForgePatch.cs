#nullable enable // 启用可空引用类型检查，提高代码安全性

// 引入Harmony库，用于运行时修改游戏代码
using HarmonyLib;
// 引入XNA框架，提供游戏开发基础功能（如Rectangle等）
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
using Microsoft.Xna.Framework.Input;

// 定义递归戒指融合模组的命名空间
namespace RecursiveRingFusion
{
    // 标记这个类包含Harmony补丁
    [HarmonyPatch]
    // 定义锻造补丁类，用于修改游戏的锻造菜单行为
    public class ForgePatch
    {
        // 读取配置：单个戒指中允许的最大戒指数量（缺省4）
        private static int MaxRingsInOne => ModEntry.Config?.MaxRingsInOne ?? 4;

        // 自定义“拆解”按钮区域（每帧在draw里更新）
        private static Rectangle s_unforgeButtonArea = Rectangle.Empty;
        
        // 拦截ForgeMenu的receiveLeftClick方法 - 处理合成和拆解操作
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
                // 尝试获取所有可能的按钮
                // 尝试获取取消锻造按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段unforgeButton
                    var unforgeButton = helper.Reflection.GetField<ClickableComponent>(__instance, "unforgeButton").GetValue();
                } catch { } // 忽略获取失败的异常

                // 尝试获取确认按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段okButton
                    var okButton = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "okButton").GetValue();
                } catch { } // 忽略获取失败的异常

                // 尝试获取垃圾桶按钮并记录其边界
                try 
                {
                    // 使用反射获取私有字段trashCan
                    var trashCan = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "trashCan").GetValue();
                } catch { } // 忽略获取失败的异常

                // 检查是否有合成按钮相关的字段
                // 尝试获取所有可点击组件列表
                try 
                {
                    // 使用反射获取所有可点击组件的列表
                    var allComponents = helper.Reflection.GetField<List<ClickableComponent>>(__instance, "allClickableComponents").GetValue();
                } catch (Exception ex) { monitor?.Log($"IsValidCraft_Postfix error: {ex.Message}", LogLevel.Error); } // 捕获并记录获取组件时的异常

                

                // 根据观察到的点击坐标，合成按钮大概在 (430-600, 270-290) 区域
                // 让我们检测这个区域的点击
                // 定义合成按钮的大致区域（宽松检测）
                var craftButtonArea = new Rectangle(430, 270, 170, 20); // 宽松的区域检测
                
                // 如果点击不在合成按钮区域内
                if (!craftButtonArea.Contains(x, y)) 
                {
                    return true; // 不是合成按钮点击，正常处理
                }

                // 获取左侧材料槽中的物品
                var leftItem = helper!.Reflection.GetField<ClickableTextureComponent>(__instance, "leftIngredientSpot").GetValue()?.item;
                // 获取右侧材料槽中的物品
                var rightItem = helper!.Reflection.GetField<ClickableTextureComponent>(__instance, "rightIngredientSpot").GetValue()?.item;

                // 添加调试信息



                

                // 检查两个物品是否都是戒指，如果不是则允许正常处理
                if (leftItem is not Ring left_ring || rightItem is not Ring right_ring)
                {
                    return true;
                }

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

                // 处理右边的戒指
                // 获取右侧戒指的所有基础戒指
                var rightBaseRings = GetAllBaseRings(right_ring);
                // 将右侧的基础戒指添加到总列表中
                allConstituentRings.AddRange(rightBaseRings);

                // 获取所有不同类型的戒指（用于显示信息）
                // 按戒指ID分组，每种类型只保留一个，去除重复
                var distinctRings = allConstituentRings.GroupBy(r => r.ParentSheetIndex).Select(g => g.First()).ToList();

                // 检查是否会超过戒指数量上限
                // 检查总的戒指数量（而不是去重后的类型数量）
                if (allConstituentRings.Count > MaxRingsInOne)
                {
                    // 显示游戏内的红色错误消息
                    Game1.showRedMessage(Game1.content.LoadString("Strings\\UI:Forge_Items_Maxed"));
                    return false; // 阻止点击事件，材料不会被消耗
                }

                return true;
            }
            catch (System.Exception)
            {
                // 捕获并记录任何异常，防止模组崩溃影响游戏

                return true;
            }
        }
        
        // 在锻造界面绘制自定义“拆解”按钮
        [HarmonyPatch(typeof(ForgeMenu), "draw")]
        [HarmonyPostfix]
        public static void Draw_UnforgeButton_Postfix(ForgeMenu __instance, SpriteBatch b)
        {
            // 不绘制任何内容
            s_unforgeButtonArea = Rectangle.Empty;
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


                    if (all.Count > MaxRingsInOne)
                    {
                        __result = false;
                        // Game1.showRedMessage(Game1.content.LoadString("已达合成上限"));
                    }
                    else
                    {
                        // 放宽原版限制：只要是戒指+戒指且不超上限，就允许
                        __result = true;
                    }
                }
                catch (Exception)
                {
                    // 出错时保守：不阻止，但记录日志

                }
            }
        }



        // 在锻造结果生成后重命名合成戒指
        [HarmonyPatch(typeof(ForgeMenu), "CraftItem")]
        [HarmonyPostfix]
        public static void CraftItem_Postfix(ForgeMenu __instance, Item left_item, Item right_item, bool forReal, ref Item __result)
        {
            var helper = ModEntry.ModHelper;
            var monitor = ModEntry.ModMonitor;
            if (helper is null || __result is not CombinedRing resultRing) return;

            try
            {
                // 递归获取所有基础戒指
                List<Ring> GetAllBaseRings(Ring ring)
                {
                    var list = new List<Ring>();
                    if (ring is CombinedRing cr)
                    {
                        var subs = helper.Reflection.GetField<Netcode.NetList<Ring, Netcode.NetRef<Ring>>>(cr, "combinedRings").GetValue();
                        if (subs != null)
                        {
                            foreach (var r in subs)
                                list.AddRange(GetAllBaseRings(r));
                        }
                    }
                    else
                    {
                        list.Add(ring);
                    }
                    return list;
                }

                var baseRings = GetAllBaseRings(resultRing);
                var names = baseRings
                    .Select(r => string.IsNullOrWhiteSpace(r.DisplayName) ? r.Name : r.DisplayName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct()
                    .ToList();

                string newName;
                if (names.Count <= 3)
                    newName = $"融合戒指({string.Join(" + ", names)})";
                else
                    newName = $"融合戒指({names[0]} 等{names.Count}种)";

                // 同步到modData，供显示名 getter 使用
                try { resultRing.modData["RecursiveRingFusion.CustomName"] = newName; } catch {}

                bool renamed = false;

                // 优先：尝试设置 NetString displayName
                try
                {
                    var netDisplayName = helper.Reflection.GetField<Netcode.NetString>(resultRing, "displayName").GetValue();
                    if (!(netDisplayName is null))
                    {
                        netDisplayName.Value = newName;
                        renamed = true;
                    }
                }
                catch { /* 忽略，进入回退 */ }

                // 回退：尝试设置 name 字段
                if (!renamed)
                {
                    try
                    {
                        var nameField = helper.Reflection.GetField<string>(resultRing, "name");
                        nameField.SetValue(newName);
                        renamed = true;
                    }
                    catch { /* 两种方式都失败则保持原名 */ }
                }

                if (renamed)
                {
                    // 保留成功重命名但不打印日志
                }
            }
            catch (Exception)
            {

            }
        }

        // Ring.DisplayName 后缀补丁：若是 CombinedRing 且存在自定义名则覆盖
        [HarmonyPatch(typeof(Ring), nameof(Ring.DisplayName), MethodType.Getter)]
        [HarmonyPostfix]
        public static void Ring_DisplayName_Postfix(Ring __instance, ref string __result)
        {
            try
            {
                if (__instance is CombinedRing cr &&
                    cr.modData != null &&
                    cr.modData.TryGetValue("RecursiveRingFusion.CustomName", out var custom) &&
                    !string.IsNullOrWhiteSpace(custom))
                {
                    __result = custom;
                }
            }
            catch
            {
                // 安全失败：保持原值
            }
        }


    }
}