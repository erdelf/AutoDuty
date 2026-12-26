using AutoDuty.IPC;

namespace AutoDuty.Helpers
{
	internal static class BossModHelper
	{
		private static bool? presetOnReborn;

		internal static bool UseReborn =>
			(Configuration.DutyConfig.AutoManageBossModAISettings ? Configuration.DutyConfig.BossModPlugin : BossModPlugin.Auto) switch
			{
				BossModPlugin.BossMod => false,
				BossModPlugin.BossModReborn => true,
				_ => BossModReborn_IPCSubscriber.IsEnabled && !BossMod_IPCSubscriber.IsEnabled
			};

		internal static bool IsEnabled => UseReborn ? BossModReborn_IPCSubscriber.IsEnabled : BossMod_IPCSubscriber.IsEnabled;

		internal static bool IsAnyEnabled => BossModReborn_IPCSubscriber.IsEnabled || BossMod_IPCSubscriber.IsEnabled;

		internal static RotationPlugin RotationPlugin =>
			Configuration.DutyConfig.RotationPlugin is RotationPlugin.BossMod && UseReborn ? RotationPlugin.All : Configuration.DutyConfig.RotationPlugin;

		internal static bool HasModuleByDataId(uint id) =>
			UseReborn ? BossModReborn_IPCSubscriber.HasModuleByDataId(id) : BossMod_IPCSubscriber.HasModuleByDataId(id);

		internal static void DisableModule(string moduleName, bool disable)
		{
			if (UseReborn)
			{
				BossModReborn_IPCSubscriber.DisableModule(moduleName, disable);
			}
			else
			{
				BossMod_IPCSubscriber.DisableModule(moduleName, disable);
			}
		}

		internal static void RefreshPreset(string name, string preset)
		{
			if (!UseReborn)
			{
				BossMod_IPCSubscriber.RefreshPreset(name, preset);
			}
		}

		internal static void SetPreset(string name, string preset)
		{
			if (!Configuration.DutyConfig.AutoManageBossModAISettings)
			{
				return;
			}

			bool reborn = UseReborn;
			if (presetOnReborn == !reborn)
			{
				DisablePresets();
				SetBasicSettings(true);
				SetBasicSettings(false);
			}

			presetOnReborn = reborn;

			if (reborn)
			{
				BossModReborn_IPCSubscriber.Activate();
			}
			else
			{
				BossMod_IPCSubscriber.SetPreset(name, preset);
			}
		}

		internal static void DisablePresets()
		{
			if (presetOnReborn ?? UseReborn)
			{
				BossModReborn_IPCSubscriber.Deactivate();
			}
			else
			{
				BossMod_IPCSubscriber.DisablePresets();
			}

			presetOnReborn = null;
		}

		internal static void SetBasicSettings(bool restore)
		{
			bool reborn = UseReborn;

			if (restore || !reborn)
			{
				BossMod_IPCSubscriber.SetBasicSettings(restore);
			}

			if (restore || reborn)
			{
				BossModReborn_IPCSubscriber.SetBasicSettings(restore);
			}
		}

		internal static void SetRange(float range)
		{
			if (UseReborn)
			{
				BossModReborn_IPCSubscriber.SetRange(range);
			}
			else
			{
				BossMod_IPCSubscriber.SetRange(range);
			}
		}

		internal static void SetMovement(bool on)
		{
			if (UseReborn)
			{
				BossModReborn_IPCSubscriber.SetMovement(on);
			}
			else
			{
				BossMod_IPCSubscriber.SetMovement(on);
			}
		}

		internal static void SetPositional(Positional positional)
		{
			if (UseReborn)
			{
				BossModReborn_IPCSubscriber.SetPositional(positional);
			}
			else
			{
				BossMod_IPCSubscriber.SetPositional(positional);
			}
		}

		internal static void StayCloseToTank(bool close)
		{
			if (UseReborn)
			{
				BossModReborn_IPCSubscriber.StayCloseToTank(close);
			}
			else
			{
				BossMod_IPCSubscriber.StayCloseToTank(close);
			}
		}
	}
}
