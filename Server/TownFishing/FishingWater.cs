using System.Collections.Generic;
using System.Reflection;
using Alta.Forests;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TownFishing
{
	internal sealed partial class FishingWater
	{
		private struct RiverStrip
		{
			internal Vector3 Start;

			internal Vector2 Along;

			internal Vector2 Across;

			internal float Length;

			internal float Slope;

			internal float StartWidth;

			internal float WidthSlope;

			internal bool TryContact(Vector3 from, Vector3 to, out float entry, out float height)
			{
				entry = 0f;
				height = 0f;
				float exit = 1f;
				Vector2 lhs = new Vector2(from.x - Start.x, from.z - Start.z);
				Vector2 lhs2 = new Vector2(to.x - Start.x, to.z - Start.z);
				float num = Vector2.Dot(lhs, Along);
				float num2 = Vector2.Dot(lhs2, Along);
				if (!Clip(num, num2, ref entry, ref exit) || !Clip(Length - num, Length - num2, ref entry, ref exit))
				{
					return false;
				}
				float num3 = Vector2.Dot(lhs, Across);
				float num4 = Vector2.Dot(lhs2, Across);
				float num5 = StartWidth + num * WidthSlope;
				float num6 = StartWidth + num2 * WidthSlope;
				if (!Clip(num5 + num3, num6 + num4, ref entry, ref exit) || !Clip(num5 - num3, num6 - num4, ref entry, ref exit))
				{
					return false;
				}
				float num7 = Start.y + num * Slope;
				float num8 = Start.y + num2 * Slope;
				if (!ClipSurface(num7 - from.y, num8 - to.y, ref entry, ref exit))
				{
					return false;
				}
				height = Mathf.Lerp(num7, num8, entry);
				return true;
			}
		}

		private struct TownTriangle
		{
			internal Vector3 Start;

			internal Vector3 EdgeA;

			internal Vector3 EdgeB;

			internal float InverseArea;

			private Vector2 Weights(Vector3 point)
			{
				Vector3 vector = point - Start;
				return new Vector2(HorizontalCross(vector, EdgeB), HorizontalCross(EdgeA, vector)) * InverseArea;
			}

			internal bool TryContact(Vector3 from, Vector3 to, out float entry, out float height)
			{
				entry = 0f;
				height = 0f;
				float exit = 1f;
				Vector2 vector = Weights(from);
				Vector2 vector2 = Weights(to);
				if (!Clip(vector.x, vector2.x, ref entry, ref exit) || !Clip(vector.y, vector2.y, ref entry, ref exit) || !Clip(1f - vector.x - vector.y, 1f - vector2.x - vector2.y, ref entry, ref exit))
				{
					return false;
				}
				float num = Start.y + vector.x * EdgeA.y + vector.y * EdgeB.y;
				float num2 = Start.y + vector2.x * EdgeA.y + vector2.y * EdgeB.y;
				if (!ClipSurface(num - from.y, num2 - to.y, ref entry, ref exit))
				{
					return false;
				}
				height = Mathf.Lerp(num, num2, entry);
				return true;
			}
		}

		private const float StockSurfaceOffset = -0.75f;

		private const float StockWidthMultiplier = 2f;

		private const float ShallowEntryDepth = 0.45f;

		private const BindingFlags RiverSettings = BindingFlags.Instance | BindingFlags.NonPublic;

		private static readonly FieldInfo VisualOffset = typeof(RiverMeshTest).GetField("offset", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo VisualWidth = typeof(RiverMeshTest).GetField("widthMultiplier", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo NativeVolumes = typeof(RiverCollision).GetField("spawned", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo NativeNormalOffset = typeof(RiverCollision).GetField("normalOffset", BindingFlags.Instance | BindingFlags.NonPublic);

		private static readonly FieldInfo NativeVerticalOffset = typeof(RiverCollision).GetField("verticalOffset", BindingFlags.Instance | BindingFlags.NonPublic);

		private readonly FishingSpot[] spots;

		private readonly List<RiverStrip> rivers = new List<RiverStrip>();

		private readonly List<TownTriangle> townRiver = new List<TownTriangle>();

		internal FishingWater(FishingConfig config, Vector3 origin, float minimumSearchDistance = 0f, bool lava = false)
		{
			HasLava = lava && FishingLavaSea.Contains(origin);
			spots = config.spots;
			float reach = Mathf.Max((float)config.rules.MaximumCastDistance, minimumSearchDistance);
			if (SceneManager.GetSceneByName("Overworld Chunked").isLoaded)
			{
				AddTownRiver(origin, reach);
			}
			if (!config.useGeneratedRivers || ForestGenerator.All == null)
			{
				return;
			}
			foreach (ForestGenerator item in ForestGenerator.All)
			{
				if (item == null)
				{
					continue;
				}
				AddForestPond(item, origin, reach);
				RiverGenerator riverGenerator = item.RiverGenerator;
				RiverMeshTest owner = ((riverGenerator == null) ? null : riverGenerator.GetComponentInChildren<RiverMeshTest>(includeInactive: true));
				float num = ReadSetting(owner, VisualOffset, -0.75f);
				float num2 = ReadSetting(owner, VisualWidth, 2f) * 0.5f;
				RiverGeneration riverGeneration = ((riverGenerator == null) ? null : riverGenerator.TryGetGenerated(isError: false));
				if (riverGeneration != null && num2 > 0f)
				{
					Vector3 vector = Vector3.up * num;
					foreach (RiverPath item2 in riverGeneration.Overground)
					{
						if (item2 != null && item2.From != null && item2.To != null && item2.Waterfall == null)
						{
							AddRiver(item2.From.Position3d + vector, item2.To.Position3d + vector, item2.From.Width * num2, item2.To.Width * num2, origin, reach);
						}
					}
				}
				AddNativeRivers(item.GetComponentInChildren<RiverCollision>(includeInactive: true), num, origin, reach);
			}
		}

		private void AddTownRiver(Vector3 origin, float reach)
		{
			Vector3[] vertices = FishingTownRiverData.Vertices;
			int[] triangles = FishingTownRiverData.Triangles;
			float num = origin.x - reach;
			float num2 = origin.x + reach;
			float num3 = origin.z - reach;
			float num4 = origin.z + reach;
			for (int i = 0; i < triangles.Length; i += 3)
			{
				Vector3 vector = vertices[triangles[i]];
				Vector3 vector2 = vertices[triangles[i + 1]];
				Vector3 vector3 = vertices[triangles[i + 2]];
				if ((!(vector.x > num2) || !(vector2.x > num2) || !(vector3.x > num2)) && (!(vector.x < num) || !(vector2.x < num) || !(vector3.x < num)) && (!(vector.z > num4) || !(vector2.z > num4) || !(vector3.z > num4)) && (!(vector.z < num3) || !(vector2.z < num3) || !(vector3.z < num3)))
				{
					Vector3 vector4 = vector2 - vector;
					Vector3 vector5 = vector3 - vector;
					float num5 = HorizontalCross(vector4, vector5);
					if (!(Mathf.Abs(num5) < 0.001f) && !(Mathf.Abs(num5) < Vector3.Cross(vector4, vector5).magnitude * 0.7f))
					{
						townRiver.Add(new TownTriangle
						{
							Start = vector,
							EdgeA = vector4,
							EdgeB = vector5,
							InverseArea = 1f / num5
						});
					}
				}
			}
		}

		private static float HorizontalCross(Vector3 a, Vector3 b)
		{
			return a.x * b.z - a.z * b.x;
		}

		private void AddNativeRivers(RiverCollision collision, float visualOffset, Vector3 origin, float reach)
		{
			if (collision == null || NativeVolumes == null || NativeNormalOffset == null || NativeVerticalOffset == null || !(NativeVolumes.GetValue(collision) is List<TriggerShape> list))
			{
				return;
			}
			float num = ReadSetting(collision, NativeNormalOffset, -0.5f);
			float num2 = ReadSetting(collision, NativeVerticalOffset, -0.5f);
			foreach (TriggerShape item in list)
			{
				if (item == null || !item.gameObject.activeInHierarchy)
				{
					continue;
				}
				BoxCollider component = item.GetComponent<BoxCollider>();
				if (!(component == null) && component.enabled && component.isTrigger)
				{
					Transform transform = component.transform;
					if (!(transform.up.y < 0.7f))
					{
						Vector3 vector = transform.TransformPoint(component.center + Vector3.up * (component.size.y * 0.5f));
						vector += Vector3.up * (visualOffset - num2) - transform.up * num;
						Vector3 vector2 = transform.TransformVector(Vector3.forward * (component.size.z * 0.5f));
						float magnitude = transform.TransformVector(Vector3.right * (component.size.x * 0.5f)).magnitude;
						AddRiver(vector - vector2, vector + vector2, magnitude, magnitude, origin, reach);
					}
				}
			}
		}

		private void AddRiver(Vector3 start, Vector3 end, float startWidth, float endWidth, Vector3 origin, float reach)
		{
			if (!Finite(start) || !Finite(end) || !Finite(startWidth) || !Finite(endWidth) || startWidth <= 0f || endWidth <= 0f)
			{
				return;
			}
			Vector2 vector = new Vector2(end.x - start.x, end.z - start.z);
			float magnitude = vector.magnitude;
			if (!(magnitude < 0.01f))
			{
				Vector2 vector2 = vector / magnitude;
				Vector2 vector3 = new Vector2(origin.x - start.x, origin.z - start.z);
				Vector2 vector4 = vector2 * Mathf.Clamp(Vector2.Dot(vector3, vector2), 0f, magnitude);
				float num = reach + Mathf.Max(startWidth, endWidth);
				if (!((vector3 - vector4).sqrMagnitude > num * num))
				{
					rivers.Add(new RiverStrip
					{
						Start = start,
						Along = vector2,
						Across = new Vector2(0f - vector2.y, vector2.x),
						Length = magnitude,
						Slope = (end.y - start.y) / magnitude,
						StartWidth = startWidth,
						WidthSlope = (endWidth - startWidth) / magnitude
					});
				}
			}
		}

		internal bool TryContact(Vector3 from, Vector3 to, out Vector3 point, out Vector3 flightPoint, out FishingSpot zone, out FishingLootRegion region)
		{
			point = (flightPoint = Vector3.zero);
			zone = null;
			region = FishingLootRegion.Town;
			if (to.y >= from.y)
			{
				return false;
			}
			float num = 2f;
			float y = 0f;
			FishingSpot[] array = spots;
			foreach (FishingSpot fishingSpot in array)
			{
				float entry = 0f;
				float exit = 1f;
				if (ClipCircle(from, to, fishingSpot, ref entry, ref exit) && ClipSurface(fishingSpot.y - from.y, fishingSpot.y - to.y, ref entry, ref exit) && (entry < num - .00001f || (zone != null && Mathf.Abs(entry - num) <= .00001f && fishingSpot.radius < zone.radius)))
				{
					num = entry;
					y = fishingSpot.y;
					zone = fishingSpot;
					region = fishingSpot.LootRegion;
				}
			}
			{
				foreach (TownTriangle item in townRiver)
				{
					if (item.TryContact(from, to, out var entry2, out var height) && entry2 < num - .00001f)
					{
						num = entry2;
						y = height;
                        zone = null;
                        region = FishingLootRegion.Town;
					}
				}
				foreach (RiverStrip river in rivers)
				{
					if (river.TryContact(from, to, out var entry3, out var height2) && entry3 < num - .00001f)
					{
						num = entry3;
						y = height2;
                        zone = null;
						region = FishingLootRegion.Forest;
					}
				}
			}
			if (TryForestPondContact(from, to, out var pondEntry, out var pondHeight) && pondEntry < num - .00001f)
			{
				num = pondEntry;
				y = pondHeight;
				zone = null;
				region = FishingLootRegion.Forest;
			}
			if (TryLavaContact(from, to, out var lavaEntry) && lavaEntry < num - .00001f)
			{
				num = lavaEntry;
				y = FishingLavaSea.Surface;
				zone = null;
				region = FishingLootRegion.Lava;
			}
			if (num > 1f)
			{
				return false;
			}
			flightPoint = Vector3.Lerp(from, to, num);
			point = new Vector3(flightPoint.x, y, flightPoint.z);
			return true;
		}

		internal bool TryReelSurface(Vector3 position, out Vector3 surface)
		{
			Vector3 vector = Vector3.up * 0.6f;
			if (TryContact(position + vector, position - vector, out surface, out var _, out var _, out var _))
			{
				return Mathf.Abs(surface.y - position.y) <= 0.6f;
			}
			return false;
		}

		internal bool ReleasedFishReachedWater(Vector3 previous, Vector3 current)
		{
			if (TryContact(previous, current, out var _, out var _, out var _, out var _))
			{
				return true;
			}
			if (TryReelSurface(current, out var surface))
			{
				return current.y <= surface.y;
			}
			return false;
		}

		private static bool ClipSurface(float fromDepth, float toDepth, ref float entry, ref float exit)
		{
			if (Clip(fromDepth, toDepth, ref entry, ref exit))
			{
				return Clip(0.45f - fromDepth, 0.45f - toDepth, ref entry, ref exit);
			}
			return false;
		}

		private static bool Clip(float from, float to, ref float entry, ref float exit)
		{
			if (from >= 0f && to >= 0f)
			{
				return true;
			}
			if (from < 0f && to < 0f)
			{
				return false;
			}
			float b = from / (from - to);
			if (from < 0f)
			{
				entry = Mathf.Max(entry, b);
			}
			else
			{
				exit = Mathf.Min(exit, b);
			}
			return entry <= exit;
		}

		private static bool ClipCircle(Vector3 from, Vector3 to, FishingSpot spot, ref float entry, ref float exit)
		{
			Vector2 lhs = new Vector2(from.x - spot.x, from.z - spot.z);
			Vector2 rhs = new Vector2(to.x - from.x, to.z - from.z);
			float num = lhs.sqrMagnitude - spot.radius * spot.radius;
			float sqrMagnitude = rhs.sqrMagnitude;
			if (sqrMagnitude < 1E-08f)
			{
				return num <= 0f;
			}
			float num2 = Vector2.Dot(lhs, rhs);
			float num3 = num2 * num2 - sqrMagnitude * num;
			if (num3 < 0f)
			{
				return false;
			}
			float num4 = Mathf.Sqrt(num3);
			entry = Mathf.Max(entry, (0f - num2 - num4) / sqrMagnitude);
			exit = Mathf.Min(exit, (0f - num2 + num4) / sqrMagnitude);
			return entry <= exit;
		}

		private static float ReadSetting(Component owner, FieldInfo field, float fallback)
		{
			if (owner == null || field == null)
			{
				return fallback;
			}
			float num = (float)field.GetValue(owner);
			if (!Finite(num))
			{
				return fallback;
			}
			return num;
		}

		internal static bool Finite(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}

		internal static bool Finite(Vector3 value)
		{
			if (Finite(value.x) && Finite(value.y))
			{
				return Finite(value.z);
			}
			return false;
		}
	}
}
