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



                // 检查是否是拆解操作（只有左侧有组合戒指，右侧为空）
                if (leftItem is CombinedRing combinedRing && rightItem == null)
                {

                    // 直接执行拆解并阻止原方法
                    return HandleRingDisassembly(__instance, combinedRing, helper!.Reflection, monitor!);
                }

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
            try
            {
                // 顶部空白区域居中显示提示文本
                int padding = 16;
                int maxWidth = 360;
                int x = __instance.xPositionOnScreen + (__instance.width - maxWidth) / 2;
                int y = __instance.yPositionOnScreen + padding;

                // 提示文本
                string hint = "将组合戒指放入左侧，按C键拆解";

                // 绘制一个浅色背景框以提升可读性（可选）
                var textSize = Game1.dialogueFont.MeasureString(hint);
                int boxW = Math.Min(maxWidth, (int)textSize.X + 24);
                int boxH = (int)textSize.Y + 20;

                IClickableMenu.drawTextureBox(
                    b,
                    Game1.menuTexture,
                    new Rectangle(0, 256, 60, 60),
                    x,
                    y,
                    boxW,
                    boxH,
                    Color.White * 0.85f,
                    1f,
                    drawShadow: false
                );

                // 文本位置
                var textPos = new Vector2(
                    x + (boxW - textSize.X) / 2f,
                    y + (boxH - textSize.Y) / 2f + 2f
                );

                Utility.drawTextWithShadow(b, hint, Game1.dialogueFont, textPos, Color.LightYellow);

                // 不再绘制按钮，也不响应点击
                s_unforgeButtonArea = Rectangle.Empty;
            }
            catch
            {
                s_unforgeButtonArea = Rectangle.Empty;
            }
        }

        // 键盘输入：按 C 键触发拆解
        [HarmonyPatch(typeof(ForgeMenu), "receiveKeyPress")]
        [HarmonyPrefix]
        public static bool ReceiveKeyPress_Prefix(ForgeMenu __instance, Keys key)
        {
            var helper = ModEntry.ModHelper;
            if (helper is null) return true;
            try
            {
                if (key == Keys.C)
                {
                    var leftSpot = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "leftIngredientSpot").GetValue();
                    var rightSpot = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "rightIngredientSpot").GetValue();

                    var leftItem = leftSpot?.item;
                    var rightItem = rightSpot?.item;

                    if (leftItem is CombinedRing combined && rightItem == null)
                    {
                        // 标记拆解，并直接调用 CraftItem(forReal: true)
                        shouldDisassemble = true;

                        var craftMethod = helper.Reflection.GetMethod(__instance, "CraftItem");
                        craftMethod.Invoke(leftItem, rightItem, true);

                        return false; // 拦截原输入处理
                    }
                    else
                    {
                        Game1.showRedMessage("左槽需为组合戒指且右槽为空，才能拆解");
                        return false; // 消耗按键事件
                    }
                }
            }
            catch
            {
                // 失败时不影响原流程
            }

            return true;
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

            // 检查是否是拆解操作（只有左侧有组合戒指，右侧为空）
            if (left_item is CombinedRing && right_item == null)
            {
                __result = true; // 允许拆解操作
                return;
            }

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

        // 添加一个静态变量来跟踪是否应该执行拆解
        private static bool shouldDisassemble = false;
        
        // 拦截锻造结果生成，处理拆解操作
        [HarmonyPatch(typeof(ForgeMenu), "CraftItem")]
        [HarmonyPrefix]
        public static bool CraftItem_Prefix(ForgeMenu __instance, Item left_item, Item right_item, bool forReal, ref Item __result)
        {
            var helper = ModEntry.ModHelper;
            var monitor = ModEntry.ModMonitor;
            
            if (helper is null || monitor is null) return true;

            try
            {
                // 只有在明确标记为拆解操作时才执行拆解
                if (left_item is CombinedRing combinedRing && right_item == null && forReal && shouldDisassemble)
                {

                    
                    // 重置拆解标记
                    shouldDisassemble = false;
                    
                    // 清空左侧槽位，避免重复拆解
                    var leftSpot = helper.Reflection.GetField<ClickableTextureComponent>(__instance, "leftIngredientSpot").GetValue();
                    if (leftSpot != null)
                    {
                        leftSpot.item = null;
                    }
                    
                    // 获取组合戒指中的所有基础戒指
                    var subRings = helper.Reflection.GetField<Netcode.NetList<Ring, Netcode.NetRef<Ring>>>(combinedRing, "combinedRings").GetValue();
                    if (subRings == null || subRings.Count == 0)
                    {
                        Game1.showRedMessage("此戒指无法拆解");
                        __result = null!;
                        return false;
                    }



                    // 创建基础戒指的副本列表
                    var baseRings = new List<Ring>();
                    foreach (var ring in subRings)
                    {
                        var newRing = (Ring)ring.getOne();
                        baseRings.Add(newRing);

                    }

                    // 将第一个戒指放回左侧槽位，提升可用性
                    if (baseRings.Count > 0 && leftSpot != null)
                    {
                        leftSpot.item = baseRings[0];
                        baseRings.RemoveAt(0);
                    }

                    // 将戒指添加到玩家背包
                    int addedCount = 0;
                    foreach (var ring in baseRings)
                    {
                        bool addedToInventory = Game1.player.addItemToInventoryBool(ring);
                        
                        if (!addedToInventory)
                        {
                            // 直接查找空槽位
                            for (int i = 0; i < Game1.player.Items.Count; i++)
                            {
                                if (Game1.player.Items[i] == null)
                                {
                                    Game1.player.Items[i] = ring;
                                    addedToInventory = true;

                                    break;
                                }
                            }
                        }
                        else
                        {

                        }
                        
                        if (addedToInventory)
                        {
                            addedCount++;
                        }
                        else
                        {

                            Game1.createItemDebris(ring, Game1.player.getStandingPosition(), Game1.player.FacingDirection, Game1.player.currentLocation);
                            addedCount++;
                        }
                    }

                    // 显示成功消息
                    Game1.showGlobalMessage($"戒指已拆解为 {addedCount} 个基础戒指");
                    Game1.playSound("hammer");

                    // 返回null表示没有合成结果（因为是拆解操作）
                    __result = null!;
                    return false; // 阻止原始方法执行
                }
            }
            catch (Exception)
            {

            }

            return true; // 允许正常的合成操作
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

        // 处理戒指拆解的方法
        private static bool HandleRingDisassembly(ForgeMenu forgeMenu, CombinedRing combinedRing, IReflectionHelper helper, IMonitor monitor)
        {
            try
            {
                // 获取组合戒指中的所有基础戒指
                var subRings = helper.GetField<Netcode.NetList<Ring, Netcode.NetRef<Ring>>>(combinedRing, "combinedRings").GetValue();
                if (subRings == null || subRings.Count == 0)
                {
                    Game1.showRedMessage("此戒指无法拆解");
                    return false;
                }

                // 创建基础戒指的副本列表
                var baseRings = new List<Ring>();
                foreach (var ring in subRings)
                {
                    // 创建戒指的副本，使用getOne()方法确保正确复制
                    var newRing = (Ring)ring.getOne();
                    baseRings.Add(newRing);
                }

                // 清空左侧槽位
                var leftSpot = helper.GetField<ClickableTextureComponent>(forgeMenu, "leftIngredientSpot").GetValue();
                if (leftSpot != null)
                {
                    leftSpot.item = null;
                }

                // 将第一个戒指放回左侧槽位
                if (baseRings.Count > 0 && leftSpot != null)
                {
                    leftSpot.item = baseRings[0];
                    baseRings.RemoveAt(0);
                }

                // 直接添加到玩家背包
                foreach (var ring in baseRings)
                {

                    
                    // 尝试多种方法添加到背包
                    bool addedToInventory = false;
                    
                    // 方法1: 使用标准方法
                    addedToInventory = Game1.player.addItemToInventoryBool(ring);
                    
                    if (!addedToInventory)
                    {
                        // 方法2: 直接查找空槽位
                        for (int i = 0; i < Game1.player.Items.Count; i++)
                        {
                            if (Game1.player.Items[i] == null)
                            {
                                Game1.player.Items[i] = ring;
                                addedToInventory = true;

                                break;
                            }
                        }
                    }
                    else
                    {

                    }
                    
                    if (!addedToInventory)
                    {

                        // 如果背包满了，掉落到地面
                        Game1.createItemDebris(ring, Game1.player.getStandingPosition(), Game1.player.FacingDirection, Game1.player.currentLocation);
                    }
                }
                
                // 背包操作完成

                // 显示成功消息
                Game1.showGlobalMessage($"戒指已拆解为 {subRings.Count} 个基础戒指");
                
                // 播放拆解音效
                Game1.playSound("hammer");

                return false; // 阻止原始点击处理
            }
            catch (Exception)
            {

                Game1.showRedMessage("拆解失败");
                return false;
            }
        }
    }
}