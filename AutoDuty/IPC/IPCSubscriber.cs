using ECommons.EzIpcManager;
using ECommons.Reflection;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using System.Globalization;
using System.Numerics;
using static ECommons.IPC.ECommonsIPC;

// ReSharper disable InconsistentNaming
#nullable disable

namespace AutoDuty.IPC;
using System;
using System.Collections.Generic;
using System.Linq;
using Configurations;
using Data;
using ECommons.GameFunctions;
using ECommons.IPC.Subscribers.AutoRetainer;
using ECommons.IPC.Subscribers.Lifestream;
using ECommons.IPC.Subscribers.RotationSolverReborn;
using ECommons.IPC.Subscribers.Skippy;
using Helpers;
using Logging;
using Newtonsoft.Json;
using WrathCombo.API;
using WrathCombo.API.Enum;

internal static class AutoRetainer_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("AutoRetainer");

    internal static bool IsBusy() => 
        AutoRetainer.IsBusy();
    internal static bool AreAnyRetainersAvailableForCurrentChara() => 
        AutoRetainer.AreAnyRetainersAvailableForCurrentChara();

    internal static void AbortAllTasks() =>
        AutoRetainer.AbortAllTasks();

    internal static void EnableMultiMode() =>
        AutoRetainer.EnableMultiMode();

    internal static void EnqueueGCInitiation() =>
        AutoRetainer.EnqueueInitiation();

    internal static void EnableSingleMultiMode(MultiModeType? type) => 
        AutoRetainer.EnableSingleMultiMode(type);

    internal static bool GetMultiModeState() =>
        AutoRetainer.GetMultiModeStatus();

    public static bool RetainersAvailable(long remainingTime)
    {
        if (IsEnabled)
        {
            long? remaining = AutoRetainer.GetClosestRetainerVentureSecondsRemaining(Player.CID);
            ADLogging.Debug($"AutoRetainer IPC - Closest Retainer Venture Remaining Time: {remaining}");
            return remaining < remainingTime;
        }

        return false;
    }
}

internal static class BossMod_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("BossMod");

    public static bool HasModuleByDataId(uint id) => BossMod.HasModuleByDataId(id);
    public static void DisableModule(string moduleName, bool disable)
    {
        if(AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
        {
            ADLogging.Debug($"BossMod IPC - Disabling Module: {moduleName}, Disable: {disable}");
            BossMod.DisableModule(moduleName, disable);
        }
    }

    public static void AddPreset(string name, string preset)
    {
        if (BossMod.Presets_Get(name) == null)
            ADLogging.Debug($"BossMod Adding Preset: {name} {BossMod.Presets_Create(preset, true)}");
    }

    public static void RefreshPreset(string name, string preset)
    {
        if (BossMod.Presets_Get(name) != null)
            BossMod.Presets_Delete(name);
        AddPreset(name, preset);
    }

    public static void SetPreset(string name, string preset)
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
            if (BossMod.Presets_GetActive() != name)
            {
                ADLogging.Debug($"BossMod Setting Preset: {name}");
                AddPreset(name, preset);
                BossMod.Presets_SetActive(name);
            }
    }

    public static void DisablePresets()
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
            if (BossMod.Presets_GetActive() != null)
            {
                ADLogging.Debug($"BossMod Disabling Presets");
                BossMod.Presets_ClearActive();
            }
    }

    public static readonly Dictionary<string, string> RestoreValues = [];

    public static void SetBasicSettings(bool restore)
    {
        if (!IsEnabled || !Configuration.DutyConfig.AutoManageBossModAISettings)
            return;

        static string SaveKey(string[] cfg) => string.Join(".", cfg);

        void SetBossModConfig(string[] cfg, string value, bool save)
        {
            string saveKey = SaveKey(cfg);

            if (restore)
            {
                if(RestoreValues.TryGetValue(saveKey, out string restoreValue))
                {
                    BossMod.Configuration([.. cfg, restoreValue], save);
                    RestoreValues.Remove(saveKey);
                }
                return;
            }

            if (RestoreValues.ContainsKey(saveKey))
                return;

            RestoreValues[saveKey] = BossMod.Configuration(cfg, false)?.FirstOrDefault();
            BossMod.Configuration([..cfg, value], save);
        }

        SetBossModConfig(["ActionTweaksConfig", "PreventMovingWhileCasting"], "true", false);
        SetBossModConfig(["ActionTweaksConfig", "GTMode"],                    "2",    false);
        SetBossModConfig(["ActionTweaksConfig", "DashSafety"],                "true", false);
        SetBossModConfig(["ActionTweaksConfig", "DashSafetyExtra"],           "true", false);
        SetBossModConfig(["BossmoduleConfig", "AllowAutomaticActions"],       "true", false);
        SetBossModConfig(["BossmoduleConfig", "AllowAutomaticInteract"],      "true", true);
    }

    public static void SetRange(float range)
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
        {
            ADLogging.Debug($"BossMod Setting Range to: {range}");

            BossMod.Presets_AddTransientStrategy("AutoDuty",         "BossMod.Autorotation.MiscAI.StayCloseToTarget", "range", MathF.Round(range, 1).ToString(CultureInfo.InvariantCulture));
            BossMod.Presets_AddTransientStrategy("AutoDuty Passive", "BossMod.Autorotation.MiscAI.StayCloseToTarget", "range", MathF.Round(range, 1).ToString(CultureInfo.InvariantCulture));
        }
    }

    public enum DestinationStrategy { None, Pathfind, Explicit }

    public static void SetMovement(bool on)
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
        {
            ADLogging.Debug($"BossMod Setting Movement: {on}");

            string destinationStrategy = (on ? DestinationStrategy.Pathfind : DestinationStrategy.None).ToString();

            BossMod.Presets_AddTransientStrategy("AutoDuty",         "BossMod.Autorotation.MiscAI.NormalMovement", "Destination", destinationStrategy);
            BossMod.Presets_AddTransientStrategy("AutoDuty Passive", "BossMod.Autorotation.MiscAI.NormalMovement", "Destination", destinationStrategy);
        }
    }

    public static void SetPositional(Positional positional)
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
        {
            ADLogging.Debug($"BossMod Setting Positional: {positional}");

            BossMod.Presets_AddTransientStrategy("AutoDuty Passive", "BossMod.Autorotation.MiscAI.GoToPositional", "Positional", positional.ToString());
        }
    }

    public static void StayCloseToTank(bool close)
    {
        if (AutoDuty.Configuration.DutyConfig.AutoManageBossModAISettings)
        {
            string role = close ? nameof(Enums.Role.Tank) : "None";

            BossMod.Presets_AddTransientStrategy("AutoDuty",         "BossMod.Autorotation.MiscAI.StayCloseToPartyRole", "Role", role);
            BossMod.Presets_AddTransientStrategy("AutoDuty Passive", "BossMod.Autorotation.MiscAI.StayCloseToPartyRole", "Role", role);
        }
    }
}

internal static class BossModReborn_IPCSubscriber
{
    private sealed record ModuleInfo(string Type, uint PrimaryActorOID);

    private const string Owner = "AutoDuty";

    private static readonly (string path, string value)[] BasicSettings =
    [
        ("actions.tweaks.PreventMovingWhileCasting", "true"),
        ("actions.tweaks.GTMode",                    "AtTarget"),
        ("actions.tweaks.DashSafety",                "true"),
        ("actions.tweaks.DashSafetyExtra",           "true"),
        ("bossmodules.AllowAutomaticActions",        "true")
    ];

    private static readonly (string path, string value)[] AutomovementSettings =
    [
        ("ai.MovementMode",         "Full"),
        ("ai.ForbidMovement",       "false"),
        ("ai.StayNearTarget",       "true"),
        ("ai.StayNearTargetRange",  "1"),
        ("ai.AlwaysGoToPositional", "true"),
        ("ai.DesiredPositional",    "Any"),
        ("ai.PositionalEdgeBuffer", "None"),
        ("ai.StayNearRole",         "None"),
        ("ai.StayNearRoleRange",    "20"),
        ("ai.StayInLeylines",       "true"),
        ("ai.CastHandling",         "Leeway"),
        ("ai.OverridePlanDefaults", "true"),
        ("ai.PickTargets",          "true"),
        ("ai.UptimeRange",          "Any"),
        ("ai.IgnoreSpecialModes",   "false"),
        ("ai.SeparateDodgeDelay",   "false"),
        ("ai.MoveToFixedSpot",      "false"),
        ("ai.LooseFollow",          "false"),
        ("ai.AutoTarget",           "false"),
        ("ai.OpenTreasure",         "false"),
        ("ai.FateHelper",           "false"),
        ("ai.HotkeyOverrides",      "[]")
    ];

    private static readonly Dictionary<string, uint> BossModModuleIds = new()
    {
        ["BossMod.Dawntrail.Variant.V01NMerchantsTale.V07NStonePuppet.V07NStonePuppet"] = 0x4ABC,
        ["BossMod.Dawntrail.Variant.V01NMerchantsTale.V08NYawningMaw.V08NYawningMaw"]   = 0x4AB2
    };

    private static readonly HashSet<uint> DisabledModules = [];

    private static readonly Dictionary<string, string> CurrentSettings = [];

    private static bool settingsActive;
    private static bool enabledAutomovement;

    [EzIPC]                                 private static Func<(int Major, int Minor)>       ApiVersion { get; set; }
    [EzIPC]                                 public  static Func<uint, bool>                   HasModuleByDataId { get; set; }
    [EzIPC("Modules.GetAll")]               private static Func<string>                       Modules_GetAll { get; set; }
    [EzIPC("Modules.SetEnabled")]           private static Func<uint, bool, bool>             Modules_SetEnabled { get; set; }
    [EzIPC("Config.SetTemporary")]          private static Func<string, string, string, bool> Config_SetTemporary { get; set; }
    [EzIPC("Config.ClearTemporary")]        private static Func<string, int>                  Config_ClearTemporary { get; set; }
    [EzIPC("Config.ClearTemporarySetting")] private static Func<string, string, bool>         Config_ClearTemporarySetting { get; set; }
    [EzIPC("AI.IsEnabled")]                 private static Func<bool>                         AI_IsEnabled { get; set; }
    [EzIPC("AI.SetEnabled")]                private static Func<bool, bool>                   AI_SetEnabled { get; set; }

    static BossModReborn_IPCSubscriber() =>
        EzIPC.Init(typeof(BossModReborn_IPCSubscriber), "BossModReborn", SafeWrapper.IPCException);

    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("BossModReborn");

    public static void DisableModule(string moduleName, bool disable)
    {
		if (!Configuration.DutyConfig.AutoManageBossModAISettings)
		{
			return;
		}

		if (FindModuleId(moduleName) is not { } id || !Modules_SetEnabled(id, !disable))
        {
            ADLogging.Warning($"BossModReborn has no module matching: {moduleName}");
            return;
        }

        ADLogging.Debug($"BossModReborn Disabling Module: {moduleName}, Disable: {disable}");
		if (disable)
		{
			DisabledModules.Add(id);
		}
		else
		{
			DisabledModules.Remove(id);
		}
	}

    private static uint? FindModuleId(string moduleName)
    {
		if (BossModModuleIds.TryGetValue(moduleName, out uint id))
		{
			return id;
		}

		if (Modules_GetAll() is { } modules)
		{
			foreach (ModuleInfo module in JsonConvert.DeserializeObject<ModuleInfo[]>(modules))
			{
				if (module.Type == moduleName)
				{
					return module.PrimaryActorOID;
				}
			}
		}

		return null;
    }

    public static void Activate()
    {
		if (!Configuration.DutyConfig.AutoManageBossModAISettings || ApiVersion().Major < 1)
		{
			return;
		}

		bool enabled = AI_IsEnabled();
		if (!settingsActive || !enabled)
		{
			ADLogging.Debug("BossModReborn Applying Automovement Settings");
			settingsActive = true;
			Apply(AutomovementSettings);

			foreach ((string path, string value) in CurrentSettings)
			{
				Config_SetTemporary(Owner, path, value);
			}
		}

		if (!enabled && AI_SetEnabled(true))
		{
			ADLogging.Debug("BossModReborn Enabling Automovement");
			enabledAutomovement = true;
		}
    }

    public static void Deactivate()
    {
		if (enabledAutomovement)
		{
			ADLogging.Debug("BossModReborn Disabling Automovement");
			enabledAutomovement = false;
			AI_SetEnabled(false);
		}

		if (settingsActive)
		{
			ADLogging.Debug("BossModReborn Clearing Automovement Settings");
			settingsActive = false;

			foreach ((string path, string _) in AutomovementSettings)
			{
				Config_ClearTemporarySetting(Owner, path);
			}
		}
    }

    public static void SetBasicSettings(bool restore)
    {
        if (restore)
        {
            Deactivate();
            Config_ClearTemporary(Owner);
            CurrentSettings.Clear();

			foreach (uint id in DisabledModules)
			{
				Modules_SetEnabled(id, true);
			}

			DisabledModules.Clear();
            return;
        }

		if (!Configuration.DutyConfig.AutoManageBossModAISettings)
		{
			return;
		}

		if (ApiVersion().Major < 1)
        {
            ADLogging.Warning("BossModReborn is loaded but does not provide the BossModReborn IPC, AutoDuty can not control it until it is updated");
            return;
        }

		Apply(BasicSettings);
	}

    private static void Apply((string path, string value)[] settings)
    {
		foreach ((string path, string value) in settings)
		{
			if (!Config_SetTemporary(Owner, path, value))
			{
				ADLogging.Warning($"BossModReborn rejected setting {path} = {value}");
			}
		}
    }

    public static void SetRange(float range) =>
        Set("ai.StayNearTargetRange", MathF.Round(Math.Clamp(range, 1f, 30f), 1).ToString(CultureInfo.InvariantCulture));

    public static void SetMovement(bool on) =>
        Set("ai.ForbidMovement", on ? "false" : "true");

    public static void SetPositional(Positional positional) =>
        Set("ai.DesiredPositional", positional.ToString());

    public static void StayCloseToTank(bool close) =>
        Set("ai.StayNearRole", close ? nameof(Enums.Role.Tank) : "None");

    private static void Set(string path, string value)
    {
		if (!Configuration.DutyConfig.AutoManageBossModAISettings)
		{
			return;
		}

		CurrentSettings[path] = value;
		if (settingsActive)
		{
			bool accepted = Config_SetTemporary(Owner, path, value);
			ADLogging.Debug($"BossModReborn Setting {path} to {value}: {accepted}");
		}
    }
}

    
internal static class YesAlready_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("YesAlready");

    public static bool IsPluginEnabled => YesAlready.IsPluginEnabled();

    public static void SetState(bool on) => 
        YesAlready.SetPluginEnabled(on);
}

internal static class Gearsetter_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("Gearsetter");

    internal static List<(uint ItemId, InventoryType? SourceInventory, byte? SourceInventorySlot, RaptureGearsetModule.GearsetItemIndex TargetSlot)> GetRecommendationsForGearset(byte gearset) =>
        Gearsetter.GetRecommendationsForGearset(gearset);
}

internal static class Stylist_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("Stylist");
    internal static void UpdateCurrentGearsetEx(bool? moveItemsFromInventory, bool? shouldEquip) =>
        Stylist.UpdateCurrentGearsetEx(moveItemsFromInventory, shouldEquip);

    internal static bool IsBusy    => Stylist.IsBusy();
}


internal static class VNavmesh_IPCSubscriber
{
    internal static bool IsEnabled => PluginInterface.GetIpcSubscriber<bool>("vnavmesh.Nav.IsReady").HasFunction;

    internal static void  Path_Stop()                                 => Vnavmesh.Stop();
    internal static bool  Nav_IsReady                                 => Vnavmesh.IsReady();
    internal static bool  SimpleMove_PathfindInProgress               => Vnavmesh.PathfindInProgress();
    internal static bool  Path_IsRunning                              => Vnavmesh.IsRunning();
    internal static void  Path_MoveTo(List<Vector3> points, bool fly) => Vnavmesh.MoveTo(points, fly);
    internal static bool  GetNav_Rebuild()  => Vnavmesh.Rebuild();
    internal static float Nav_BuildProgress => Vnavmesh.BuildProgress();
    internal static bool SimpleMove_PathfindAndMoveTo(Vector3 position, bool canFly) =>
        Vnavmesh.PathfindAndMoveTo(position, canFly);
    internal static int      Path_NumWaypoints                                   => Vnavmesh.NumWaypoints();
    internal static float    Path_GetTolerance                                   => Vnavmesh.GetTolerance();
    internal static void     Path_SetTolerance(float tolerance)                  => Vnavmesh.SetTolerance(tolerance);
    internal static bool     Path_GetAlignCamera                                 => Vnavmesh.GetAlignCamera();
    internal static void     Path_SetAlignCamera(bool        align)              => Vnavmesh.SetAlignCamera(align);
    internal static Vector3? Query_Mesh_PointOnFloor(Vector3 p, bool a, float b) => Vnavmesh.PointOnFloor(p, a, b);

    internal static void SetMovementAllowed(bool move)
    {
        if (Vnavmesh.GetMovementAllowed() != move)
            Vnavmesh.SetMovementAllowed(move);
    }
}

internal static class PandorasBox_IPCSubscriber
{
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("PandorasBox");

    internal static void  SetFeatureEnabled(string feature, bool enabled) => PandorasBox.SetFeatureEnabled(feature, enabled);
    internal static bool? GetFeatureEnabled(string feature) => PandorasBox.GetFeatureEnabled(feature);
}

public static class Wrath_IPCSubscriber
{
    private static Guid? _curLease;

    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("WrathCombo");
        
    /// <summary>
    ///     Checks if the current job has a Single and Multi-Target combo configured
    ///     that are enabled in Auto-Mode.
    /// </summary>
    /// <returns>
    ///     If the user's current job is fully ready for Auto-Rotation.
    /// </returns>
    internal static bool IsCurrentJobAutoRotationReady => WrathIPCWrapper.IsCurrentJobAutoRotationReady();


    private static bool DoThing(Func<SetResult> action)
    {
        SetResult result = action();
        bool      check  = result.CheckResult();
        if (!check && result == SetResult.InvalidLease)
            check = action().CheckResult();
        return check;
    }

    private static bool CheckResult(this SetResult result)
    {
        switch (result)
        {
            case SetResult.Okay:
            case SetResult.OkayWorking:
                return true;
            case SetResult.InvalidLease:
                _curLease = null;
                Register();
                return false;
            case SetResult.BlacklistedLease:
                AutoDuty.Configuration.DutyConfig.AutoManageRotationPluginState = false;
                ConfigurationProfileV2.Save();
                return false;
            case SetResult.IPCDisabled:
            case SetResult.Duplicate:
            case SetResult.PlayerNotAvailable:
            case SetResult.InvalidConfiguration:
            case SetResult.InvalidValue:
            case SetResult.IGNORED:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result, null);
        }
    }

    internal static bool SetJobAutoReady() => 
        Register() && DoThing(() => WrathIPCWrapper.SetCurrentJobAutoRotationReady(_curLease!.Value));

    internal static void SetAutoMode(bool on)
    {
        if (Register())
        {
            bool autoRotationState = DoThing(() => WrathIPCWrapper.SetAutoRotationState(_curLease!.Value, on));
            if (autoRotationState && on)
            {
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.InCombatOnly,       false);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.AutoRez,            true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.AutoRezDPSJobs,     true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.IncludeNPCs,        true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.OnlyAttackInCombat, false);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.AutoCleanse,        true);

                DPSRotationMode dpsConfig = Plugin.currentPlayerItemLevelAndClassJob.Value.GetCombatRole() == CombatRole.Tank ?
                                                AutoDuty.Configuration.DutyConfig.Wrath.TargetingTank :
                                                AutoDuty.Configuration.DutyConfig.Wrath.TargetingNonTank;
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.DPSRotationMode,              dpsConfig);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.HealerRotationMode,           HealerRotationMode.Lowest_Current);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.DPSAlwaysHardTarget,          true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.HealerAlwaysHardTarget,       true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.UnTargetAndDisableForPenalty, true);
                WrathIPCWrapper.SetAutoRotationConfigState(_curLease.Value, AutoRotationConfigOption.IgnoreRangeInBoss,            true);
                WrathIPCWrapper.SetVariantReadyForJob(_curLease.Value, (uint) (Plugin.currentPlayerItemLevelAndClassJob.Value ?? Plugin.jobLastKnown), true);
            }
        }
    }

    private static bool Register()
    {
        if (_curLease == null)
        {
            _curLease = WrathIPCWrapper.RegisterForLeaseWithCallback("AutoDuty", "AutoDuty", null);

            if (_curLease == null && IsEnabled)
            {
                AutoDuty.Configuration.DutyConfig.AutoManageRotationPluginState = false;
                ConfigurationProfileV2.Save();
            }
        }
        return _curLease != null;
    }

    internal static void CancelActions(int reason, string s)
    {
        switch ((CancellationReason) reason)
        {
            case CancellationReason.WrathUserManuallyCancelled:
                AutoDuty.Configuration.DutyConfig.AutoManageRotationPluginState = false;
                ConfigurationProfileV2.Save();
                break;
            case CancellationReason.LeaseePluginDisabled:
            case CancellationReason.WrathPluginDisabled:
            case CancellationReason.LeaseeReleased:
            case CancellationReason.AllServicesSuspended:
            case CancellationReason.JobChanged:
            default:
                break;
        }

        _curLease = null;
        ADLogging.Info($"Wrath lease cancelled via {(CancellationReason) reason} for: {s}");
    }

    internal static void Release()
    {
        if (_curLease.HasValue)
        {
            WrathIPCWrapper.ReleaseControl(_curLease.Value);
            _curLease = null;
        }
    }
}

public static class RSR_IPCSubscriber
{
    public static string GetHostileTypeDescription(RotationSolverRebornIPC.TargetHostileType type) =>
        type switch
        {
            RotationSolverRebornIPC.TargetHostileType.AllTargetsCanAttack => "All Targets Can Attack aka Tank/Autoduty Mode",
            RotationSolverRebornIPC.TargetHostileType.TargetsHaveTarget => "Targets Have A Target",
            RotationSolverRebornIPC.TargetHostileType.AllTargetsWhenSoloInDuty => "All Targets When Solo In Duty",
            RotationSolverRebornIPC.TargetHostileType.AllTargetsWhenSolo => "All Targets When Solo",
            _ => "Unknown Target Type"
        };

    internal static         bool                 IsEnabled => IPCSubscriber_Common.IsReady("RotationSolver");

    public static void RotationAuto()
    {
        RotationSolverReborn.AutodutyChangeOperatingModeWithOverrides(RotationSolverRebornIPC.StateCommandType.AutoDuty, Plugin.currentPlayerItemLevelAndClassJob.Value.GetCombatRole() == CombatRole.Tank ?
                                                                                                                             Configuration.DutyConfig.RSR.TargetingTypeTank :
                                                                                                                             Configuration.DutyConfig.RSR.TargetingTypeNonTank, 
                                                                      Configuration.DutyConfig.RSR.TargetHostileType, 
                                                                      RotationSolverRebornIPC.SettingOverride.ForceOn, 
                                                                      RotationSolverRebornIPC.SettingOverride.ForceOff, 
                                                                      RotationSolverRebornIPC.SettingOverride.ForceOn);
    }

    public static void RotationStop() => RotationSolverReborn.ChangeOperatingModeWithOverrides(RotationSolverRebornIPC.StateCommandType.Off, RotationSolverRebornIPC.TargetHostileType.AllTargetsCanAttack, RotationSolverRebornIPC.SettingOverride.UseSetting, RotationSolverRebornIPC.SettingOverride.UseSetting, RotationSolverRebornIPC.SettingOverride.UseSetting);
}

public static class Skippy_IPCSubscriber
{
    internal static bool                     IsEnabled   => IPCSubscriber_Common.IsReady("Skippy") && Skippy.IsEnabled();
    public static   Dictionary<string, bool> GetConfig() => Skippy.GetConfig();
    public static bool MSQSkipEnabled() => 
        IsEnabled && Skippy.GetSkippedCategories().Contains(SkippyIPC.SkippedCategory.SkipMSQRoulette);
}

public static class Lifestream_IPCSubscriber
{
    internal static bool IsEnabled => 
        IPCSubscriber_Common.IsReady("Lifestream");

    public static void ChangeCharacter(ConfigurationMain.CharData ch) =>
        Lifestream.ChangeCharacter(ch.Name, ch.World);

    public static void ChangeCharacter(string name, string world) =>
        Lifestream.ChangeCharacter(name, world);

    public static bool IsEstateRegistered(bool fc) =>
        Player.Available && ((fc ? Lifestream.HasFreeCompanyHouse() : Lifestream.HasPrivateHouse()) ?? false);

    public static void Teleport(PropertyType type) =>
        Lifestream.EnqueuePropertyShortcut(type, HouseEnterMode.Enter_house);

    public static bool IsBusy =>
        Lifestream.IsBusy();
}

public static class SND_IPCSubscriber
{
    internal static bool IsEnabled       => IPCSubscriber_Common.IsReady("SomethingNeedDoing");
    public static   bool AnyMacroRunning => SomethingNeedDoing.IsAnyMacroRunning();

}

public static class GlamourLog_IPCSubscriber
{
    internal static bool IsEnabled => GlamourLog.Available;

    public static List<uint> FromDungeon(uint territory) => 
        !ContentHelper.DictionaryContent.TryGetValue(territory, out Classes.Content items) ? 
            [] : 
            GlamourLog.GetItemsFromContent(items.RowId);
        
    public static bool Busy =>
        !GlamourLog.Available || GlamourLog.IsBusy();

    public static bool Entrust() => 
        GlamourLog.Available && GlamourLog.EntrustAll();

    public static bool IsStored(uint itemId) => 
        GlamourLog.IsItemOwned(itemId);
        
    public static bool AllStoredFromDungeon(uint territoryType) => 
        IsEnabled                                                                               &&
        ContentHelper.DictionaryContent.TryGetValue(territoryType, out Classes.Content content) && 
        GlamourLog.IsContentComplete(content.RowId);
}

public static class Knightshopper_IPCSubscriber
{
    private static  EzIPCDisposalToken[] _disposalTokens = EzIPC.Init(typeof(Knightshopper_IPCSubscriber), "Knightshopper");
    internal static bool IsEnabled => IPCSubscriber_Common.IsReady("Knightshopper");

    public enum CurrencyId
    {
        BicolorGemstone = 0,

        // 1 is reserved for unsupported company seals; keep existing IDs unchanged.
        Gil            = 2,
        Hunt           = 3,
        MGP            = 4,
        PVP            = 5,
        Scrip          = 6,
        Tomestone      = 7,
        Firmament      = 8,
        Cosmocredits   = 9,
        OccultCrescent = 10,
    }

    public enum StartResult
    {
        Started         = 0,
        Busy            = 1,
        InvalidCurrency = 2,
        EmptyList       = 3,
        NotReady        = 4,
        NotLoggedIn     = 5,
        NotAllowed      = 6,
        ItemUnavailable = 7,
        InvalidQuantity = 8,
    }

    public enum PurchaseState
    {
        Unknown               = 0,
        Running               = 1,
        CancellationRequested = 2,
        Succeeded             = 3,
        Failed                = 4,
        Cancelled             = 5,
    }

    extension(PurchaseState State)
    {
        public bool IsFinished() => State is PurchaseState.Succeeded or PurchaseState.Failed or PurchaseState.Cancelled;
    }

    [EzIPC]                        private static Func<int>                                                      ApiVersion;
    [EzIPC]                        private static Func<bool>                                                     IsBusy;
    [EzIPC("Purchase.Start")]      private static Func<int, (int, Guid, string)>                                 PurchaseStart;
    [EzIPC("Purchase.StartItems")] private static Func<int, (uint ItemId, uint Quantity)[], (int, Guid, string)> PurchaseStartItems;
    [EzIPC("Purchase.GetStatus")]  private static Func<Guid, (int, int, int, uint, string)>                      PurchaseGetStatus;
    [EzIPC("Purchase.IsRunning")]  private static Func<Guid, bool>                                               PurchaseIsRunning;
    [EzIPC("Purchase.Cancel")]     private static Func<Guid, bool>                                               PurchaseCancel;

    private static Guid currentPurchase = Guid.Empty;

    public static void ResetPurchaseStatus() => currentPurchase = Guid.Empty;

    public static bool StartShopping(CurrencyId currency)
    {
        (int, Guid, string) response = PurchaseStart((int)currency);

        switch ((StartResult)response.Item1)
        {
            case StartResult.Started:
                currentPurchase = response.Item2;
                return true;
            case StartResult.Busy:
            case StartResult.InvalidCurrency:
            case StartResult.EmptyList:
            case StartResult.NotReady:
            case StartResult.NotLoggedIn:
            case StartResult.NotAllowed:
            case StartResult.ItemUnavailable:
            case StartResult.InvalidQuantity:
            default:
                ADLogging.Info($"Knightshopper rejected: {(StartResult)response.Item1} | {response.Item3}");
                return false;
        }
    }

    // Quantities are target inventory totals. Duplicate IDs use the largest quantity.
    // Unique items are capped at one. Purchases are grouped across the fewest unlocked vendors.
    // Full inventory or a rejected transaction fails the operation and reports a message.
    /*
    public static StartResponse StartShoppingForItems(CurrencyId currency, (uint ItemId, uint Quantity)[] items)
    {
        (int, Guid, string) response = PurchaseStartItems((int)currency, items);
        return new StartResponse((StartResult)response.Item1, response.Item2, response.Item3);
    }*/

    public static PurchaseState GetStatus()
    {
        if(currentPurchase == Guid.Empty)
            return PurchaseState.Unknown;

        (int, int, int, uint, string) status = PurchaseGetStatus(currentPurchase);
        return (PurchaseState) status.Item1;
    }

    public static bool IsRunning() => PurchaseIsRunning(currentPurchase);

    public static bool Cancel() => PurchaseCancel(currentPurchase);

    internal static void Dispose() => IPCSubscriber_Common.DisposeAll(_disposalTokens);
}

internal static class IPCSubscriber_Common
{
    internal static bool IsReady(string pluginName) => DalamudReflector.TryGetDalamudPlugin(pluginName, out _, false, true);

    internal static Version Version(string pluginName) => DalamudReflector.TryGetDalamudPlugin(pluginName, out object dalamudPlugin, false, true) ? dalamudPlugin.GetType().Assembly.GetName().Version : new Version(0, 0, 0, 0);

    internal static void DisposeAll(EzIPCDisposalToken[] _disposalTokens)
    {
        foreach (EzIPCDisposalToken token in _disposalTokens)
            try
            {
                token.Dispose();
            }
            catch (Exception ex)
            {
                ADLogging.Error($"Error while unregistering IPC: {ex}");
            }
    }
}