using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility;

using FFXIVClientStructs.STD;
using GatherBuddy.Alarms;
using GatherBuddy.AutoGather;
using GatherBuddy.Classes;
using GatherBuddy.Config;
using GatherBuddy.Enums;
using GatherBuddy.FishTimer;
using GatherBuddy.Utilities;
using Dalamud.Utility;
using ElliLib;
using ElliLib.Widgets;
using FishRecord = GatherBuddy.FishTimer.FishRecord;
using GatheringType = GatherBuddy.Enums.GatheringType;
using ImRaii = ElliLib.Raii.ImRaii;

namespace GatherBuddy.Gui;

public partial class Interface
{
    private static class ConfigFunctions
    {
        public static Interface _base = null!;
        
        private static string _fishFilterText = "";
        private static Fish? _selectedFish = null;
        private static string _presetName = "";

        public static void DrawSetInput(string jobName, string oldName, Action<string> setName)
        {
            var tmp = oldName;
            ImGui.SetNextItemWidth(SetInputWidth);
            if (ImGui.InputText(TcLoc.L($"{jobName} Set"), ref tmp, 15) && tmp != oldName)
            {
                setName(tmp);
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T($"Set the name of your {jobName.ToLowerInvariant()} set. Can also be the numerical id instead."));
        }

        private static void DrawCheckbox(string label, string description, bool oldValue, Action<bool> setter)
        {
            if (ImGuiUtil.Checkbox(label, description, oldValue, setter))
                GatherBuddy.Config.Save();
        }

        private static void DrawChatTypeSelector(string label, string description, XivChatType currentValue, Action<XivChatType> setter)
        {
            ImGui.SetNextItemWidth(SetInputWidth);
            if (Widget.DrawChatTypeSelector(label, description, currentValue, setter))
                GatherBuddy.Config.Save();
        }

        // Auto-Gather Config
        public static void DrawAutoGatherBox()
            => DrawCheckbox(TcLoc.L("Enable Gathering Window Interaction (DISABLING THIS IS UNSUPPORTED)"),
                TcLoc.T("Toggle whether to automatically gather items. (Disable this for 'nav only mode')"),
                GatherBuddy.Config.AutoGatherConfig.DoGathering, b => GatherBuddy.Config.AutoGatherConfig.DoGathering = b);

        public static void DrawTeleportToNextNodeBox()
            => DrawCheckbox(TcLoc.L("Teleport to next timed item"),
                TcLoc.T("Teleport to an upcoming timed node or fishing spot and wait at the Aetheryte when there is nothing else to gather\n" +
                "This option has priority over going home when idle."),
                GatherBuddy.Config.AutoGatherConfig.TeleportToNextNode, b => GatherBuddy.Config.AutoGatherConfig.TeleportToNextNode = b);

        public static void DrawGoHomeBox()
        {
            DrawCheckbox(TcLoc.L("Go home when done"),                       TcLoc.T("Uses the '/li auto' command to take you home when done gathering"),
                GatherBuddy.Config.AutoGatherConfig.GoHomeWhenDone, b => GatherBuddy.Config.AutoGatherConfig.GoHomeWhenDone = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("Lifestream")]);
            DrawCheckbox(TcLoc.L("Go home when idle"),                       TcLoc.T("Uses the '/li auto' command to take you home when waiting for timed nodes"),
                GatherBuddy.Config.AutoGatherConfig.GoHomeWhenIdle, b => GatherBuddy.Config.AutoGatherConfig.GoHomeWhenIdle = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("Lifestream")]);
        }

        public static void DrawUseSkillsForFallabckBox()
            => DrawCheckbox(TcLoc.L("Use skills for fallback items"), TcLoc.T("Use skills when gathering items from fallback presets"),
                GatherBuddy.Config.AutoGatherConfig.UseSkillsForFallbackItems,
                b => GatherBuddy.Config.AutoGatherConfig.UseSkillsForFallbackItems = b);

        public static void DrawAbandonNodesBox()
            => DrawCheckbox(TcLoc.L("Abandon nodes without needed items"),
                TcLoc.T("Stop gathering and abandon the node when you have gathered enough items,\n"
              + "or if the node didn't have any needed items on the first place."),
                GatherBuddy.Config.AutoGatherConfig.AbandonNodes, b => GatherBuddy.Config.AutoGatherConfig.AbandonNodes = b);

        public static void DrawCheckRetainersBox()
        {
            DrawCheckbox(TcLoc.L("Check Retainer Inventories"), TcLoc.T("Use Allagan Tools to check retainer inventories when doing inventory calculations"),
                GatherBuddy.Config.AutoGatherConfig.CheckRetainers, b => GatherBuddy.Config.AutoGatherConfig.CheckRetainers = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("InventoryTools", "Allagan Tools")]);
        }

        public static void DrawHonkVolumeSlider()
        {
            ImGui.SetNextItemWidth(150);
            var volume = GatherBuddy.Config.AutoGatherConfig.SoundPlaybackVolume;
            if (ImGui.DragInt(TcLoc.L("Playback Volume"), ref volume, 1, 0, 100))
            {
                if (volume < 0)
                    volume = 0;
                else if (volume > 100)
                    volume = 100;
                GatherBuddy.Config.AutoGatherConfig.SoundPlaybackVolume = volume;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(
                TcLoc.T("The volume of the sound played when auto-gathering shuts down because your list is complete.\nHold CTRL and click to enter custom value"));
        }

        public static void DrawHonkModeBox()
            => DrawCheckbox(TcLoc.L("Play a sound when done gathering"), TcLoc.T("Play a sound when auto-gathering shuts down because your list is complete"),
                GatherBuddy.Config.AutoGatherConfig.HonkMode,   b => GatherBuddy.Config.AutoGatherConfig.HonkMode = b);

        public static void DrawRepairBox()
            => DrawCheckbox(TcLoc.L("Repair gear when needed"),        TcLoc.T("Repair gear when it is almost broken"),
                GatherBuddy.Config.AutoGatherConfig.DoRepair, b => GatherBuddy.Config.AutoGatherConfig.DoRepair = b);

        public static void DrawRepairThreshold()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.RepairThreshold;
            if (ImGui.DragInt(TcLoc.L("Repair Threshold"), ref tmp, 1, 1, 100))
            {
                GatherBuddy.Config.AutoGatherConfig.RepairThreshold = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("The percentage of durability at which you will repair your gear."));
        }

        public static void DrawFishingSpotMinutes()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.MaxFishingSpotMinutes;
            if (ImGui.DragInt(TcLoc.L("Max Fishing Spot Minutes"), ref tmp, 1, 1, 40))
            {
                GatherBuddy.Config.AutoGatherConfig.MaxFishingSpotMinutes = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("The maximum number of minutes you will fish at a fishing spot."));
        }

        public static void DrawAutoretainerBox()
        {
            DrawCheckbox(TcLoc.L("Wait for AutoRetainer Multi-mode"), TcLoc.T("Pause GBR automatically when AutoRetainer has retainers to process during Multi-mode"),
                GatherBuddy.Config.AutoGatherConfig.AutoRetainerMultiMode, b => GatherBuddy.Config.AutoGatherConfig.AutoRetainerMultiMode = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new ImGuiEx.RequiredPluginInfo("AutoRetainer")]);
        }

        public static void DrawAutoretainerThreshold()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.AutoRetainerMultiModeThreshold;
            if (ImGui.DragInt(TcLoc.L("AutoRetainer Threshold (Seconds)"), ref tmp, 1, 0, 3600))
            {
                GatherBuddy.Config.AutoGatherConfig.AutoRetainerMultiModeThreshold = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("How many seconds before a retainer venture completes GBR should pause and wait for MultiMode."));
        }

        public static void DrawAutoretainerTimedNodeDelayBox()
            => DrawCheckbox(TcLoc.L("Delay AutoRetainer for timed nodes"),
                TcLoc.T("Wait to process retainers until after active/upcoming timed nodes are gathered."),
                GatherBuddy.Config.AutoGatherConfig.AutoRetainerDelayForTimedNodes,
                b => GatherBuddy.Config.AutoGatherConfig.AutoRetainerDelayForTimedNodes = b);

        public static void DrawLifestreamCommandTextInput()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.LifestreamCommand;
            if (ImGui.InputText(TcLoc.L("Lifestream Command"), ref tmp, 100))
            {
                if (string.IsNullOrEmpty(tmp))
                    tmp = "auto";
                GatherBuddy.Config.AutoGatherConfig.LifestreamCommand = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(
                TcLoc.T("The command used when idling or done gathering. DO NOT include '/li'\nBe careful when changing this, GBR does not validate this command!"));
        }

        public static void DrawFishCollectionBox()
            => DrawCheckbox(TcLoc.L("Opt-in to fishing data collection"),
                TcLoc.T("With this enabled, whenever you catch a fish the data for that fish will be uploaded to a remote server\n"
              + "The purpose of this data collection is to allow for a usable auto-fishing feature to be built\n"
              + "No personal information about you or your character will be collected, only data relevant to the caught fish\n"
              + "You can opt-out again at any time by simply disabling this checkbox."), GatherBuddy.Config.AutoGatherConfig.FishDataCollection,
                b => GatherBuddy.Config.AutoGatherConfig.FishDataCollection = b);

        public static void DrawMaterialExtraction()
            => DrawCheckbox(TcLoc.L("Enable materia extraction"),
                TcLoc.T("Automatically extract materia from items with a complete spiritbond"),
                GatherBuddy.Config.AutoGatherConfig.DoMaterialize,
                b => GatherBuddy.Config.AutoGatherConfig.DoMaterialize = b);

        public static void DrawAetherialReduction()
            => DrawCheckbox(TcLoc.L("Enable Aetherial Reduction"),
                TcLoc.T("Automatically perform Aetherial Reduction when idling or if the number of free inventory slots drops below 20"),
                GatherBuddy.Config.AutoGatherConfig.DoReduce,
                b => GatherBuddy.Config.AutoGatherConfig.DoReduce = b);

        public static void DrawAlwaysReduceAllItemsBox()
            => DrawCheckbox(TcLoc.L("Always Reduce All Items"),
                TcLoc.T("When unchecked: If the number of free inventory slots drops below 20 while gathering,\n" +
                "emergency aetherial reduction is performed for only one item type.\n"
              + "When checked: Emergency aetherial reduction is performed for all items at once."),
                GatherBuddy.Config.AutoGatherConfig.AlwaysReduceAllItems,
                b => GatherBuddy.Config.AutoGatherConfig.AlwaysReduceAllItems = b);

        public static void DrawUseFlagBox()
            => DrawCheckbox(TcLoc.L("Disable map marker navigation"),            TcLoc.T("Whether or not to navigate using map markers (timed nodes only)"),
                GatherBuddy.Config.AutoGatherConfig.DisableFlagPathing, b => GatherBuddy.Config.AutoGatherConfig.DisableFlagPathing = b);

        public static void DrawFarNodeFilterDistance()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.FarNodeFilterDistance;
            if (ImGui.DragFloat(TcLoc.L("Far Node Filter Distance"), ref tmp, 0.1f, 0.1f, 100f))
            {
                GatherBuddy.Config.AutoGatherConfig.FarNodeFilterDistance = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(
                TcLoc.T("When looking for non-empty nodes GBR will filter out any nodes that are closer to you than this. Prevents checking nodes you can already see are empty."));
        }

        public static void DrawTimedNodePrecog()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.TimedNodePrecog;
            if (ImGui.DragInt(TcLoc.L("Timed Node Precognition (Seconds)"), ref tmp, 1, 0, 600))
            {
                GatherBuddy.Config.AutoGatherConfig.TimedNodePrecog = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("How far in advance of the node actually being up GBR should consider the node to be up"));
        }

        public static void DrawExecutionDelay()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = (int)GatherBuddy.Config.AutoGatherConfig.ExecutionDelay;
            if (ImGui.DragInt(TcLoc.L("Execution delay (Milliseconds)"), ref tmp, 1, 0, 1500))
            {
                GatherBuddy.Config.AutoGatherConfig.ExecutionDelay = (uint)Math.Min(Math.Max(0, tmp), 10000);
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("Delay executing each action by the specified amount."));
        }

        public static void DrawUseGivingLandOnCooldown()
            => DrawCheckbox(TcLoc.L("Gather any crystals when The Giving Land is off cooldown"),
                TcLoc.T("Gather random crystals on any regular node when The Giving Land is avaiable regardles of current target item."),
                GatherBuddy.Config.AutoGatherConfig.UseGivingLandOnCooldown,
                b => GatherBuddy.Config.AutoGatherConfig.UseGivingLandOnCooldown = b);

        public static void DrawMountUpDistance()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.MountUpDistance;
            if (ImGui.DragFloat(TcLoc.L("Mount Up Distance"), ref tmp, 0.1f, 0.1f, 100f))
            {
                GatherBuddy.Config.AutoGatherConfig.MountUpDistance = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("The distance at which you will mount up to move to a node."));
        }

        public static void DrawLandingDistance()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.LandingDistance;
            if (ImGui.DragFloat(TcLoc.L("Landing Distance"), ref tmp, 0.1f, 0.0f, 50f))
            {
                GatherBuddy.Config.AutoGatherConfig.LandingDistance = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(
                TcLoc.T("The fixed distance from the node at which you will try to land.\n\n" +
                "Used when random landing positions are disabled, or when no collected data is available.\n\n" +
                "Low values increase the chance of being unable to dismount properly.\n" +
                "High values may produce weird-looking paths.\n" +
                "Reasonable values are between 4 and 8 yalms.")
            );
        }

        public static void DrawMoveWhileMounting()
            => DrawCheckbox(TcLoc.L("Move while mounting up"),
                TcLoc.T("Begin pathfinding to the next node while summoning a mount"),
                GatherBuddy.Config.AutoGatherConfig.MoveWhileMounting,
                b => GatherBuddy.Config.AutoGatherConfig.MoveWhileMounting = b);

        public static void DrawAntiStuckCooldown()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.NavResetCooldown;
            if (ImGui.DragFloat(TcLoc.L("Anti-Stuck Cooldown"), ref tmp, 0.1f, 0.1f, 10f))
            {
                GatherBuddy.Config.AutoGatherConfig.NavResetCooldown = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("The time in seconds before the navigation system will reset if you are stuck."));
        }

        public static void DrawForceWalkingBox()
            => DrawCheckbox(TcLoc.L("Force Walking"),                      TcLoc.T("Force walking to nodes instead of using mounts."),
                GatherBuddy.Config.AutoGatherConfig.ForceWalking, b => GatherBuddy.Config.AutoGatherConfig.ForceWalking = b);

        public static void DrawDisableRandomLandingPositionsBox()
            => DrawCheckbox(TcLoc.L("Disable Random Landing Positions"),
                TcLoc.T("GBR automatically collects player gathering positions as landing positions (offsets).\n" +
                "When unchecked: Lands at random position where players were observed gathering.\n" +
                "When checked: Uses the fixed landing distance instead.\n"),
                GatherBuddy.Config.AutoGatherConfig.DisableRandomLandingPositions, b => GatherBuddy.Config.AutoGatherConfig.DisableRandomLandingPositions = b);

        public static void DrawUseNavigationBox()
            => DrawCheckbox(TcLoc.L("Use vnavmesh Navigation"),             TcLoc.T("Use vnavmesh Navigation to move your character automatically"),
                GatherBuddy.Config.AutoGatherConfig.UseNavigation, b => GatherBuddy.Config.AutoGatherConfig.UseNavigation = b);

        public static void DrawStuckThreshold()
        {
            ImGui.SetNextItemWidth(150);
            var tmp = GatherBuddy.Config.AutoGatherConfig.NavResetThreshold;
            if (ImGui.DragFloat(TcLoc.L("Stuck Threshold"), ref tmp, 0.1f, 0.1f, 10f))
            {
                GatherBuddy.Config.AutoGatherConfig.NavResetThreshold = tmp;
                GatherBuddy.Config.Save();
            }

            ImGuiUtil.HoverTooltip(TcLoc.T("The time in seconds before the navigation system will consider you stuck."));
        }

        public static void DrawSortingMethodCombo()
        {
            var v = GatherBuddy.Config.AutoGatherConfig.SortingMethod;
            ImGui.SetNextItemWidth(150);

            using var combo = ImRaii.Combo(TcLoc.L("Item Sorting Method"), v.ToString());
            ImGuiUtil.HoverTooltip(TcLoc.T("What method to use when sorting items internally"));
            if (!combo)
                return;

            if (ImGui.Selectable(AutoGatherConfig.SortingType.Location.ToString(), v == AutoGatherConfig.SortingType.Location))
            {
                GatherBuddy.Config.AutoGatherConfig.SortingMethod = AutoGatherConfig.SortingType.Location;
                GatherBuddy.Config.Save();
            }

            if (ImGui.Selectable(AutoGatherConfig.SortingType.None.ToString(), v == AutoGatherConfig.SortingType.None))
            {
                GatherBuddy.Config.AutoGatherConfig.SortingMethod = AutoGatherConfig.SortingType.None;
                GatherBuddy.Config.Save();
            }
        }

        // General Config
        public static void DrawOpenOnStartBox()
            => DrawCheckbox(TcLoc.L("Open Config UI On Start"),
                TcLoc.T("Toggle whether the GatherBuddy GUI should be visible after you start the game."),
                GatherBuddy.Config.OpenOnStart, b => GatherBuddy.Config.OpenOnStart = b);

        public static void DrawLockPositionBox()
            => DrawCheckbox(TcLoc.L("Lock Config UI Movement"),
                TcLoc.T("Toggle whether the GatherBuddy GUI movement should be locked."),
                GatherBuddy.Config.MainWindowLockPosition, b =>
                {
                    GatherBuddy.Config.MainWindowLockPosition = b;
                    _base.UpdateFlags();
                });

        public static void DrawLockResizeBox()
            => DrawCheckbox(TcLoc.L("Lock Config UI Size"),
                TcLoc.T("Toggle whether the GatherBuddy GUI size should be locked."),
                GatherBuddy.Config.MainWindowLockResize, b =>
                {
                    GatherBuddy.Config.MainWindowLockResize = b;
                    _base.UpdateFlags();
                });

        public static void DrawRespectEscapeBox()
            => DrawCheckbox(TcLoc.L("Escape Closes Main Window"),
                TcLoc.T("Toggle whether pressing escape while having the main window focused shall close it."),
                GatherBuddy.Config.CloseOnEscape, b =>
                {
                    GatherBuddy.Config.CloseOnEscape = b;
                    _base.UpdateFlags();
                });

        public static void DrawGearChangeBox()
            => DrawCheckbox(TcLoc.L("Enable Gear Change"),
                TcLoc.T("Toggle whether to automatically switch gear to the correct job gear for a node.\nUses Miner Set, Botanist Set and Fisher Set."),
                GatherBuddy.Config.UseGearChange, b => GatherBuddy.Config.UseGearChange = b);

        public static void DrawTeleportBox()
            => DrawCheckbox(TcLoc.L("Enable Teleport"),
                TcLoc.T("Toggle whether to automatically teleport to a chosen node."),
                GatherBuddy.Config.UseTeleport, b => GatherBuddy.Config.UseTeleport = b);

        public static void DrawMapOpenBox()
            => DrawCheckbox(TcLoc.L("Open Map With Location"),
                TcLoc.T("Toggle whether to automatically open the map of the territory of the chosen node with its gathering location highlighted."),
                GatherBuddy.Config.UseCoordinates, b => GatherBuddy.Config.UseCoordinates = b);

        public static void DrawPlaceMarkerBox()
            => DrawCheckbox(TcLoc.L("Place Flag Marker on Map"),
                TcLoc.T("Toggle whether to automatically set a red flag marker on the approximate location of the chosen node without opening the map."),
                GatherBuddy.Config.UseFlag, b => GatherBuddy.Config.UseFlag = b);

        public static void DrawMapMarkerPrintBox()
            => DrawCheckbox(TcLoc.L("Print Map Location"),
                TcLoc.T("Toggle whether to automatically write a map link to the approximate location of the chosen node to chat."),
                GatherBuddy.Config.WriteCoordinates, b => GatherBuddy.Config.WriteCoordinates = b);

        public static void DrawPlaceWaymarkBox()
            => DrawCheckbox(TcLoc.L("Place Custom Waymarks"),
                TcLoc.T("Toggle whether to place custom Waymarks you set manually set up for certain locations."),
                GatherBuddy.Config.PlaceCustomWaymarks, b => GatherBuddy.Config.PlaceCustomWaymarks = b);

        public static void DrawPrintUptimesBox()
            => DrawCheckbox(TcLoc.L("Print Node Uptimes On Gather"),
                TcLoc.T("Print the uptimes of nodes you try to /gather in the chat if they are not always up."),
                GatherBuddy.Config.PrintUptime, b => GatherBuddy.Config.PrintUptime = b);

        public static void DrawSkipTeleportBox()
            => DrawCheckbox(TcLoc.L("Skip Nearby Teleports"),
                TcLoc.T("Skips teleports if you are in the same map and closer to the target than the selected aetheryte already."),
                GatherBuddy.Config.SkipTeleportIfClose, b => GatherBuddy.Config.SkipTeleportIfClose = b);

        public static void DrawShowStatusLineBox()
            => DrawCheckbox(TcLoc.L("Show Status Line"),
                TcLoc.T("Show a status line below the gatherables and fish tables."),
                GatherBuddy.Config.ShowStatusLine, v => GatherBuddy.Config.ShowStatusLine = v);

        public static void DrawHideClippyBox()
            => DrawCheckbox(TcLoc.L("Hide GatherClippy Button"),
                TcLoc.T("Permanently hide the GatherClippy Button in the Gatherables and Fish tabs."),
                GatherBuddy.Config.HideClippy, v => GatherBuddy.Config.HideClippy = v);

        private const string ChatInformationString =
            "Note that the message only gets printed to your chat log, regardless of the selected channel"
          + " - other people will not see your 'Say' message.";

        public static void DrawPrintTypeSelector()
            => DrawChatTypeSelector(TcLoc.L("Chat Type for Messages"),
                TcLoc.T("The chat type used to print regular messages issued by GatherBuddy.\n")
              + ChatInformationString,
                GatherBuddy.Config.ChatTypeMessage, t => GatherBuddy.Config.ChatTypeMessage = t);

        public static void DrawErrorTypeSelector()
            => DrawChatTypeSelector(TcLoc.L("Chat Type for Errors"),
                TcLoc.T("The chat type used to print error messages issued by GatherBuddy.\n")
              + ChatInformationString,
                GatherBuddy.Config.ChatTypeError, t => GatherBuddy.Config.ChatTypeError = t);

        public static void DrawContextMenuBox()
            => DrawCheckbox(TcLoc.L("Add In-Game Context Menus"),
                TcLoc.T("Add a 'Gather' entry to in-game right-click context menus for gatherable items."),
                GatherBuddy.Config.AddIngameContextMenus, b =>
                {
                    GatherBuddy.Config.AddIngameContextMenus = b;
                    if (b)
                        _plugin.ContextMenu.Enable();
                    else
                        _plugin.ContextMenu.Disable();
                });

        public static void DrawPreferredJobSelect()
        {
            var v       = GatherBuddy.Config.PreferredGatheringType;
            var current = v == GatheringType.Multiple ? "No Preference" : v.ToString();
            ImGui.SetNextItemWidth(SetInputWidth);
            using var combo = ImRaii.Combo(TcLoc.L("Preferred Job"), current);
            ImGuiUtil.HoverTooltip(
                TcLoc.T("Choose your job preference when gathering items that can be gathered by miners as well as botanists.\n"
              + "This effectively turns the regular gather command to /gathermin or /gatherbtn when an item can be gathered by both, "
              + "ignoring the other options even on successive tries."));
            if (!combo)
                return;

            if (ImGui.Selectable(TcLoc.L("No Preference"), v == GatheringType.Multiple) && v != GatheringType.Multiple)
            {
                GatherBuddy.Config.PreferredGatheringType = GatheringType.Multiple;
                GatherBuddy.Config.Save();
            }

            if (ImGui.Selectable(GatheringType.Miner.ToString(), v == GatheringType.Miner) && v != GatheringType.Miner)
            {
                GatherBuddy.Config.PreferredGatheringType = GatheringType.Miner;
                GatherBuddy.Config.Save();
            }

            if (ImGui.Selectable(GatheringType.Botanist.ToString(), v == GatheringType.Botanist) && v != GatheringType.Botanist)
            {
                GatherBuddy.Config.PreferredGatheringType = GatheringType.Botanist;
                GatherBuddy.Config.Save();
            }
        }

        public static void DrawPrintClipboardBox()
            => DrawCheckbox(TcLoc.L("Print Clipboard Information"),
                TcLoc.T("Print to the chat whenever you save an object to the clipboard. Failures will be printed regardless."),
                GatherBuddy.Config.PrintClipboardMessages, b => GatherBuddy.Config.PrintClipboardMessages = b);

        // Weather Tab
        public static void DrawWeatherTabNamesBox()
            => DrawCheckbox(TcLoc.L("Show Names in Weather Tab"),
                TcLoc.T("Toggle whether to write the names in the table for the weather tab, or just the icons with names on hover."),
                GatherBuddy.Config.ShowWeatherNames, b => GatherBuddy.Config.ShowWeatherNames = b);

        // Alarms
        public static void DrawAlarmToggle()
            => DrawCheckbox(TcLoc.L("Enable Alarms"), TcLoc.T("Toggle all alarms on or off."), GatherBuddy.Config.AlarmsEnabled,
                b =>
                {
                    if (b)
                        _plugin.AlarmManager.Enable();
                    else
                        _plugin.AlarmManager.Disable();
                });

        public static void DrawAlarmsInDutyToggle()
            => DrawCheckbox(TcLoc.L("Enable Alarms in Duty"), TcLoc.T("Set whether alarms should trigger while you are bound by a duty."),
                GatherBuddy.Config.AlarmsInDuty,     b => GatherBuddy.Config.AlarmsInDuty = b);

        public static void DrawAlarmsOnlyWhenLoggedInToggle()
            => DrawCheckbox(TcLoc.L("Enable Alarms Only In-Game"),  TcLoc.T("Set whether alarms should trigger while you are not logged into any character."),
                GatherBuddy.Config.AlarmsOnlyWhenLoggedIn, b => GatherBuddy.Config.AlarmsOnlyWhenLoggedIn = b);

        private static void DrawAlarmPicker(string label, string description, Sounds current, Action<Sounds> setter)
        {
            var cur = (int)current;
            ImGui.SetNextItemWidth(90 * ImGuiHelpers.GlobalScale);
            if (ImGui.Combo(new ImU8String(label), ref cur, AlarmCache.SoundIdNames))
                setter((Sounds)cur);
            ImGuiUtil.HoverTooltip(description);
        }

        public static void DrawWeatherAlarmPicker()
            => DrawAlarmPicker(TcLoc.L("Weather Change Alarm"), TcLoc.T("Choose a sound that is played every 8 Eorzea hours on regular weather changes."),
                GatherBuddy.Config.WeatherAlarm,       _plugin.AlarmManager.SetWeatherAlarm);

        public static void DrawHourAlarmPicker()
            => DrawAlarmPicker(TcLoc.L("Eorzea Hour Change Alarm"), TcLoc.T("Choose a sound that is played every time the current Eorzea hour changes."),
                GatherBuddy.Config.HourAlarm,              _plugin.AlarmManager.SetHourAlarm);

        // Fish Timer
        public static void DrawFishTimerBox()
            => DrawCheckbox(TcLoc.L("Show Fish Timer"),
                TcLoc.T("Toggle whether to show the fish timer window while fishing."),
                GatherBuddy.Config.ShowFishTimer, b => GatherBuddy.Config.ShowFishTimer = b);

        public static void DrawFishTimerEditBox()
            => DrawCheckbox(TcLoc.L("Edit Fish Timer"),
                TcLoc.T("Enable editing the fish timer window."),
                GatherBuddy.Config.FishTimerEdit, b => GatherBuddy.Config.FishTimerEdit = b);

        public static void DrawFishTimerClickthroughBox()
            => DrawCheckbox(TcLoc.L("Enable Fish Timer Clickthrough"),
                TcLoc.T("Allow clicking through the fish timer and disabling the context menus instead."),
                GatherBuddy.Config.FishTimerClickthrough, b => GatherBuddy.Config.FishTimerClickthrough = b);

        public static void DrawFishTimerHideBox()
            => DrawCheckbox(TcLoc.L("Hide Uncaught Fish in Fish Timer"),
                TcLoc.T("Hide all fish from the fish timer window that have not been recorded with the given combination of snagging and bait."),
                GatherBuddy.Config.HideUncaughtFish, b => GatherBuddy.Config.HideUncaughtFish = b);

        public static void DrawFishTimerHideBox2()
            => DrawCheckbox(TcLoc.L("Hide Unavailable Fish in Fish Timer"),
                TcLoc.T("Hide all fish from the fish timer window that have have known requirements that are unfulfilled, like Fisher's Intuition or Snagging."),
                GatherBuddy.Config.HideUnavailableFish, b => GatherBuddy.Config.HideUnavailableFish = b);

        public static void DrawFishTimerUptimesBox()
            => DrawCheckbox(TcLoc.L("Show Uptimes in Fish Timer"),
                TcLoc.T("Show the uptimes for restricted fish in the fish timer window."),
                GatherBuddy.Config.ShowFishTimerUptimes, b => GatherBuddy.Config.ShowFishTimerUptimes = b);

        public static void DrawKeepRecordsBox()
            => DrawCheckbox(TcLoc.L("Keep Fish Records"),
                TcLoc.T("Store Fish Records on your computer. This is necessary for bite timings for the fish timer window."),
                GatherBuddy.Config.StoreFishRecords, b => GatherBuddy.Config.StoreFishRecords = b);

        public static void DrawShowLocalTimeInRecordsBox()
            => DrawCheckbox(TcLoc.L("Use Local Time in Records"),
                TcLoc.T("When displaying timestamps in the Fish Records Tab, use local time instead of Unix time."),
                GatherBuddy.Config.UseUnixTimeFishRecords, b => GatherBuddy.Config.UseUnixTimeFishRecords = b);

        public static void DrawFishTimerScale()
        {
            var value = GatherBuddy.Config.FishTimerScale / 1000f;
            ImGui.SetNextItemWidth(SetInputWidth);
            var ret = ImGui.DragFloat(TcLoc.L("Fish Timer Bite Time Scale"), ref value, 0.1f, FishRecord.MinBiteTime / 500f,
                FishRecord.MaxBiteTime / 1000f,
                "%2.3f Seconds");

            ImGuiUtil.HoverTooltip(TcLoc.T("The fishing timer window bite times are scaled to this value.\n"
              + "If your bite time exceeds the value, the progress bar and bite windows will not be displayed.\n"
              + "You should probably keep this as high as your highest bite window and as low as possible. About 40 seconds is usually enough."));

            if (!ret)
                return;

            var newValue = (ushort)Math.Clamp((int)(value * 1000f + 0.9), FishRecord.MinBiteTime * 2, FishRecord.MaxBiteTime);
            if (newValue == GatherBuddy.Config.FishTimerScale)
                return;

            GatherBuddy.Config.FishTimerScale = newValue;
            GatherBuddy.Config.Save();
        }

        public static void DrawFishTimerIntervals()
        {
            int value = GatherBuddy.Config.ShowSecondIntervals;
            ImGui.SetNextItemWidth(SetInputWidth);
            var ret = ImGui.DragInt(TcLoc.L("Fish Timer Interval Separators"), ref value, 0.01f, 0, 16);
            ImGuiUtil.HoverTooltip(TcLoc.T("The fishing timer window can show a number of interval lines and corresponding seconds between 0 and 16.\n"
              + "Set to 0 to turn this feature off."));
            if (!ret)
                return;

            var newValue = (byte)Math.Clamp(value, 0, 16);
            if (newValue == GatherBuddy.Config.ShowSecondIntervals)
                return;

            GatherBuddy.Config.ShowSecondIntervals = newValue;
            GatherBuddy.Config.Save();
        }

        public static void DrawFishTimerIntervalsRounding()
        {
            var value = GatherBuddy.Config.SecondIntervalsRounding;
            ImGui.SetNextItemWidth(SetInputWidth);
            var ret = ImGui.DragInt(TcLoc.L("Fish Timer Interval Rounding"), ref value, 0.01f, 0, 3);
            ImGuiUtil.HoverTooltip(TcLoc.T("Round the displayed second value to this number of digits past the decimal. \n"
              + "Set to 0 to display only whole numbers."));
            if (!ret)
                return;

            var newValue = (byte)Math.Clamp(value, 0, 3);
            if (newValue == GatherBuddy.Config.SecondIntervalsRounding)
                return;

            GatherBuddy.Config.SecondIntervalsRounding = newValue;
            GatherBuddy.Config.Save();
        }

        public static void DrawUpcomingUptimesCount()
        {
            var value = GatherBuddy.Config.UpcomingUptimesCount;
            ImGui.SetNextItemWidth(SetInputWidth);
            var ret = ImGui.DragUShort("Upcoming Windows Uptime Count", ref value, 0.1f, 1, 20);
            ImGuiUtil.HoverTooltip(TcLoc.T("The number of gathering window in the upcoming windows uptime tooltip/pop-up."));
            if (!ret)
                return;

            var newValue = Math.Clamp(value, (ushort)1, (ushort)100);
            if (newValue == GatherBuddy.Config.UpcomingUptimesCount)
                return;

            GatherBuddy.Config.UpcomingUptimesCount = newValue;
            GatherBuddy.Config.Save();
        }

        public static void DrawHideFishPopupBox()
            => DrawCheckbox(TcLoc.L("Hide Catch Popup"),
                TcLoc.T("Prevents the popup window that shows you your caught fish and its size, amount and quality from being shown."),
                GatherBuddy.Config.HideFishSizePopup, b => GatherBuddy.Config.HideFishSizePopup = b);

        public static void DrawCollectableHintPopupBox()
            => DrawCheckbox(TcLoc.L("Show Collectable Hints"),
                TcLoc.T("Show if a fish is collectable in the fish timer window."),
                GatherBuddy.Config.ShowCollectableHints, b => GatherBuddy.Config.ShowCollectableHints = b);

        public static void DrawDoubleHookHintPopupBox()
            => DrawCheckbox(TcLoc.L("Show Multi Hook Hints"),
                TcLoc.T("Show if a fish can be double or triple hooked in Cosmic Exploration and Ocean Fishing"),
                GatherBuddy.Config.ShowMultiHookHints, b => GatherBuddy.Config.ShowMultiHookHints = b);

        public static void DrawOceanTypeHintPopupBox()
            => DrawCheckbox(TcLoc.L("Show Ocean Type Hints"),
                TcLoc.T("Show what type of fish in Ocean Fishing"),
                GatherBuddy.Config.ShowOceanTypeHints, b => GatherBuddy.Config.ShowOceanTypeHints = b);

        // Fish Stats Window
        public static void DrawEnableFishStats()
            => DrawCheckbox(TcLoc.L("Enable Fish Stats"),
                TcLoc.T("New tab for aggregating and reporting fish stats based on local records. Currently in testing."),
                GatherBuddy.Config.EnableFishStats, b => GatherBuddy.Config.EnableFishStats = b);

        public static void DrawEnableReportTime()
            => DrawCheckbox(TcLoc.L("Copy Time Stats when reporting."),
                TcLoc.T("When copying the report, add min and max times to the report."),
                GatherBuddy.Config.EnableReportTime, b => GatherBuddy.Config.EnableReportTime = b);

        public static void DrawEnableReportSize()
            => DrawCheckbox(TcLoc.L("Copy Sizes Stats when reporting."),
                TcLoc.T("When copying the report, add min and max sizes to the report."),
                GatherBuddy.Config.EnableReportSize, b => GatherBuddy.Config.EnableReportSize = b);

        public static void DrawEnableReportMulti()
            => DrawCheckbox(TcLoc.L("Copy Multi Hook Stats when reporting."),
                TcLoc.T("When copying the report, add stats about multi-hook yields to the report."),
                GatherBuddy.Config.EnableReportMulti, b => GatherBuddy.Config.EnableReportMulti = b);

        public static void DrawEnableGraphs()
            => DrawCheckbox(TcLoc.L("Enable Graphs."),
                TcLoc.T("When viewing a fishing spot, enable visualization of fish report data. Extreme Testing!"),
                GatherBuddy.Config.EnableFishStatsGraphs, b => GatherBuddy.Config.EnableFishStatsGraphs = b);

        // Spearfishing Helper
        public static void DrawSpearfishHelperBox()
            => DrawCheckbox(TcLoc.L("Show Spearfishing Helper"),
                TcLoc.T("Toggle whether to show the Spearfishing Helper while spearfishing."),
                GatherBuddy.Config.ShowSpearfishHelper, b => GatherBuddy.Config.ShowSpearfishHelper = b);

        public static void DrawSpearfishNamesBox()
            => DrawCheckbox(TcLoc.L("Show Fish Name Overlay"),
                TcLoc.T("Toggle whether to show the identified names of fish in the spearfishing window."),
                GatherBuddy.Config.ShowSpearfishNames, b => GatherBuddy.Config.ShowSpearfishNames = b);

        public static void DrawAvailableSpearfishBox()
            => DrawCheckbox(TcLoc.L("Show List of Available Fish"),
                TcLoc.T("Toggle whether to show the list of fish available in your current spearfishing spot on the side of the spearfishing window."),
                GatherBuddy.Config.ShowAvailableSpearfish, b => GatherBuddy.Config.ShowAvailableSpearfish = b);

        public static void DrawSpearfishSpeedBox()
            => DrawCheckbox(TcLoc.L("Show Speed of Fish in Overlay"),
                TcLoc.T("Toggle whether to show the speed of fish in the spearfishing window in addition to their names."),
                GatherBuddy.Config.ShowSpearfishSpeed, b => GatherBuddy.Config.ShowSpearfishSpeed = b);

        public static void DrawSpearfishCenterLineBox()
            => DrawCheckbox(TcLoc.L("Show Center Line"),
                TcLoc.T("Toggle whether to show a straight line up from the center of the spearfishing gig in the spearfishing window."),
                GatherBuddy.Config.ShowSpearfishCenterLine, b => GatherBuddy.Config.ShowSpearfishCenterLine = b);

        public static void DrawSpearfishIconsAsTextBox()
            => DrawCheckbox(TcLoc.L("Show Speed and Size as Text"),
                TcLoc.T("Toggle whether to show the speed and size of available fish as text instead of icons."),
                GatherBuddy.Config.ShowSpearfishListIconsAsText, b => GatherBuddy.Config.ShowSpearfishListIconsAsText = b);

        public static void DrawSpearfishFishNameFixed()
            => DrawCheckbox(TcLoc.L("Show Fish Names in Fixed Position"),
                TcLoc.T("Toggle whether to show the identified names of fish on the moving fish themselves or in a fixed position."),
                GatherBuddy.Config.FixNamesOnPosition, b => GatherBuddy.Config.FixNamesOnPosition = b);

        public static void DrawSpearfishFishNamePercentage()
        {
            if (!GatherBuddy.Config.FixNamesOnPosition)
                return;

            var tmp = (int)GatherBuddy.Config.FixNamesPercentage;
            ImGui.SetNextItemWidth(SetInputWidth);
            if (!ImGui.DragInt(TcLoc.L("Fish Name Position Percentage"), ref tmp, 0.1f, 0, 100, "%i%%"))
                return;

            tmp = Math.Clamp(tmp, 0, 100);
            if (tmp == GatherBuddy.Config.FixNamesPercentage)
                return;

            GatherBuddy.Config.FixNamesPercentage = (byte)tmp;
            GatherBuddy.Config.Save();
        }

        // Gather Window
        public static void DrawShowGatherWindowBox()
            => DrawCheckbox(TcLoc.L("Show Gather Window"),
                TcLoc.T("Show a small window with pinned Gatherables and their uptimes."),
                GatherBuddy.Config.ShowGatherWindow, b => GatherBuddy.Config.ShowGatherWindow = b);

        public static void DrawGatherWindowAnchorBox()
            => DrawCheckbox(TcLoc.L("Anchor Gather Window to Bottom Left"),
                TcLoc.T("Lets the Gather Window grow to the top and shrink from the top instead of the bottom."),
                GatherBuddy.Config.GatherWindowBottomAnchor, b => GatherBuddy.Config.GatherWindowBottomAnchor = b);

        public static void DrawGatherWindowTimersBox()
            => DrawCheckbox(TcLoc.L("Show Gather Window Timers"),
                TcLoc.T("Show the uptimes for gatherables in the gather window."),
                GatherBuddy.Config.ShowGatherWindowTimers, b => GatherBuddy.Config.ShowGatherWindowTimers = b);

        public static void DrawGatherWindowAlarmsBox()
            => DrawCheckbox(TcLoc.L("Show Active Alarms in Gather Window"),
                TcLoc.T("Additionally show active alarms as a last gather window preset, obeying the regular rules for the window."),
                GatherBuddy.Config.ShowGatherWindowAlarms, b =>
                {
                    GatherBuddy.Config.ShowGatherWindowAlarms = b;
                    _plugin.GatherWindowManager.SetShowGatherWindowAlarms(b);
                });

        public static void DrawSortGatherWindowBox()
            => DrawCheckbox(TcLoc.L("Sort Gather Window by Uptime"),
                TcLoc.T("Sort the items selected for the gather window by their uptimes."),
                GatherBuddy.Config.SortGatherWindowByUptime, b => GatherBuddy.Config.SortGatherWindowByUptime = b);

        public static void DrawGatherWindowShowOnlyAvailableBox()
            => DrawCheckbox(TcLoc.L("Show Only Available Items"),
                TcLoc.T("Show only those items from your gather window setup that are currently available."),
                GatherBuddy.Config.ShowGatherWindowOnlyAvailable, b => GatherBuddy.Config.ShowGatherWindowOnlyAvailable = b);

        public static void DrawHideGatherWindowCompletedItemsBox()
            => DrawCheckbox(TcLoc.L("Hide Completed Items"),
                TcLoc.T("Hide items that have the required inventory amount present in inventory."),
                GatherBuddy.Config.HideGatherWindowCompletedItems, b => GatherBuddy.Config.HideGatherWindowCompletedItems = b);

        public static void DrawHideGatherWindowInDutyBox()
            => DrawCheckbox(TcLoc.L("Hide Gather Window in Duty"),
                TcLoc.T("Hide the gather window when bound by any duty."),
                GatherBuddy.Config.HideGatherWindowInDuty, b => GatherBuddy.Config.HideGatherWindowInDuty = b);

        public static void DrawGatherWindowHoldKey()
        {
            DrawCheckbox(TcLoc.L("Only Show Gather Window if Holding Key"),
                TcLoc.T("Only show the gather window if you are holding your selected key."),
                GatherBuddy.Config.OnlyShowGatherWindowHoldingKey, b => GatherBuddy.Config.OnlyShowGatherWindowHoldingKey = b);

            if (!GatherBuddy.Config.OnlyShowGatherWindowHoldingKey)
                return;

            ImGui.SetNextItemWidth(SetInputWidth);
            Widget.KeySelector(TcLoc.L("Hotkey to Hold"), TcLoc.T("Set the hotkey to hold to keep the window visible."),
                GatherBuddy.Config.GatherWindowHoldKey,
                k => GatherBuddy.Config.GatherWindowHoldKey = k, Configuration.ValidKeys);
        }

        public static void DrawGatherWindowLockBox()
            => DrawCheckbox(TcLoc.L("Lock Gather Window Position"),
                TcLoc.T("Prevent moving the gather window by dragging it around."),
                GatherBuddy.Config.LockGatherWindow, b => GatherBuddy.Config.LockGatherWindow = b);


        public static void DrawGatherWindowHotkeyInput()
        {
            if (Widget.ModifiableKeySelector(TcLoc.L("Hotkey to Open Gather Window"), TcLoc.T("Set a hotkey to open the Gather Window."), SetInputWidth,
                    GatherBuddy.Config.GatherWindowHotkey, k => GatherBuddy.Config.GatherWindowHotkey = k, Configuration.ValidKeys))
                GatherBuddy.Config.Save();
        }

        public static void DrawMainInterfaceHotkeyInput()
        {
            if (Widget.ModifiableKeySelector(TcLoc.L("Hotkey to Open Main Interface"), TcLoc.T("Set a hotkey to open the main GatherBuddy interface."),
                    SetInputWidth,
                    GatherBuddy.Config.MainInterfaceHotkey, k => GatherBuddy.Config.MainInterfaceHotkey = k, Configuration.ValidKeys))
                GatherBuddy.Config.Save();
        }


        public static void DrawGatherWindowDeleteModifierInput()
        {
            ImGui.SetNextItemWidth(SetInputWidth);
            if (Widget.ModifierSelector(TcLoc.L("Modifier to Delete Items on Right-Click"),
                    TcLoc.T("Set the modifier key to be used while right-clicking items in the gather window to delete them."),
                    GatherBuddy.Config.GatherWindowDeleteModifier, k => GatherBuddy.Config.GatherWindowDeleteModifier = k))
                GatherBuddy.Config.Save();
        }


        public static void DrawAetherytePreference()
        {
            var tmp     = GatherBuddy.Config.AetherytePreference == AetherytePreference.Cost;
            var oldPref = GatherBuddy.Config.AetherytePreference;
            if (ImGui.RadioButton(TcLoc.L("Prefer Cheaper Aetherytes"), tmp))
                GatherBuddy.Config.AetherytePreference = AetherytePreference.Cost;
            var hovered = ImGui.IsItemHovered();
            ImGui.SameLine();
            if (ImGui.RadioButton(TcLoc.L("Prefer Less Travel Time"), !tmp))
                GatherBuddy.Config.AetherytePreference = AetherytePreference.Distance;
            hovered |= ImGui.IsItemHovered();
            if (hovered)
                ImGui.SetTooltip(
                    TcLoc.T("Specify whether you prefer aetherytes that are closer to your target (less travel time)"
                  + " or aetherytes that are cheaper to teleport to when scanning through all available nodes for an item."
                  + " Only matters if the item is not timed and has multiple sources."));

            if (oldPref != GatherBuddy.Config.AetherytePreference)
            {
                GatherBuddy.UptimeManager.ResetLocations();
                GatherBuddy.Config.Save();
            }
        }

        public static void DrawAlarmFormatInput()
            => DrawFormatInput(TcLoc.T("Alarm Chat Format"),
                TcLoc.T("Keep empty to have no chat output.\nCan replace:\n- {Alarm} with the alarm name in brackets.\n- {Item} with the item link.\n- {Offset} with the alarm offset in seconds.\n- {DurationString} with 'will be up for the next ...' or 'is currently up for ...'.\n- {Location} with the map flag link and location name."),
                GatherBuddy.Config.AlarmFormat, Configuration.DefaultAlarmFormat, s => GatherBuddy.Config.AlarmFormat = s);

        public static void DrawIdentifiedGatherableFormatInput()
            => DrawFormatInput(TcLoc.T("Identified Gatherable Chat Format"),
                TcLoc.T("Keep empty to have no chat output.\nCan replace:\n- {Input} with the entered search text.\n- {Item} with the item link."),
                GatherBuddy.Config.IdentifiedGatherableFormat, Configuration.DefaultIdentifiedGatherableFormat,
                s => GatherBuddy.Config.IdentifiedGatherableFormat = s);

        public static void DrawAlwaysMapsBox()
            => DrawCheckbox(TcLoc.L("Always gather maps when available"),      TcLoc.T("GBR will always grab maps first if it sees one in a node"),
                GatherBuddy.Config.AutoGatherConfig.AlwaysGatherMaps, b => GatherBuddy.Config.AutoGatherConfig.AlwaysGatherMaps = b);

        public static void DrawUseExistingAutoHookPresetsBox()
        {
            DrawCheckbox(TcLoc.L("Use existing AutoHook presets"),
                TcLoc.T("Use your own AutoHook presets instead of GBR-generated ones.\n"
              + "Name your preset using the fish's Item ID (e.g., '46188' for Goldentail).\n"
              + "Find Fish IDs by hovering over fish in the Fish tab.\n"
              + "Ignored when 'Use AutoHook Global Preset' is enabled.\n"
              + "Your presets will never be deleted - only GBR-generated presets are cleaned up."),
                GatherBuddy.Config.AutoGatherConfig.UseExistingAutoHookPresets,
                b => GatherBuddy.Config.AutoGatherConfig.UseExistingAutoHookPresets = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("AutoHook")]);
        }

        public static void DrawUseAutoHookGlobalPresetBox()
        {
            DrawCheckbox(TcLoc.L("Use AutoHook Global Preset"),
                TcLoc.T("Clear AutoHook's selected custom preset and let AutoHook use its built-in Global Preset for rod fishing.\n"
              + "This takes precedence over both GBR-generated presets and fish-ID AutoHook presets.\n"
              + "Spearfishing still uses GBR-generated AutoGig presets."),
                GatherBuddy.Config.AutoGatherConfig.UseAutoHookGlobalPreset,
                b => GatherBuddy.Config.AutoGatherConfig.UseAutoHookGlobalPreset = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("AutoHook")]);
        }

        public static void DrawSurfaceSlapConfig()
        {
            DrawCheckbox(TcLoc.L("Enable automatic Surface Slap"),
                TcLoc.T("Automatically enable Surface Slap for non-target fish that share the same bite type as your target fish.\n"
              + "This helps remove unwanted fish to increase catch rates of your target."),
                GatherBuddy.Config.AutoGatherConfig.EnableSurfaceSlap,
                b => GatherBuddy.Config.AutoGatherConfig.EnableSurfaceSlap = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.EnableSurfaceSlap)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.SurfaceSlapGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Surface Slap when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.SurfaceSlapGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.SurfaceSlapGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.SurfaceSlapGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.SurfaceSlapGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Surface Slap will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawIdenticalCastConfig()
        {
            DrawCheckbox(TcLoc.L("Enable automatic Identical Cast"),
                TcLoc.T("Automatically enable Identical Cast for your target fish to increase catch rates.\n"
              + "Identical Cast improves catch rate when used on the same fishing hole."),
                GatherBuddy.Config.AutoGatherConfig.EnableIdenticalCast,
                b => GatherBuddy.Config.AutoGatherConfig.EnableIdenticalCast = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.EnableIdenticalCast)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.IdenticalCastGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Identical Cast when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.IdenticalCastGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below##IdenticalCast"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.IdenticalCastGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.IdenticalCastGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold##IdenticalCast"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.IdenticalCastGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Identical Cast will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawAmbitiousLureConfig()
        {
            DrawCheckbox(TcLoc.L("Enable automatic Ambitious Lure"),
                TcLoc.T("Automatically enable Ambitious Lure for fish that use Powerful Hookset."),
                GatherBuddy.Config.AutoGatherConfig.EnableAmbitiousLure,
                b => GatherBuddy.Config.AutoGatherConfig.EnableAmbitiousLure = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.EnableAmbitiousLure)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.AmbitiousLureGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Ambitious Lure when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.AmbitiousLureGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below##AmbitiousLure"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.AmbitiousLureGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.AmbitiousLureGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold##AmbitiousLure"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.AmbitiousLureGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Ambitious Lure will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawModestLureConfig()
        {
            DrawCheckbox(TcLoc.L("Enable automatic Modest Lure"),
                TcLoc.T("Automatically enable Modest Lure for fish that use Precision Hookset."),
                GatherBuddy.Config.AutoGatherConfig.EnableModestLure,
                b => GatherBuddy.Config.AutoGatherConfig.EnableModestLure = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.EnableModestLure)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.ModestLureGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Modest Lure when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.ModestLureGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below##ModestLure"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.ModestLureGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.ModestLureGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold##ModestLure"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.ModestLureGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Modest Lure will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawUseHookTimersBox()
        {
            DrawCheckbox(TcLoc.L("Use Hook Timers in AutoHook Presets"),
                TcLoc.T("Enable bite timer windows in generated AutoHook presets."),
                GatherBuddy.Config.AutoGatherConfig.UseHookTimers,
                b => GatherBuddy.Config.AutoGatherConfig.UseHookTimers = b);
            ImGui.SameLine();
            ImGuiEx.PluginAvailabilityIndicator([new("AutoHook")]);
        }

        public static void DrawAutoCollectablesFishingBox()
            => DrawCheckbox(TcLoc.L("Auto Collectables"),
                TcLoc.T("Auto accept/decline collectable fish based on minimum collectability."),
                GatherBuddy.Config.AutoGatherConfig.AutoCollectablesFishing,
                b => GatherBuddy.Config.AutoGatherConfig.AutoCollectablesFishing = b);

        public static void DrawDeferRepairDuringFishingBuffsBox()
            => DrawCheckbox(TcLoc.L("Defer repairs during fishing buffs"),
                TcLoc.T("Prevents GBR from stopping fishing for repairs when you have active fishing skill buffs.\n"
              + "Buffs like Patience, Surface Slap, Identical Cast, Prize Catch, etc. will be respected."),
                GatherBuddy.Config.AutoGatherConfig.DeferRepairDuringFishingBuffs,
                b => GatherBuddy.Config.AutoGatherConfig.DeferRepairDuringFishingBuffs = b);

        public static void DrawDeferReductionDuringFishingBuffsBox()
            => DrawCheckbox(TcLoc.L("Defer aetherial reduction during fishing buffs"),
                TcLoc.T("Prevents GBR from stopping fishing for aetherial reduction when you have active fishing skill buffs."),
                GatherBuddy.Config.AutoGatherConfig.DeferReductionDuringFishingBuffs,
                b => GatherBuddy.Config.AutoGatherConfig.DeferReductionDuringFishingBuffs = b);

        public static void DrawDeferMateriaExtractionDuringFishingBuffsBox()
            => DrawCheckbox(TcLoc.L("Defer materia extraction during fishing buffs"),
                TcLoc.T("Prevents GBR from stopping fishing for materia extraction when you have active fishing skill buffs."),
                GatherBuddy.Config.AutoGatherConfig.DeferMateriaExtractionDuringFishingBuffs,
                b => GatherBuddy.Config.AutoGatherConfig.DeferMateriaExtractionDuringFishingBuffs = b);

        public static void DrawFishingCordialConfig()
        {
            DrawCheckbox(TcLoc.L("Use Cordial"),
                TcLoc.T("Automatically use cordials in generated fishing presets when GP falls below the minimum threshold."),
                GatherBuddy.Config.AutoGatherConfig.UseCordialForFishing,
                b => GatherBuddy.Config.AutoGatherConfig.UseCordialForFishing = b);

            if (GatherBuddy.Config.AutoGatherConfig.UseCordialForFishing)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(150);
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.CordialForFishingGPThreshold;
                if (ImGui.DragInt(TcLoc.L("GP Threshold"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.CordialForFishingGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Use cordial when GP falls below this threshold (prevents overcapping)."));
                ImGui.Unindent();
            }
        }

        public static void DrawUsePatienceBox()
            => DrawCheckbox(TcLoc.L("Use Patience/Patience II"),
                TcLoc.T("Automatically use Patience/Patience II in generated fishing presets when fishing for:\n"
              + "• Fish requiring mooch chains\n"
              + "• Collectable fish\n"
              + "• Fish that can be used for aetherial reduction"),
                GatherBuddy.Config.AutoGatherConfig.UsePatience,
                b => GatherBuddy.Config.AutoGatherConfig.UsePatience = b);

        public static void DrawPrizeCatchConfig()
        {
            DrawCheckbox(TcLoc.L("Use Prize Catch"),
                TcLoc.T("Automatically use Prize Catch in generated fishing presets.\n"
              + "Recommended for mooching or Surface Slap fishing."),
                GatherBuddy.Config.AutoGatherConfig.UsePrizeCatch,
                b => GatherBuddy.Config.AutoGatherConfig.UsePrizeCatch = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.UsePrizeCatch)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.PrizeCatchGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Prize Catch when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.PrizeCatchGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below##PrizeCatch"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.PrizeCatchGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.PrizeCatchGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold##PrizeCatch"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.PrizeCatchGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Prize Catch will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawChumConfig()
        {
            DrawCheckbox(TcLoc.L("Use Chum"),
                TcLoc.T("Automatically use Chum in generated fishing presets."),
                GatherBuddy.Config.AutoGatherConfig.UseChum,
                b => GatherBuddy.Config.AutoGatherConfig.UseChum = b);
            
            if (GatherBuddy.Config.AutoGatherConfig.UseChum)
            {
                ImGui.Indent();
                
                var gpAbove = GatherBuddy.Config.AutoGatherConfig.ChumGPAbove;
                if (ImGui.RadioButton(TcLoc.L("Use Chum when GP is Above"), gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.ChumGPAbove = true;
                    GatherBuddy.Config.Save();
                }
                
                ImGui.SameLine();
                if (ImGui.RadioButton(TcLoc.L("Below##Chum"), !gpAbove))
                {
                    GatherBuddy.Config.AutoGatherConfig.ChumGPAbove = false;
                    GatherBuddy.Config.Save();
                }
                
                var gpThreshold = GatherBuddy.Config.AutoGatherConfig.ChumGPThreshold;
                ImGui.SetNextItemWidth(SetInputWidth);
                if (ImGui.DragInt(TcLoc.L("GP Threshold##Chum"), ref gpThreshold, 1, 0, 10000))
                {
                    GatherBuddy.Config.AutoGatherConfig.ChumGPThreshold = Math.Max(0, gpThreshold);
                    GatherBuddy.Config.Save();
                }
                ImGuiUtil.HoverTooltip(TcLoc.T("Chum will be used when your GP is above/below this threshold."));
                
                ImGui.Unindent();
            }
        }

        public static void DrawFishingConsumablesConfig()
        {
            DrawCheckbox(TcLoc.L("Use Food"),
                TcLoc.T("Automatically use configured food when food buff expires (only when NOT fishing or no active fishing buffs)."),
                GatherBuddy.Config.AutoGatherConfig.UseFood,
                b => GatherBuddy.Config.AutoGatherConfig.UseFood = b);

            if (GatherBuddy.Config.AutoGatherConfig.UseFood)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(150);
                DrawConsumableCombo(TcLoc.L("Select food"), AutoGather.AutoGather.PossibleFoods, 
                    GatherBuddy.Config.AutoGatherConfig.FoodItemId, 
                    id => 
                    {
                        GatherBuddy.Config.AutoGatherConfig.FoodItemId = id;
                        GatherBuddy.Config.Save();
                    });
                ImGui.Unindent();
            }

            DrawCheckbox(TcLoc.L("Use Medicine"),
                TcLoc.T("Automatically use configured medicine (like Draft of Spiritbond) when medicine buff expires (only when NOT fishing or no active fishing buffs)."),
                GatherBuddy.Config.AutoGatherConfig.UseMedicine,
                b => GatherBuddy.Config.AutoGatherConfig.UseMedicine = b);

            if (GatherBuddy.Config.AutoGatherConfig.UseMedicine)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(150);
                DrawConsumableCombo(TcLoc.L("Select medicine"), AutoGather.AutoGather.PossiblePotions, 
                    GatherBuddy.Config.AutoGatherConfig.MedicineItemId, 
                    id => 
                    {
                        GatherBuddy.Config.AutoGatherConfig.MedicineItemId = id;
                        GatherBuddy.Config.Save();
                    });
                ImGui.Unindent();
            }
        }

        private static void DrawConsumableCombo(string label, Lumina.Excel.Sheets.Item[] items, uint currentItemId, Action<uint> onChanged)
        {
            var list = items
                .SelectMany(item => new[]
                {
                    (item, rowid: item.RowId, isHq: false),
                    (item, rowid: item.RowId + 1_000_000, isHq: true)
                })
                .Where(x => !x.isHq || x.item.CanBeHq)
                .Select(x => (name: ItemUtil.GetItemName(x.rowid, includeIcon: true).ExtractText(), x.rowid, count: AutoGather.AutoGather.GetInventoryItemCount(x.rowid)))
                .Where(x => !string.IsNullOrEmpty(x.name))
                .OrderBy(x => x.count == 0)
                .ThenBy(x => x.name)
                .Select(x => x with { name = $"{x.name} ({x.count})" })
                .ToList();

            var selected = (currentItemId > 0 ? list.FirstOrDefault(x => x.rowid == currentItemId).name : null) ?? string.Empty;
            using var combo = ImRaii.Combo(label, selected);
            if (combo)
            {
                if (ImGui.Selectable(string.Empty, currentItemId <= 0))
                {
                    onChanged(0);
                }

                bool? separatorState = null;
                foreach (var (itemname, rowid, count) in list)
                {
                    if (count != 0)
                        separatorState = true;
                    else if (separatorState ?? false)
                    {
                        ImGui.Separator();
                        separatorState = false;
                    }

                    if (ImGui.Selectable(itemname, currentItemId == rowid))
                    {
                        onChanged(rowid);
                    }
                }
            }
        }
        
        public static void DrawDiademAutoAetherCannonBox()
            => DrawCheckbox(TcLoc.L("Diadem Auto-Aethercannon"),
                TcLoc.T("Automatically target and fire aethercannon at nearby enemies when gauge is ready (≥200).\n"
              + "Only fires while not pathing/navigating. 2-second cooldown between uses."),
                GatherBuddy.Config.AutoGatherConfig.DiademAutoAetherCannon,
                b => GatherBuddy.Config.AutoGatherConfig.DiademAutoAetherCannon = b);

        public static void DrawDiademWindmireJumps()
            => DrawCheckbox(TcLoc.L("Diadem Windmire Jumps"),
                TcLoc.T("Allows the use of Windmires for jumping between islands in the Diadem.\n" +
                "Windmires will only be used when they provide a significant distance advantage over normal movement."),
                GatherBuddy.Config.AutoGatherConfig.DiademWindmireJumps,
                b => GatherBuddy.Config.AutoGatherConfig.DiademWindmireJumps = b);
        
        public static void DrawDiademFarmCloudedNodes()
            => DrawCheckbox(TcLoc.L("Re-enter The Diadem to Reset Clouded Nodes"),
                TcLoc.T("After gathering umbral items from a clouded node, re-enter the instance to make the node reappear."),
                GatherBuddy.Config.AutoGatherConfig.DiademFarmCloudedNodes,
                b => GatherBuddy.Config.AutoGatherConfig.DiademFarmCloudedNodes = b);

        public static void DrawManualPresetGenerator()
        {
            ImGui.Separator();
            ImGui.TextUnformatted(TcLoc.T("Manual Preset Generator"));
            ImGui.Spacing();
            
            var availableFish = GatherBuddy.GameData.Fishes.Values.Where(f => !f.IsSpearFish).ToList();
            
            ImGui.TextUnformatted(TcLoc.T("Select Target Fish:"));
            ImGui.SetNextItemWidth(SetInputWidth);
            
            if (ImGui.BeginCombo("###FishSelector", _selectedFish?.Name[GatherBuddy.Language] ?? "None"))
            {
                ImGui.SetNextItemWidth(SetInputWidth - 20);
                ImGui.InputTextWithHint("###FishFilter", TcLoc.T("Search..."), ref _fishFilterText, 100);
                ImGui.Separator();
                
                using (var child = ImRaii.Child("###FishList", new Vector2(0, 200 * ImGuiHelpers.GlobalScale), false))
                {
                    for (int i = 0; i < availableFish.Count; i++)
                    {
                        var fish = availableFish[i];
                        var fishName = fish.Name[GatherBuddy.Language];
                        
                        if (_fishFilterText.Length > 0 && !fishName.ToLower().Contains(_fishFilterText.ToLower()))
                            continue;
                        
                        using var id = ImRaii.PushId($"{fish.ItemId}###{i}");
                        if (ImGui.Selectable(fishName, _selectedFish?.ItemId == fish.ItemId))
                        {
                            _selectedFish = fish;
                            _presetName = fish.ItemId.ToString();
                            _fishFilterText = "";
                            ImGui.CloseCurrentPopup();
                        }
                    }
                }
                
                ImGui.EndCombo();
            }
            
            if (_selectedFish != null)
            {
                ImGui.Spacing();
                ImGui.TextUnformatted(TcLoc.T("Preset Name:"));
                ImGui.SetNextItemWidth(SetInputWidth);
                ImGui.InputText("###PresetNameInput", ref _presetName, 64);
                ImGuiUtil.HoverTooltip(TcLoc.T("The preset name should match the fish's Item ID for GBR to use it automatically."));
                
                ImGui.Spacing();
                if (ImGui.Button(TcLoc.L("Generate Preset")))
                {
                    GenerateManualPreset(_selectedFish, _presetName);
                }
            }
        }
        
        private static void GenerateManualPreset(Fish fish, string presetName)
        {
            if (string.IsNullOrWhiteSpace(presetName))
                presetName = fish.ItemId.ToString();
            
            var success = AutoHookIntegration.AutoHookService.ExportPresetToAutoHook(presetName, [fish], _base.MatchConfigPreset(fish));
            
            if (success)
            {
                if (fish.Predators.Length > 0 && fish.Predators.All(p => !p.Item1.IsSpearFish))
                {
                    Dalamud.Chat.Print($"[GatherBuddy] Generated 2 presets for {fish.Name[GatherBuddy.Language]}: '{presetName}_Predators' and '{presetName}_Target'");
                }
                else
                {
                    Dalamud.Chat.Print($"[GatherBuddy] Generated preset '{presetName}' for {fish.Name[GatherBuddy.Language]}");
                }
            }
            else
            {
                Dalamud.Chat.PrintError($"[GatherBuddy] Failed to generate preset for {fish.Name[GatherBuddy.Language]}");
            }
        }
    }

    private string _configSearch       = string.Empty;
    private int    _selectedConfigPage  = 0;

    private readonly record struct ConfigEntry(string SearchText, Action<ConfigLayout> Draw)
    {
        public ConfigEntry(string searchText, Action draw)
            : this(searchText, _ => draw())
        { }
    }
    private readonly record struct ConfigPage(string Category, string Name, ConfigEntry[] Entries);
    private readonly record struct ConfigLayout(int Depth)
    {
        public static ConfigLayout Root { get; } = new(0);

        public ConfigLayout Child => new(Depth + 1);

        public void Draw(ConfigEntry entry)
        {
            using var indent = PushConfigIndent(Depth);
            entry.Draw(this);
        }

        public void Draw(Action draw)
        {
            using var indent = PushConfigIndent(Depth);
            draw();
        }
    }

    private readonly struct ConfigIndentScope : IDisposable
    {
        private readonly float _amount;

        public ConfigIndentScope(float amount)
        {
            _amount = amount;
            ImGui.Indent(amount);
        }

        public void Dispose()
        {
            if (_amount > 0f)
                ImGui.Unindent(_amount);
        }
    }

    private static readonly ConfigPage[] ConfigPages = BuildConfigPages();

    private static ConfigIndentScope PushConfigIndent(int depth)
    {
        if (depth <= 0)
            return default;

        return new ConfigIndentScope(depth * ImGui.GetStyle().IndentSpacing);
    }

    private static ConfigPage[] BuildConfigPages() =>
    [
        new("Auto-Gather", "General",
        [
            new("Select Mount",                                   AutoGatherUI.DrawMountSelector),
            new("Mount Up Distance",                              ConfigFunctions.DrawMountUpDistance),
            new("Landing Distance",                               ConfigFunctions.DrawLandingDistance),
            new("Move while mounting up",                         ConfigFunctions.DrawMoveWhileMounting),
            new("Play a sound when done gathering Playback Volume",
                layout =>
                {
                    ConfigFunctions.DrawHonkModeBox();
                    if (GatherBuddy.Config.AutoGatherConfig.HonkMode)
                        layout.Child.Draw(ConfigFunctions.DrawHonkVolumeSlider);
                }),
            new("Check Retainer Inventories",                     ConfigFunctions.DrawCheckRetainersBox),
            new("Teleport to next timed item",                    ConfigFunctions.DrawTeleportToNextNodeBox),
            new("Go home when done Go home when idle",            ConfigFunctions.DrawGoHomeBox),
            new("Gather any crystals when The Giving Land is off cooldown", ConfigFunctions.DrawUseGivingLandOnCooldown),
            new("Use skills for fallback items",                  ConfigFunctions.DrawUseSkillsForFallabckBox),
            new("Abandon nodes without needed items",             ConfigFunctions.DrawAbandonNodesBox),
            new("Always gather maps when available",              ConfigFunctions.DrawAlwaysMapsBox),
        ]),
        new("Auto-Gather", "Fishing",
        [
            new("Use AutoHook Global Preset",                    ConfigFunctions.DrawUseAutoHookGlobalPresetBox),
            new("Use existing AutoHook presets",                  ConfigFunctions.DrawUseExistingAutoHookPresetsBox),
            new("Max Fishing Spot Minutes",                       ConfigFunctions.DrawFishingSpotMinutes),
            new("Opt-in to fishing data collection",              ConfigFunctions.DrawFishCollectionBox),
            new("Auto Collectables",                              ConfigFunctions.DrawAutoCollectablesFishingBox),
            new("Defer repairs during fishing buffs",             ConfigFunctions.DrawDeferRepairDuringFishingBuffsBox),
            new("Defer aetherial reduction during fishing buffs", ConfigFunctions.DrawDeferReductionDuringFishingBuffsBox),
            new("Defer materia extraction during fishing buffs",  ConfigFunctions.DrawDeferMateriaExtractionDuringFishingBuffsBox),
            new("Use Hook Timers in AutoHook Presets",            ConfigFunctions.DrawUseHookTimersBox),
            new("Manual Preset Generator",                        ConfigFunctions.DrawManualPresetGenerator),
        ]),
        new("Auto-Gather", "Advanced",
        [
            new("Repair gear when needed Repair Threshold",
                layout =>
                {
                    ConfigFunctions.DrawRepairBox();
                    if (GatherBuddy.Config.AutoGatherConfig.DoRepair)
                        layout.Child.Draw(ConfigFunctions.DrawRepairThreshold);
                }),
            new("Enable materia extraction",                      ConfigFunctions.DrawMaterialExtraction),
            new("Enable Aetherial Reduction Always Reduce All Items",
                layout =>
                {
                    ConfigFunctions.DrawAetherialReduction();
                    if (GatherBuddy.Config.AutoGatherConfig.DoReduce)
                        layout.Child.Draw(ConfigFunctions.DrawAlwaysReduceAllItemsBox);
                }),
            new("Wait for AutoRetainer Multi-mode AutoRetainer Threshold Delay AutoRetainer for timed nodes",
                layout =>
                {
                    ConfigFunctions.DrawAutoretainerBox();
                    if (GatherBuddy.Config.AutoGatherConfig.AutoRetainerMultiMode)
                    {
                        layout.Child.Draw(ConfigFunctions.DrawAutoretainerThreshold);
                        layout.Child.Draw(ConfigFunctions.DrawAutoretainerTimedNodeDelayBox);
                    }
                }),
            new("Diadem Auto-Aethercannon",                       ConfigFunctions.DrawDiademAutoAetherCannonBox),
            new("Diadem Windmire Jumps",                          ConfigFunctions.DrawDiademWindmireJumps),
            new("Re-enter The Diadem to Reset Clouded Nodes",     ConfigFunctions.DrawDiademFarmCloudedNodes),
            new("Item Sorting Method",                            ConfigFunctions.DrawSortingMethodCombo),
            new("Lifestream Command",                             ConfigFunctions.DrawLifestreamCommandTextInput),
            new("Anti-Stuck Cooldown",                            ConfigFunctions.DrawAntiStuckCooldown),
            new("Stuck Threshold",                                ConfigFunctions.DrawStuckThreshold),
            new("Timed Node Precognition",                        ConfigFunctions.DrawTimedNodePrecog),
            new("Execution delay Milliseconds",                   ConfigFunctions.DrawExecutionDelay),
            new("Enable Gathering Window Interaction",            ConfigFunctions.DrawAutoGatherBox),
            new("Disable map marker navigation",                  ConfigFunctions.DrawUseFlagBox),
            new("Use vnavmesh Navigation",                        ConfigFunctions.DrawUseNavigationBox),
            new("Force Walking",                                  ConfigFunctions.DrawForceWalkingBox),
            new("Disable Random Landing Positions",               ConfigFunctions.DrawDisableRandomLandingPositionsBox),
        ]),
        new("General", "Gather Command",
        [
            new("Preferred Job No Preference Miner Botanist",     ConfigFunctions.DrawPreferredJobSelect),
            new("Enable Gear Change",                             ConfigFunctions.DrawGearChangeBox),
            new("Enable Teleport",                                ConfigFunctions.DrawTeleportBox),
            new("Open Map With Location",                         ConfigFunctions.DrawMapOpenBox),
            new("Place Flag Marker on Map",                       ConfigFunctions.DrawPlaceMarkerBox),
            new("Place Custom Waymarks",                          ConfigFunctions.DrawPlaceWaymarkBox),
            new("Prefer Cheaper Aetherytes Prefer Less Travel Time", ConfigFunctions.DrawAetherytePreference),
            new("Skip Nearby Teleports",                          ConfigFunctions.DrawSkipTeleportBox),
            new("Add In-Game Context Menus",                      ConfigFunctions.DrawContextMenuBox),
        ]),
        new("General", "Set Names",
        [
            new("Miner Set",    () => ConfigFunctions.DrawSetInput("Miner",    GatherBuddy.Config.MinerSetName,    s => GatherBuddy.Config.MinerSetName    = s)),
            new("Botanist Set", () => ConfigFunctions.DrawSetInput("Botanist", GatherBuddy.Config.BotanistSetName, s => GatherBuddy.Config.BotanistSetName = s)),
            new("Fisher Set",   () => ConfigFunctions.DrawSetInput("Fisher",   GatherBuddy.Config.FisherSetName,   s => GatherBuddy.Config.FisherSetName   = s)),
        ]),
        new("General", "Alarms",
        [
            new("Enable Alarms",                                  ConfigFunctions.DrawAlarmToggle),
            new("Enable Alarms in Duty",                          ConfigFunctions.DrawAlarmsInDutyToggle),
            new("Enable Alarms Only In-Game",                     ConfigFunctions.DrawAlarmsOnlyWhenLoggedInToggle),
            new("Weather Change Alarm",                           ConfigFunctions.DrawWeatherAlarmPicker),
            new("Eorzea Hour Change Alarm",                       ConfigFunctions.DrawHourAlarmPicker),
        ]),
        new("General", "Messages",
        [
            new("Chat Type for Messages",                         ConfigFunctions.DrawPrintTypeSelector),
            new("Chat Type for Errors",                           ConfigFunctions.DrawErrorTypeSelector),
            new("Print Map Location",                             ConfigFunctions.DrawMapMarkerPrintBox),
            new("Print Node Uptimes On Gather",                   ConfigFunctions.DrawPrintUptimesBox),
            new("Print Clipboard Information",                    ConfigFunctions.DrawPrintClipboardBox),
            new("Alarm Chat Format",                              ConfigFunctions.DrawAlarmFormatInput),
            new("Identified Gatherable Chat Format",              ConfigFunctions.DrawIdentifiedGatherableFormatInput),
        ]),
        new("Interface", "Config Window",
        [
            new("Open Config UI On Start",                        ConfigFunctions.DrawOpenOnStartBox),
            new("Escape Closes Main Window",                      ConfigFunctions.DrawRespectEscapeBox),
            new("Lock Config UI Movement",                        ConfigFunctions.DrawLockPositionBox),
            new("Lock Config UI Size",                            ConfigFunctions.DrawLockResizeBox),
            new("Show Names in Weather Tab",                      ConfigFunctions.DrawWeatherTabNamesBox),
            new("Show Status Line",                               ConfigFunctions.DrawShowStatusLineBox),
            new("Hide GatherClippy Button",                       ConfigFunctions.DrawHideClippyBox),
            new("Hotkey to Open Main Interface",                  ConfigFunctions.DrawMainInterfaceHotkeyInput),
            new("Upcoming Windows Uptime Count",                 ConfigFunctions.DrawUpcomingUptimesCount),
        ]),
        new("Interface", "Fish Timer",
        [
            new("Keep Fish Records",                              ConfigFunctions.DrawKeepRecordsBox),
            new("Use Local Time in Records",                      ConfigFunctions.DrawShowLocalTimeInRecordsBox),
            new("Show Fish Timer",                                ConfigFunctions.DrawFishTimerBox),
            new("Edit Fish Timer",                                ConfigFunctions.DrawFishTimerEditBox),
            new("Enable Fish Timer Clickthrough",                 ConfigFunctions.DrawFishTimerClickthroughBox),
            new("Hide Uncaught Fish in Fish Timer",               ConfigFunctions.DrawFishTimerHideBox),
            new("Hide Unavailable Fish in Fish Timer",            ConfigFunctions.DrawFishTimerHideBox2),
            new("Show Uptimes in Fish Timer",                     ConfigFunctions.DrawFishTimerUptimesBox),
            new("Fish Timer Bite Time Scale",                     ConfigFunctions.DrawFishTimerScale),
            new("Fish Timer Interval Separators",                 ConfigFunctions.DrawFishTimerIntervals),
            new("Fish Timer Interval Rounding",                   ConfigFunctions.DrawFishTimerIntervalsRounding),
            new("Hide Catch Popup",                               ConfigFunctions.DrawHideFishPopupBox),
            new("Show Collectable Hints",                         ConfigFunctions.DrawCollectableHintPopupBox),
            new("Show Multi Hook Hints",                          ConfigFunctions.DrawDoubleHookHintPopupBox),
        ]),
        new("Interface", "Fish Stats",
        [
            new("Enable Fish Stats",                              ConfigFunctions.DrawEnableFishStats),
            new("Copy Time Stats when reporting",                 ConfigFunctions.DrawEnableReportTime),
            new("Copy Sizes Stats when reporting",                ConfigFunctions.DrawEnableReportSize),
            new("Copy Multi Hook Stats when reporting",           ConfigFunctions.DrawEnableReportMulti),
            new("Enable Graphs",                                  ConfigFunctions.DrawEnableGraphs),
        ]),
        new("Interface", "Gather Window",
        [
            new("Show Gather Window",                             ConfigFunctions.DrawShowGatherWindowBox),
            new("Anchor Gather Window to Bottom Left",            ConfigFunctions.DrawGatherWindowAnchorBox),
            new("Show Gather Window Timers",                      ConfigFunctions.DrawGatherWindowTimersBox),
            new("Show Active Alarms in Gather Window",            ConfigFunctions.DrawGatherWindowAlarmsBox),
            new("Sort Gather Window by Uptime",                   ConfigFunctions.DrawSortGatherWindowBox),
            new("Show Only Available Items",                      ConfigFunctions.DrawGatherWindowShowOnlyAvailableBox),
            new("Hide Completed Items",                           ConfigFunctions.DrawHideGatherWindowCompletedItemsBox),
            new("Hide Gather Window in Duty",                     ConfigFunctions.DrawHideGatherWindowInDutyBox),
            new("Only Show Gather Window if Holding Key",         ConfigFunctions.DrawGatherWindowHoldKey),
            new("Lock Gather Window Position",                    ConfigFunctions.DrawGatherWindowLockBox),
            new("Hotkey to Open Gather Window",                   ConfigFunctions.DrawGatherWindowHotkeyInput),
            new("Modifier to Delete Items on Right-Click",        ConfigFunctions.DrawGatherWindowDeleteModifierInput),
        ]),
        new("Interface", "Spearfishing",
        [
            new("Show Spearfishing Helper",                       ConfigFunctions.DrawSpearfishHelperBox),
            new("Show Fish Name Overlay",                         ConfigFunctions.DrawSpearfishNamesBox),
            new("Show Speed of Fish in Overlay",                  ConfigFunctions.DrawSpearfishSpeedBox),
            new("Show List of Available Fish",                    ConfigFunctions.DrawAvailableSpearfishBox),
            new("Show Speed and Size as Text",                    ConfigFunctions.DrawSpearfishIconsAsTextBox),
            new("Show Center Line",                               ConfigFunctions.DrawSpearfishCenterLineBox),
            new("Show Fish Names in Fixed Position",              ConfigFunctions.DrawSpearfishFishNameFixed),
            new("Fish Name Position Percentage",                  ConfigFunctions.DrawSpearfishFishNamePercentage),
        ]),
        new("", "Colors",
        [
            new("Colors", DrawAllColors),
        ]),
    ];

    private static void DrawAllColors()
    {
        foreach (var color in Enum.GetValues<ColorId>())
        {
            var (defaultColor, name, description) = color.Data();
            var currentColor = GatherBuddy.Config.Colors.TryGetValue(color, out var current) ? current : defaultColor;
            if (Widget.ColorPicker(name, description, currentColor, c => GatherBuddy.Config.Colors[color] = c, defaultColor))
                GatherBuddy.Config.Save();
        }

        ImGui.NewLine();

        if (Widget.PaletteColorPicker(TcLoc.T("Names in Chat"),         Vector2.One * ImGui.GetFrameHeight(), GatherBuddy.Config.SeColorNames,
                Configuration.DefaultSeColorNames,    Configuration.ForegroundColors, out var idx))
            GatherBuddy.Config.SeColorNames = idx;
        if (Widget.PaletteColorPicker(TcLoc.T("Commands in Chat"),      Vector2.One * ImGui.GetFrameHeight(), GatherBuddy.Config.SeColorCommands,
                Configuration.DefaultSeColorCommands, Configuration.ForegroundColors, out idx))
            GatherBuddy.Config.SeColorCommands = idx;
        if (Widget.PaletteColorPicker(TcLoc.T("Arguments in Chat"),     Vector2.One * ImGui.GetFrameHeight(), GatherBuddy.Config.SeColorArguments,
                Configuration.DefaultSeColorArguments, Configuration.ForegroundColors, out idx))
            GatherBuddy.Config.SeColorArguments = idx;
        if (Widget.PaletteColorPicker(TcLoc.T("Alarm Message in Chat"), Vector2.One * ImGui.GetFrameHeight(), GatherBuddy.Config.SeColorAlarm,
                Configuration.DefaultSeColorAlarm,    Configuration.ForegroundColors, out idx))
            GatherBuddy.Config.SeColorAlarm = idx;
    }


    private void DrawConfigTab()
    {
        using var id  = ImRaii.PushId("Config");
        using var tab = ImRaii.TabItem(TcLoc.L("Config"));
        ImGuiUtil.HoverTooltip(TcLoc.T("Set up your very own GatherBuddy to your meticulous specifications.\n"
          + "If you treat him well, he might even become a real boy."));

        if (!tab)
            return;

        ConfigFunctions._base = this;

        var leftPanelWidth = 175f * Scale;

        {
            using var leftChild = ImRaii.Child("##ConfigLeft", new Vector2(leftPanelWidth, 0), true);
            if (leftChild)
            {
                ImGui.SetNextItemWidth(-1);
                ImGui.InputTextWithHint("##ConfigSearch", TcLoc.T("Search settings..."), ref _configSearch, 256);
                ImGui.Separator();
                DrawConfigPageSelector();
            }
        }

        ImGui.SameLine();

        using var rightChild = ImRaii.Child("##ConfigRight", Vector2.Zero, false);
        if (!rightChild)
            return;
        var padding = ImGui.GetStyle().WindowPadding;
        ImGui.SetCursorPosY(padding.Y);

        if (!string.IsNullOrWhiteSpace(_configSearch))
            DrawConfigSearchResults();
        else
            DrawConfigPage(ConfigPages[_selectedConfigPage]);
    }

    private void DrawConfigPageSelector()
    {
        var lastCategory = string.Empty;
        for (var i = 0; i < ConfigPages.Length; i++)
        {
            var page = ConfigPages[i];
            if (page.Category != lastCategory)
            {
                if (lastCategory.Length > 0)
                    ImGui.Spacing();
                if (page.Category.Length > 0)
                {
                    ImGui.TextDisabled(TcLoc.T(page.Category).ToUpperInvariant());
                    ImGui.Separator();
                }
                lastCategory = page.Category;
            }

            var isSelected = _selectedConfigPage == i;
            if (ImGui.Selectable(TcLoc.L(page.Name), isSelected) && !isSelected)
            {
                _selectedConfigPage = i;
                _configSearch       = string.Empty;
            }
        }
    }

    private void DrawConfigSearchResults()
    {
        var query = _configSearch.Trim();
        var any   = false;
        var layout = ConfigLayout.Root;

        foreach (var page in ConfigPages)
        {
            var hasMatch = false;
            foreach (var entry in page.Entries)
            {
                if (entry.SearchText.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    hasMatch = true;
                    break;
                }
            }

            if (!hasMatch) continue;

            if (any)
                ImGui.Spacing();
            any = true;

            var header = page.Category.Length > 0 ? $"{TcLoc.T(page.Category)}: {TcLoc.T(page.Name)}" : TcLoc.T(page.Name);
            DrawConfigSearchHeader(header);

            foreach (var entry in page.Entries)
                if (entry.SearchText.Contains(query, StringComparison.OrdinalIgnoreCase))
                    layout.Draw(entry);
        }

        if (!any)
        {
            var startY = ImGui.GetCursorPosY();
            ImGui.AlignTextToFramePadding();
            ImGui.TextDisabled(TcLoc.T("No settings matched your search."));
            var targetY = startY + ImGui.GetFrameHeightWithSpacing();
            if (ImGui.GetCursorPosY() < targetY)
                ImGui.SetCursorPosY(targetY);
        }
    }

    private static void DrawConfigSearchHeader(string header)
    {
        var startY = ImGui.GetCursorPosY();
        var startX = ImGui.GetCursorPosX();
        ImGui.AlignTextToFramePadding();
        ImGui.TextDisabled(header.ToUpperInvariant());
        var targetY = startY + ImGui.GetFrameHeightWithSpacing();
        if (ImGui.GetCursorPosY() < targetY)
            ImGui.SetCursorPosY(targetY);
        ImGui.Separator();
        ImGui.SetCursorPosX(startX);
    }

    private static void DrawConfigPage(ConfigPage page)
    {
        var layout = ConfigLayout.Root;
        foreach (var entry in page.Entries)
            layout.Draw(entry);
    }
}

