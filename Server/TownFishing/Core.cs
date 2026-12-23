using System;
using MelonLoader;
using UnityEngine;

namespace TownFishing
{
	public sealed class Core : MelonMod
	{
		private static Core instance;

		private FishingRegistry registry;

		public override void OnInitializeMelon()
		{
			if (Application.isBatchMode)
			{
				instance = this;
				if (Type.GetType("SyncLib.Crafting.WorkbenchRecipeRegistry, SyncLib", throwOnError: false) == null)
				{
					Error("FISHING_SYNCLIB_REQUIRED Install SyncLib 1.1.1 or newer.");
					return;
				}
				FishingConfig.Initialize();
				FishingLava.Initialize();
                FishingJournal.Load();
				FishingWorldCleanup.Install();
				registry = new FishingRegistry(this);
				registry.Subscribe();
				registry.Preload();
			}
		}

		public override void OnLateInitializeMelon()
		{
			if (registry != null)
			{
				registry.Preload();
			}
		}

		public override void OnUpdate()
		{
			FishingConfig.CheckForChanges();
            FishingJournal.Flush();
		}

		public override void OnDeinitializeMelon()
		{
			if (registry != null)
			{
				registry.Dispose();
			}
			FishingJournal.Flush(force: true);
            FishingWorldCleanup.Uninstall();
			instance = null;
		}

		internal static void Log(string message)
		{
			if (instance != null)
			{
				instance.LoggerInstance.Msg(message);
			}
		}

		internal static void Error(string message)
		{
			if (instance != null)
			{
				instance.LoggerInstance.Error(message);
			}
		}
	}
}
