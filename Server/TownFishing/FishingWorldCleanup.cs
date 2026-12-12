using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Alta.Chunks;
using Alta.Console;
using Alta.Core.Threading;
using Alta.Inventory;
using Alta.Networking;

namespace TownFishing
{
	[Module("townfishing", "Manage loose Town Fishing catches")]
	[WithPermissionOnly(new string[] { "server_owner" })]
	public static class FishingWorldCleanup
	{
		private static readonly HashSet<uint> fishHashes = new HashSet<uint>();

		private static readonly HashSet<Chunk> pending = new HashSet<Chunk>();

		private static Module module;

		internal static void Install()
		{
			module = CommandService.CommandCollection.ProcessModule(typeof(FishingWorldCleanup), typeof(FishingWorldCleanup).Assembly);
		}

		internal static void Uninstall()
		{
			foreach (Chunk item in pending)
			{
				if (item != null)
				{
					item.FullyLoaded -= SweepOnLoad;
				}
			}
			pending.Clear();
			fishHashes.Clear();
			if (module != null)
			{
				CommandService.CommandCollection.Modules.Remove(module);
				module = null;
			}
		}

		internal static void Register(uint hash)
		{
			fishHashes.Add(hash);
		}

		internal static bool IsLooseFish(NetworkEntity entity)
		{
			if (entity == null || !entity.IsInitialized || entity.IsBeingDestroyed || entity.Chunk == null || entity.PrefabRoot != entity || entity.Parent != null || entity.ChunkingParent != null || entity.Prefab == null || !fishHashes.Contains(entity.Prefab.Hash) || FishingCatchHold.IsHanging(entity))
			{
				return false;
			}
			Pickup commonPickup = entity.CommonPickup;
			if (commonPickup != null && !commonPickup.IsDocked && !commonPickup.IsInteractedWith && commonPickup.Interactors.Count == 0)
			{
				return !commonPickup.IsCraftedChild;
			}
			return false;
		}

		private static bool IsWorldChunk(Chunk chunk)
		{
			if (chunk != null && chunk.Entities != null)
			{
				return chunk.GetComponent<PersonalChunk>() == null;
			}
			return false;
		}

		[ServerOnly]
		[Command("journal", "Read a player's fishing records")]
        public static Task<string> Journal(string username) => OnMainThread(() => FishingJournal.Summary(username));

        [ServerOnly]
        [Command("count", "Count loose Town Fishing fish in loaded areas and report pending cleanup areas")]
		public static Task<string> Count()
		{
			return OnMainThread(delegate
			{
				int num = Chunk.ChunksByIndex.Values.Where((Chunk chunk) => IsWorldChunk(chunk) && chunk.IsFullyLoaded).Sum((Chunk chunk) => chunk.Entities.Entities.Count(IsLooseFish));
				pending.RemoveWhere((Chunk chunk) => chunk == null);
				return $"Loose Town Fishing fish in loaded areas: {num}. Pending cleanup areas: {pending.Count}.";
			});
		}

		[ServerOnly]
		[Command("cleanup", "Remove loose Town Fishing fish and sweep known unloaded areas when they next load")]
		public static Task<string> Cleanup()
		{
			return OnMainThread(delegate
			{
				if (fishHashes.Count == 0)
				{
					throw new CommandException("Town Fishing prefabs have not finished registering.");
				}
				pending.RemoveWhere((Chunk chunk2) => chunk2 == null);
				int num = 0;
				Chunk[] array = Chunk.ChunksByIndex.Values.Where(IsWorldChunk).ToArray();
				foreach (Chunk chunk in array)
				{
					if (chunk.IsFullyLoaded)
					{
						if (pending.Remove(chunk))
						{
							chunk.FullyLoaded -= SweepOnLoad;
						}
						num += RemoveLooseFish(chunk);
					}
					else if (pending.Add(chunk))
					{
						chunk.FullyLoaded += SweepOnLoad;
					}
				}
				string text = $"Removed {num} loose Town Fishing fish. Queued {pending.Count} unloaded areas.";
				Core.Log("FISHING_CLEANUP " + text);
				return text;
			});
		}

		private static void SweepOnLoad(Chunk chunk)
		{
			chunk.FullyLoaded -= SweepOnLoad;
			if (pending.Remove(chunk) && IsWorldChunk(chunk))
			{
				int num = RemoveLooseFish(chunk);
				if (num > 0)
				{
					Core.Log($"FISHING_CLEANUP removed={num} chunk={chunk.ChunkIdentifier}");
				}
			}
		}

		private static int RemoveLooseFish(Chunk chunk)
		{
			NetworkEntity[] array = chunk.Entities.Entities.Where(IsLooseFish).ToArray();
			int num = 0;
			NetworkEntity[] array2 = array;
			foreach (NetworkEntity networkEntity in array2)
			{
				if (IsLooseFish(networkEntity) && !(networkEntity.Chunk != chunk))
				{
					try
					{
						networkEntity.SceneDestroy();
						num++;
					}
					catch (Exception ex)
					{
						Core.Error($"FISHING_CLEANUP_FAILED entity={networkEntity.Identifier} {ex.GetBaseException().Message}");
					}
				}
			}
			return num;
		}

		private static Task<string> OnMainThread(Func<string> action)
		{
			TaskCompletionSource<string> completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
			MainThreadDispatcher.Run(delegate
			{
				try
				{
					completion.SetResult(action());
				}
				catch (Exception exception)
				{
					completion.SetException(exception);
				}
			});
			return completion.Task;
		}
	}
}
