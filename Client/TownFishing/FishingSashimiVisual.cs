using System;
using System.Collections.Generic;
using UnityEngine;

namespace TownFishing
{
	internal static class FishingSashimiVisual
	{
		private static readonly int[,] Tones =
        {
            // Flesh, fat, skin, skin highlight, cooked centre
            {0xd98342,0xffdfa1,0x304731,0xaec74d,0xefad57}, // Perch
            {0xd63d22,0xffbd8a,0x8c2c23,0xff9730,0xe58043}, // Copperfin
            {0xea727a,0xffdbc9,0x293861,0x98bfea,0xeab697}, // Moon Trout
            {0xf36236,0xffce8b,0x07566b,0x2adcc8,0xefa06b}, // Swiftfin
            {0xbc658d,0xffced8,0x412659,0x67ebce,0xd5988e}  // Cavefin
        };

        // Clockwise cut face. The narrow outside strip retains the fish skin.
        private static readonly Vector2[] Profile = {
            new Vector2(-.97f,.61f), new Vector2(-.85f,.89f),
            new Vector2(-.74f,.96f), new Vector2(-.70f,.96f),
            new Vector2(-.52f,.97f), new Vector2(-.28f,.99f),
            new Vector2(-.07f,1f), new Vector2(.14f,.99f),
            new Vector2(.38f,.95f), new Vector2(.65f,.90f),
            new Vector2(.85f,.82f), new Vector2(.97f,.60f),
            new Vector2(1,.14f), new Vector2(.98f,-.48f),
            new Vector2(.84f,-.84f), new Vector2(.44f,-.95f),
            new Vector2(.04f,-1), new Vector2(-.37f,-.98f),
            new Vector2(-.68f,-.94f), new Vector2(-.73f,-.93f),
            new Vector2(-.90f,-.82f), new Vector2(-.99f,-.43f),
            new Vector2(-1,.06f)
        };

        private static Color Tone(int rgb)
        {
            return new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,255);
        }

        private static readonly Mesh[] Meshes = new Mesh[FishingConfig.Species.Length];

		private static readonly Mesh[] CookedMeshes = new Mesh[FishingConfig.Species.Length];

		private static Material material;

		internal static void Attach(GameObject root, GameObject fishVisual, int speciesIndex, bool cooked = false)
		{
			if (material == null)
			{
				material = CreateMaterial(fishVisual);
			}
			Mesh[] array = (cooked ? CookedMeshes : Meshes);

			if (array[speciesIndex] == null)
			{
				array[speciesIndex] = BuildMesh(root.name, speciesIndex, cooked);
			}
			GameObject gameObject = new GameObject("Art");
			gameObject.layer = root.layer;
			gameObject.transform.SetParent(root.transform, worldPositionStays: false);
			gameObject.AddComponent<MeshFilter>().sharedMesh = array[speciesIndex];
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = material;
			meshRenderer.receiveShadows = true;
		}

		internal static Material CreateMaterial(GameObject fishVisual)
		{
			MeshRenderer[] componentsInChildren = fishVisual.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				Material sharedMaterial = componentsInChildren[i].sharedMaterial;
				if (!(sharedMaterial == null) && !(sharedMaterial.shader == null) && !(sharedMaterial.shader.name != "ATT_TownFishing/Lit"))
				{
					Material obj = new Material(sharedMaterial);
					obj.name = "Town Fishing sashimi";
					obj.color = Color.white;
					obj.mainTexture = Texture2D.whiteTexture;
					obj.SetFloat("_UseAtlas", 0f);
					obj.SetFloat("_UseVertexColor", 1f);
					obj.SetFloat("_Glow", 0f);
					FishingStereo.Register(obj);
					return obj;
				}
			}
			throw new InvalidOperationException("A stereo-compatible fishing material is required for sashimi.");
		}

		private static Mesh BuildMesh(string name, int species, bool cooked)
        {
            Color flesh=Tone(Tones[species,cooked?4:0]);
            Color fat=Tone(Tones[species,1]);
            Color skin=Tone(Tones[species,2]);
            Color glint=Tone(Tones[species,3]);
            Color crust=Tone(0x762509);
            const int rows=32;
            int count=Profile.Length;
            var vertices=new List<Vector3>();
            var colors=new List<Color32>();
            var indices=new List<int>();
            int spacing=species==1?5:species==3?6:7;

            for(int i=0;i<=rows;i++)
            {
                float t=i/(float)rows;
                // Avoid negative rounding at sin(pi) before the fractional power.
                float arch=i==rows?0f:Mathf.Sin(t*Mathf.PI);
                float width=.35f+.27f*t+.51f*Mathf.Pow(arch,.75f);
                if(species==1)width+=.14f*(1-arch);
                if(species==2)width+=.12f*(1-t)-.20f*t;
                if(species==3)width-=.21f*(1-t);
                if(species==4)width+=.17f*arch-.15f*t;
                float thickness=.46f+.26f*t+.43f*arch;
                float bend=(species==3?.010f:.006f)*(arch-.55f)-.005f*(1-t);
                float bevel=i==0||i==rows?.76f:1f;
                for(int j=0;j<count;j++)
                {
                    var p=Profile[j];
                    // Curved bands stay part of the surface even when held up close.
                    float wave=.011f*p.x+.007f*p.x*p.x+.0018f*Mathf.Sin(9*t+3*p.x+species);
                    float z=.092f*(t-.5f)+wave*arch;
                    float seam=i%spacing==3?Mathf.Clamp01(1-p.x*p.x)*arch:0;
                    vertices.Add(new Vector3(bend+.025f*p.x*width,
                        .008f*p.y*thickness*bevel*(1-.055f*seam),z));

                    Color c=Color.Lerp(flesh,fat,.085f*(1+p.x)+.06f*arch);
                    if(j<=2||j>=19)
                    {
                        float shine=j==1||j==20?.87f:.34f;
                        if(species==4)shine=j==1?.52f:.07f;
                        if(species==0 && i%7<2)shine=.04f;
                        if(species==1)shine*=i%4==0?.4f:1;
                        if(species==3 && j==22)c=Tone(0xf5d552);
                        else c=Color.Lerp(skin,glint,shine);
                        if((species==2||species==4) && (i+2*j)%7==0)
                            c=species==2?Tone(0x182344):glint;
                        if(cooked)c=Color.Lerp(c,crust,.31f);
                    }
                    else if(cooked)
                    {
                        float toast=Mathf.Clamp01((Mathf.Abs(p.x)-.33f)*1.85f);
                        if(i==0||i==rows)toast=.98f;
                        else if(i==1||i==rows-1)toast=Mathf.Max(.54f,toast);
                        if(i%9==6)toast=Mathf.Max(toast,.95f*arch);
                        if(i%9==5)toast=Mathf.Max(toast,.32f*arch);
                        c=Color.Lerp(c,crust,toast);
                    }
                    else
                    {
                        if(j==3||j==18)c=Color.Lerp(flesh,fat,.72f);
                        if(i%spacing==3)c=Color.Lerp(c,fat,.68f+.28f*seam);
                        if(i%spacing==2)c=Color.Lerp(c,skin,.13f);
                    }
                    colors.Add(c);
                }
            }
            for(int i=0;i<rows;i++)
            for(int j=0;j<count;j++){
                int a=i*count+j,b=i*count+(j+1)%count;
                Triangle(a,a+count,b); Triangle(b,a+count,b+count);
            }
            for(int end=0;end<2;end++){
                int first=end*rows*count;
                int center=vertices.Count;
                vertices.Add((vertices[first+12]+vertices[first+22])*.5f);
                colors.Add(cooked?crust:flesh);
                for(int j=0;j<count;j++){
                    int a=first+j,b=first+(j+1)%count;
                    if(end==0)Triangle(center,a,b);else Triangle(center,b,a);
                }
            }
            var mesh=new Mesh{name=name+" fillet"};

            // Fit the existing 52 x 16 x 92 mm pickup on both client and server.
            var bounds=new Bounds(vertices[0],Vector3.zero);
            foreach(var vertex in vertices)bounds.Encapsulate(vertex);
            var scale=new Vector3(.052f/bounds.size.x,.016f/bounds.size.y,.092f/bounds.size.z);
            for(int i=0;i<vertices.Count;i++)vertices[i]=Vector3.Scale(vertices[i]-bounds.center,scale);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;

            void Triangle(int a,int b,int c){
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
        }

        internal static void Dispose()
		{
			if (material != null)
			{
				UnityEngine.Object.Destroy(material);
			}
			material = null;
			for (int i = 0; i < Meshes.Length; i++)
			{
				if (Meshes[i] != null)
				{
					UnityEngine.Object.Destroy(Meshes[i]);
				}
				if (CookedMeshes[i] != null)
				{
					UnityEngine.Object.Destroy(CookedMeshes[i]);
				}
				Meshes[i] = null;
				CookedMeshes[i] = null;
			}
		}
	}
}





