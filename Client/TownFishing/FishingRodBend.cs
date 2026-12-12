using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TownFishing
{
	internal sealed class FishingRodBend : IDisposable
	{
		private sealed class Fitting
		{
			private readonly Transform part;

			private readonly Vector3 restPosition;

			private readonly Vector3 pivot;

			private readonly Quaternion restRotation;

			private readonly float flex;

			internal Fitting(Transform part, Vector3 localPivot)
			{
				this.part = part;
				restPosition = part.localPosition;
				restRotation = part.localRotation;
				pivot = restRotation * localPivot;
				flex = Flex(restPosition.z + pivot.z);
			}

			internal void Bend(Vector3 amount)
			{
				if (!(part == null))
				{
					Quaternion quaternion = Quaternion.FromToRotation(Vector3.forward, Vector3.forward + amount * (2f * flex / 0.84499997f));
					part.localRotation = quaternion * restRotation;
					part.localPosition = restPosition + amount * (flex * flex) + pivot - quaternion * pivot;
				}
			}
		}

		private sealed class Shaft : IDisposable
		{
			private readonly MeshFilter filter;

			private readonly Mesh original;

			private readonly Mesh mesh;

			private readonly Vector3[] rest;

			private readonly Vector3[] restNormals;

			private readonly Vector3[] vertices;

			private readonly Vector3[] normals;

			private readonly float[] flex;

			internal static Shaft Create(Transform part)
			{
				MeshFilter meshFilter = ((part != null) ? part.GetComponent<MeshFilter>() : null);
				Mesh mesh = ((meshFilter != null) ? meshFilter.sharedMesh : null);
				if (!(mesh != null) || !mesh.isReadable)
				{
					return null;
				}
				return new Shaft(meshFilter, mesh);
			}

			private Shaft(MeshFilter filter, Mesh original)
			{
				this.filter = filter;
				this.original = original;
				rest = original.vertices;
                restNormals = original.normals;
                vertices = new Vector3[rest.Length];
                normals = new Vector3[rest.Length];
                flex = new float[rest.Length];
                for (int i = 0; i < rest.Length; i++)
                    flex[i] = Flex(rest[i].z);

                mesh = UnityEngine.Object.Instantiate(original);
                mesh.name = original.name + " (flex)";
                mesh.MarkDynamic();
                Bounds bounds = original.bounds;
				bounds.Expand(0.5f);
				mesh.bounds = bounds;
				filter.sharedMesh = mesh;
			}

			internal void Bend(Vector3 amount)
			{
				for (int i = 0; i < rest.Length; i++)
				{
					float num = flex[i];
					vertices[i] = rest[i] + amount * (num * num);
					Vector3 lhs = restNormals[i];
					lhs.z -= Vector3.Dot(lhs, amount) * (2f * num / 0.84499997f);
					normals[i] = lhs.normalized;
				}
				mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
				mesh.normals = normals;
			}

			public void Dispose()
			{
				if (filter != null)
				{
					filter.sharedMesh = original;
				}
				UnityEngine.Object.Destroy(mesh);
			}
		}

		private const float FlexStart = 0.19f;

		private const float FlexLength = 0.84499997f;

		private readonly Shaft shaft;



		private readonly Fitting[] fittings;

		private Vector3 bend;
        private readonly LineRenderer thread;
        private readonly Vector3[] threadRest;

		internal FishingRodBend(Transform art, Transform tip)
		{
			thread = art.Find("Threaded fishing line")?.GetComponent<LineRenderer>();
            if (thread != null)
            {
                threadRest = new Vector3[thread.positionCount];
                thread.GetPositions(threadRest);
            }
            shaft = Shaft.Create(art.Find("Fishing shaft"));
			List<Fitting> list = new List<Fitting>
			{
				new Fitting(tip, Vector3.zero)
			};
			foreach (Transform item in art)
			{
				if (item.name.StartsWith("Line guide ", StringComparison.Ordinal) || item.name.StartsWith("Guide foot ", StringComparison.Ordinal) || item.name.StartsWith("Pole binding ", StringComparison.Ordinal))
				{
					Mesh mesh = item.GetComponent<MeshFilter>()?.sharedMesh;
					if (mesh != null && mesh.bounds.center.z > 0.19f)
					{
						list.Add(new Fitting(item, mesh.bounds.center));
					}
				}
			}
			fittings = list.ToArray();
		}

		private static float Flex(float z)
		{
			return Mathf.Clamp01((z - 0.19f) / 0.84499997f);
		}

		internal void Follow(Vector3 target, float blend)
		{
			Vector3 next = Vector3.Lerp(bend, target, blend);
			if (target.sqrMagnitude == 0f && next.sqrMagnitude < 1E-06f)
			{
				next = Vector3.zero;
			}
			Apply(next);
		}

		internal void Reset()
		{
			Apply(Vector3.zero);
		}

		private void Apply(Vector3 next)
		{
			if (!((bend - next).sqrMagnitude < 1E-08f) || (!(next.sqrMagnitude > 0f) && bend.sqrMagnitude != 0f))
			{
				bend = next;
				if (thread != null)
                {
                    for (int i = 0; i < threadRest.Length; i++)
                    {
                        Vector3 p = threadRest[i];
                        float flex = Flex(p.z);
                        thread.SetPosition(i, p + bend * (flex * flex));
                    }
                }
                shaft?.Bend(bend);
				Fitting[] array = fittings;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].Bend(bend);
				}
			}
		}

		public void Dispose()
		{
			Reset();
            Fitting[] array = fittings;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Bend(Vector3.zero);
			}
			shaft?.Dispose();
		}
	}
}
