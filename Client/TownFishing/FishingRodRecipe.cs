using System;
using System.Collections.Generic;
using System.Linq;
using Alta;
using Alta.Crafting;
using Alta.Networking;
using Alta.Pages;
using MelonLoader;
using SyncLib.Crafting;
using UnityEngine;

namespace TownFishing
{
	internal static class FishingRodRecipe
	{
		private sealed class AssemblyMesh
		{
			private const int Sides = 8;

			private static readonly Vector2[] Rim = new Vector2[8]
			{
				new Vector2(1f, 0f),
				new Vector2(0.707107f, 0.707107f),
				new Vector2(0f, 1f),
				new Vector2(-0.707107f, 0.707107f),
				new Vector2(-1f, 0f),
				new Vector2(-0.707107f, -0.707107f),
				new Vector2(0f, -1f),
				new Vector2(0.707107f, -0.707107f)
			};

			private static readonly Vector3 BenchOrigin = new Vector3(-0.045f, 0.1f, -0.2f);

			private readonly List<Vector3> vertices = new List<Vector3>();

			private readonly List<Vector3> normals = new List<Vector3>();

			private readonly List<Vector2> uv = new List<Vector2>();

			private readonly List<int> triangles = new List<int>();

			internal void Tube(Vector3 u, Vector3 v, Vector3[] centres, float[] radii)
			{
				int count = vertices.Count;
				for (int i = 0; i < centres.Length; i++)
				{
					for (int j = 0; j <= 8; j++)
					{
						Vector2 vector = Rim[j % 8];
						Vector3 vector2 = vector.x * u + vector.y * v;
						Vertex(centres[i] + vector2 * radii[i], vector2, new Vector2((float)j / 8f, (float)i / (float)(centres.Length - 1)));
					}
				}
				for (int k = 0; k < centres.Length - 1; k++)
				{
					for (int l = 0; l < 8; l++)
					{
						int num = count + k * 9 + l;
						int num2 = num + 8 + 1;
						Triangle(num, num + 1, num2 + 1);
						Triangle(num, num2 + 1, num2);
					}
				}
				int num3 = centres.Length - 1;
				Vector3 direction = Vector3.Cross(u, v);
				Cap(centres[0], radii[0], u, v, direction, forward: false);
				Cap(centres[num3], radii[num3], u, v, direction, forward: true);
			}

			private void Cap(Vector3 centre, float radius, Vector3 u, Vector3 v, Vector3 direction, bool forward)
			{
				int count = vertices.Count;
				Vector3 normal = (forward ? direction : (-direction));
				Vertex(centre, normal, new Vector2(0.5f, 0.5f));
				Vector2[] rim = Rim;
				for (int i = 0; i < rim.Length; i++)
				{
					Vector2 vector = rim[i];
					Vertex(centre + (vector.x * u + vector.y * v) * radius, normal, vector * 0.5f + new Vector2(0.5f, 0.5f));
				}
				for (int j = 0; j < 8; j++)
				{
					int num = count + 1 + j;
					int num2 = count + 1 + (j + 1) % 8;
					if (forward)
					{
						Triangle(count, num, num2);
					}
					else
					{
						Triangle(count, num2, num);
					}
				}
			}

			private void Vertex(Vector3 position, Vector3 normal, Vector2 textureCoordinate)
			{
				vertices.Add(BenchOrigin + position * 0.48f);
				normals.Add(normal);
				uv.Add(textureCoordinate);
			}

			private void Triangle(int a, int b, int c)
			{
				triangles.Add(a);
				triangles.Add(b);
				triangles.Add(c);
			}

			internal Mesh Create(string name)
			{
				Mesh mesh = new Mesh();
				mesh.name = "Fishing rod - " + name;
				mesh.SetVertices(vertices);
				mesh.SetNormals(normals);
				mesh.SetUVs(0, uv);
				mesh.SetTriangles(triangles, 0);
				mesh.RecalculateBounds();
				return mesh;
			}
		}

		internal const string PageName = "ATT_FishingRecipe_Rod";

		private const string RecipeKey = "TownFishing/Workbench/Rod/v1";

		private const uint Stick = 61674u;

		private const uint RopeClump = 43836u;

		private const uint MetalBuckle = 62594u;

		private static Glyph rodGlyph;

        internal static void Register(MelonMod owner, NetworkPrefab result, int tier = 0)
		{
			AssemblyMesh assemblyMesh = new AssemblyMesh();
			assemblyMesh.Tube(Vector3.right, Vector3.up, new Vector3[2]
			{
				new Vector3(0f, 0f, -0.15f),
				new Vector3(0f, 0f, 0.15f)
			}, new float[2] { 0.021f, 0.019f });
			AssemblyMesh assemblyMesh2 = new AssemblyMesh();
			assemblyMesh2.Tube(Vector3.right, Vector3.up, new Vector3[3]
			{
				new Vector3(0f, 0f, 0.15f),
				new Vector3(0f, 0.012f, 0.55f),
				new Vector3(0f, 0.042f, 1.035f)
			}, new float[3] { 0.015f, 0.01f, 0.004f });
			AssemblyMesh assemblyMesh3 = new AssemblyMesh();
			assemblyMesh3.Tube(Vector3.right, Vector3.up, new Vector3[2]
			{
				new Vector3(0f, 0f, -0.12f),
				new Vector3(0f, 0f, 0.055f)
			}, new float[2] { 0.023f, 0.022f });
			assemblyMesh3.Tube(Vector3.up, Vector3.forward, new Vector3[2]
			{
				new Vector3(0.045f, 0.1f, 0.16f),
				new Vector3(0.081f, 0.1f, 0.16f)
			}, new float[2] { 0.033f, 0.033f });
			AssemblyMesh assemblyMesh4 = new AssemblyMesh();
			assemblyMesh4.Tube(Vector3.forward, Vector3.right, new Vector3[2]
			{
				new Vector3(0.014f, 0.015f, 0.145f),
				new Vector3(0.045f, 0.1f, 0.16f)
			}, new float[2] { 0.01f, 0.008f });
			assemblyMesh4.Tube(Vector3.up, Vector3.forward, new Vector3[2]
			{
				new Vector3(0.038f, 0.1f, 0.16f),
				new Vector3(0.045f, 0.1f, 0.16f)
			}, new float[2] { 0.048f, 0.048f });
			assemblyMesh4.Tube(Vector3.up, Vector3.forward, new Vector3[2]
			{
				new Vector3(0.081f, 0.1f, 0.16f),
				new Vector3(0.089f, 0.1f, 0.16f)
			}, new float[2] { 0.048f, 0.048f });
			WorkbenchStage[] stages = new WorkbenchStage[4]
			{
				Stage(61674u, 0, assemblyMesh.Create("Oak handle")),
				Stage(tier == 2 ? 50988u : tier == 1 ? 47118u : Stick, 0, assemblyMesh2.Create("Rod shaft")),
				Stage(43836u, 1, assemblyMesh3.Create("Grip and line")),
				Stage(MetalBuckle, 2, assemblyMesh4.Create("Reel casing"))
			};
			RegisteredWorkbenchRecipe registeredWorkbenchRecipe = WorkbenchRecipeRegistry.Register(owner, new WorkbenchRecipeDefinition
			{
				Key = tier == 0 ? RecipeKey : RecipeKey + "/" + result.name,
				PagePrefabName = tier == 0 ? PageName : PageName + (tier == 1 ? "_Trail" : "_Deepwater"),
				Result = result,
				ResultGlyph = rodGlyph ?? (rodGlyph = CreateGlyph()),
				Stages = stages,
				SpawnOffset = new SerializedTransform
				{
					position = new Vector3(0f, 0.29f, -0.3f),
					rotation = Quaternion.Euler(0f, 35f, 0f),
					scale = Vector3.one
				}
			});
            // Keep the registered recipe identity and use a separate icon for the finished item.
            if (tier > 0)
                FishingNative.Set(result.GetComponent<Pickup>().Item, "glyph", CreateGlyph(tier));
            Core.Log("FISHING_CRAFTING_READY " + registeredWorkbenchRecipe.Page.name + " #" + registeredWorkbenchRecipe.Page.Hash
                + " native recipe #" + registeredWorkbenchRecipe.RecipeHash);
		}

		private static WorkbenchStage Stage(uint ingredient, int level, Mesh mesh)
		{
			Bounds bounds = mesh.bounds;
			if (mesh.vertexCount < 3 || bounds.min.y < 0f || bounds.max.y > 0.3f || bounds.size.z > 0.6f)
			{
				throw new InvalidOperationException("Fishing workbench mesh is outside its assembly space: " + mesh.name);
			}
			return new WorkbenchStage
			{
				IngredientPrefabHash = ingredient,
				Level = level,
				Mesh = mesh,
				CollisionMesh = MakeCollisionMesh(bounds, mesh.name),
				Nails = null
			};
		}

		private static Mesh MakeCollisionMesh(Bounds bounds, string name)
		{
			Vector3 vector = bounds.size + Vector3.one * 0.004f;
			for (int i = 0; i < 3; i++)
			{
				vector[i] = Mathf.Max(0.018f, vector[i]);
			}
			Vector3 vector2 = bounds.center - vector * 0.5f;
			Vector3 vector3 = bounds.center + vector * 0.5f;
			Mesh mesh = new Mesh();
			mesh.name = name + " collision";
			mesh.vertices = new Vector3[8]
			{
				new Vector3(vector2.x, vector2.y, vector2.z),
				new Vector3(vector3.x, vector2.y, vector2.z),
				new Vector3(vector3.x, vector3.y, vector2.z),
				new Vector3(vector2.x, vector3.y, vector2.z),
				new Vector3(vector2.x, vector2.y, vector3.z),
				new Vector3(vector3.x, vector2.y, vector3.z),
				new Vector3(vector3.x, vector3.y, vector3.z),
				new Vector3(vector2.x, vector3.y, vector3.z)
			};
			mesh.triangles = new int[36]
			{
				0, 2, 1, 0, 3, 2, 4, 5, 6, 4,
				6, 7, 0, 1, 5, 0, 5, 4, 3, 7,
				6, 3, 6, 2, 0, 4, 7, 0, 7, 3,
				1, 2, 6, 1, 6, 5
			};
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static Glyph CreateGlyph(int tier = 0)
		{
			uint hash = 2166136261u;
			string text = tier == 0 ? "TownFishing/FishingRod/Glyph/v1" : "TownFishing/FishingRod/Glyph/v1/" + tier;
			foreach (char c in text)
			{
				hash = (hash ^ c) * 16777619;
			}
			hash = 1 + hash % 65533;
			if (HashedGeneralValue<Glyph>.All.Any((Glyph value) => value.Hash == hash))
			{
				throw new InvalidOperationException("Fishing rod glyph hash collision: " + hash);
			}
			Glyph glyph = ScriptableObject.CreateInstance<Glyph>();
			glyph.name = tier == 0 ? "Fishing Rod" : tier == 1 ? "Trail Rod" : "Deepwater Rod";
			FishingNative.Set(glyph, "hash", (int)hash);
			FishingNative.Set(glyph, "sprite", CreateGlyphSprite(tier));
			((Dictionary<uint, Glyph>)FishingNative.Field(typeof(HashedGeneralValue<Glyph>), "items").GetValue(null)).Add(hash, glyph);
			FishingNative.Field(typeof(HashedGeneralValue<Glyph>), "itemsByName").SetValue(null, null);
			return glyph;
		}

		private static Sprite CreateGlyphSprite(int tier)
		{
			Color32 color = tier == 2 ? new Color32(27, 54, 128, 255) : tier == 1 ? new Color32(42, 82, 29, 255) : new Color32(45, 28, 16, 255);
			Color32[] array = new Color32[9216];
			Vector2[] array2 = new Vector2[4]
			{
				new Vector2(12f, 17f),
				new Vector2(29f, 39f),
				new Vector2(52f, 66f),
				new Vector2(75f, 81f)
			};
			Vector2[] stroke = new Vector2[6]
			{
				array2[3],
				new Vector2(80f, 58f),
				new Vector2(79f, 34f),
				new Vector2(73f, 27f),
				new Vector2(66f, 30f),
				new Vector2(65f, 36f)
			};
			Vector2 b = new Vector2(39f, 37f);
			for (int i = 0; i < 96; i++)
			{
				for (int j = 0; j < 96; j++)
				{
					Vector2 vector = new Vector2((float)j + 0.5f, (float)i + 0.5f);
					float a = Mathf.Min(StrokeDistance(vector, array2) - 2.6f, StrokeDistance(vector, stroke) - 1.25f);
					a = Mathf.Min(a, Mathf.Abs(Vector2.Distance(vector, b) - 5.1f) - 1.6f);
                    for (int mark = 0; mark < tier; mark++)
                        a = Mathf.Min(a, Vector2.Distance(vector, new Vector2(18 + 12 * mark, 75)) - 4f);
					color.a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.5f - a));
					array[i * 96 + j] = color;
				}
			}
			Texture2D texture2D = new Texture2D(96, 96, TextureFormat.RGBA32, mipChain: false);
			texture2D.name = "Fishing rod recipe ink";
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.filterMode = FilterMode.Bilinear;
			texture2D.hideFlags = HideFlags.DontSave;
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return Sprite.Create(texture2D, new Rect(0f, 0f, 96f, 96f), new Vector2(0.5f, 0.5f), 100f);
		}

		private static float StrokeDistance(Vector2 point, Vector2[] stroke)
		{
			float num = float.PositiveInfinity;
			for (int i = 1; i < stroke.Length; i++)
			{
				Vector2 vector = stroke[i - 1];
				Vector2 vector2 = stroke[i] - vector;
				float num2 = Mathf.Clamp01(Vector2.Dot(point - vector, vector2) / vector2.sqrMagnitude);
				num = Mathf.Min(num, Vector2.Distance(point, vector + vector2 * num2));
			}
			return num;
		}
	}
}
