using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace TownFishing
{
	internal static class FishingStereo
	{
		private struct CameraState
		{
			public Camera Camera;

			public bool Stereo;
		}

		internal const string ShaderName = "ATT_TownFishing/Lit";

		private const string Keyword = "TOWN_FISHING_STEREO";

		private static readonly Stack<CameraState> cameras = new Stack<CameraState>();

		private static int cameraFrame = -1;

		private static bool installed;

		private static bool active;

		internal static void Configure(GameObject template)
		{
			Renderer[] componentsInChildren = template.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
				for (int j = 0; j < sharedMaterials.Length; j++)
				{
					Register(sharedMaterials[j]);
				}
			}
		}

		internal static void Register(Material material)
		{
			if (!(material == null) && !(material.shader == null) && !(material.shader.name != "ATT_TownFishing/Lit"))
			{
				material.enableInstancing = true;
				if (!installed)
				{
					Camera.onPreCull = (Camera.CameraCallback)Delegate.Combine(Camera.onPreCull, new Camera.CameraCallback(BeforeCamera));
					Camera.onPreRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPreRender, new Camera.CameraCallback(BeforeRender));
					Camera.onPostRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPostRender, new Camera.CameraCallback(AfterCamera));
					installed = true;
				}
			}
		}

		private static void BeforeCamera(Camera camera)
		{
			if (cameraFrame != Time.frameCount)
			{
				cameras.Clear();
				Set(value: false);
				cameraFrame = Time.frameCount;
			}
			bool flag = camera != null && camera.stereoEnabled && XRSettings.stereoRenderingMode == XRSettings.StereoRenderingMode.SinglePassInstanced;
			cameras.Push(new CameraState
			{
				Camera = camera,
				Stereo = flag
			});
			Set(flag);
		}

		private static void BeforeRender(Camera camera)
		{
			if (cameras.Count > 0 && cameras.Peek().Camera == camera)
			{
				Set(cameras.Peek().Stereo);
			}
		}

		private static void AfterCamera(Camera camera)
		{
			if (cameras.Count != 0 && !(cameras.Peek().Camera != camera))
			{
				cameras.Pop();
				Set(cameras.Count > 0 && cameras.Peek().Stereo);
			}
		}

		private static void Set(bool value)
		{
			if (value != active)
			{
				active = value;
				if (value)
				{
					Shader.EnableKeyword("TOWN_FISHING_STEREO");
				}
				else
				{
					Shader.DisableKeyword("TOWN_FISHING_STEREO");
				}
			}
		}

		internal static void Dispose()
		{
			if (installed)
			{
				Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(BeforeCamera));
				Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(BeforeRender));
				Camera.onPostRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPostRender, new Camera.CameraCallback(AfterCamera));
				installed = false;
			}
			Set(value: false);
			cameras.Clear();
			cameraFrame = -1;
		}
	}
}
