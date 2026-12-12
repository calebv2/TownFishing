using System;
using System.Collections.Generic;
using UnityEngine;

namespace TownFishing
{
    internal static class FishingReelArt
    {
        private static readonly Vector3 Hub = new Vector3(-.027f, -.083f, .16f);
        private static readonly Vector3 Knob = new Vector3(-.081f, 0, .072f);
        private static readonly Color32 Iron = new Color32(40, 52, 57, 255);
        private static readonly Color32 Bronze = new Color32(150, 86, 42, 255);
        private static readonly Color32 Brass = new Color32(214, 149, 69, 255);
        private static readonly Color32 Oak = new Color32(132, 75, 38, 255);
        private static readonly Color32 Leather = new Color32(80, 43, 29, 255);
        private static readonly Color32 Teal = new Color32(31, 97, 92, 255);
        private static readonly Color32 Flax = new Color32(206, 183, 131, 255);
        private static readonly Color32 Edge = new Color32(109, 125, 122, 255);
        private static readonly Mesh[] housings = new Mesh[3];
        private static readonly Mesh[] cranks = new Mesh[3];
        private static readonly Mesh[] shafts = new Mesh[3];
        private static readonly List<Mesh> fittings = new List<Mesh>();
        private static Material finish;

        internal static void Install(Transform art, int tier)
        {
            var crankRoot = art.Find("Reel crank");
            var handle = art.Find("Reel handle");
            var centre = art.Find("Reel centre");
            if (crankRoot == null || handle == null || centre == null)
                throw new InvalidOperationException("Fishing rod reel anchors are missing.");
            if (!finish)
            {
                finish = new Material(art.Find("Lower pole").GetComponent<Renderer>().sharedMaterial);
                finish.name = "Rod wood, leather and patinated metal";
                finish.color = Color.white;
                finish.mainTexture = Texture2D.whiteTexture;
                finish.SetFloat("_UseAtlas", 0);
                finish.SetFloat("_UseVertexColor", 1);
                finish.SetFloat("_Glow", 0);
                FishingStereo.Register(finish);



            }
            if (!housings[tier])
            {
                housings[tier] = MirrorAcrossShaft(BuildHousing(tier));
                cranks[tier] = MirrorAcrossShaft(BuildCrank(tier));
                shafts[tier] = BuildShaft(tier);
            }
            foreach (var filter in art.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.name.StartsWith("Line guide ", StringComparison.Ordinal))
                {
                    SeatGuide(filter, art);
                    continue;
                }
                UnityEngine.Object.DestroyImmediate(filter.gameObject);
            }
            Attach(art, shafts[tier]);
            centre.localPosition = crankRoot.localPosition = Hub;
            handle.localPosition = Hub + Knob;
            art.Find("Rod tip").localPosition = FishingRodGeometry.TipOffset;
            Attach(art, housings[tier]);
            Attach(crankRoot, cranks[tier]);
            ThreadGuides(art);
        }

        private static float ShaftHeight(float z) => z < .55f
            ? Mathf.Lerp(0f, .012f, (z - .17f) / .38f)
            : Mathf.Lerp(.012f, .042f, (z - .55f) / .485f);

        private static float ShaftRadius(float z) => z < .55f
            ? Mathf.Lerp(.014f, .010f, (z - .17f) / .38f)
            : Mathf.Lerp(.010f, .004f, (z - .55f) / .485f);

        private static Mesh BuildShaft(int tier)
        {
            var profile = new List<float>();
            for (int i = 0; i <= 24; i++)
            {
                float z = Mathf.Lerp(.170f, 1.035f, i / 24f);
                profile.Add(z);
                profile.Add(ShaftRadius(z));
            }
            profile.Add(1.037f);
            profile.Add(.0025f);
            var builder = new Builder();
            builder.Turn(Vector3.zero, Vector3.forward, Timber(tier), 24, profile.ToArray());
            var mesh = builder.Finish("Fishing shaft");
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].y += ShaftHeight(vertices[i].z);
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void SeatGuide(MeshFilter filter, Transform art)
        {
            var center = filter.sharedMesh.bounds.center;
            float height = ShaftHeight(center.z);
            float radius = center.z > 1f ? .010f : .013f;
            center.y = Mathf.Max(center.y, height + ShaftRadius(center.z) + radius + .001f);
            var axis = Vector3.forward;
            var guide = new Builder();
            guide.Turn(center, axis, Bronze, 24, -.003f,radius-.0037f, -.003f,radius-.0019f,
                -.0016f,radius, .0016f,radius, .003f,radius-.0019f,
                .003f,radius-.0037f, .0016f,radius-.0045f, -.0016f,radius-.0045f, -.003f,radius-.0037f);
            filter.sharedMesh = guide.Finish(filter.name);
            filter.GetComponent<MeshRenderer>().sharedMaterial = finish;
            fittings.Add(filter.sharedMesh);
            filter.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            filter.transform.localPosition = Vector3.up * (2f * height);

            // Seat the foot inside the shaft and overlap the bottom of the eyelet.
            var foot = new Builder();
            float shaftRadius = ShaftRadius(center.z);
            foot.Turn(new Vector3(0f, height, 0f), axis, Bronze, 24,
                center.z-.010f,shaftRadius*.96f, center.z-.007f,shaftRadius+.0018f,
                center.z+.007f,shaftRadius+.0018f, center.z+.010f,shaftRadius*.96f);
            foot.Beam(new Vector3(0f, height-shaftRadius+.003f, center.z),
                new Vector3(0f, 2f*height-center.y+radius-.002f, center.z), .003f,.004f, Bronze);
            var mesh = foot.Finish(filter.name.Replace("Line guide", "Guide foot"));
            fittings.Add(mesh);
            Attach(art, mesh);
        }

        private static void ThreadGuides(Transform art)
        {
            var part = new GameObject("Threaded fishing line");
            part.layer = art.gameObject.layer;
            part.transform.SetParent(art, false);
            var line = part.AddComponent<LineRenderer>();
            line.sharedMaterial = finish;
            line.useWorldSpace = false;
            line.generateLightingData = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.startColor = line.endColor = Flax;
            line.startWidth = .0024f;
            line.endWidth = .0017f;
            var guides = new List<Vector3>();
            foreach (Transform child in art)
            {
                if (!child.name.StartsWith("Line guide ", StringComparison.Ordinal))
                    continue;
                var mesh = child.GetComponent<MeshFilter>().sharedMesh;
                guides.Add(art.InverseTransformPoint(child.TransformPoint(mesh.bounds.center)));
            }
            guides.Sort((left, right) => left.z.CompareTo(right.z));
            guides.Insert(0, Hub + new Vector3(0f, .022f, .0374f));
            guides.Add(FishingRodGeometry.TipOffset);
            line.positionCount = guides.Count;
            line.SetPositions(guides.ToArray());
        }

        private static Mesh MirrorAcrossShaft(Mesh mesh)
        {
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                vertices[i].x = -vertices[i].x;

            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int second = triangles[i + 1];
                triangles[i + 1] = triangles[i + 2];
                triangles[i + 2] = second;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) normals[i].x = -normals[i].x;
            mesh.normals = normals;
            return mesh;
        }

        private static void Attach(Transform parent, Mesh mesh)
        {
            var part = new GameObject(mesh.name);
            part.layer = parent.gameObject.layer;
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = finish;
        }

        private static Color32 Timber(int tier) => tier == 2 ? new Color32(58, 70, 85, 255)
            : tier == 1 ? new Color32(102, 61, 38, 255) : Oak;

        private static Color32 WrapColor(int tier, Color32 river) => tier == 2 ? new Color32(35, 79, 175, 255)
            : tier == 1 ? new Color32(55, 108, 40, 255) : river;

        private static Color32 RimColor(int tier) => tier == 2 ? new Color32(168, 191, 207, 255)
            : tier == 1 ? new Color32(203, 100, 55, 255) : Bronze;

        private static Color32 TrimColor(int tier) => tier == 2 ? new Color32(215, 231, 234, 255)
            : tier == 1 ? new Color32(226, 144, 75, 255) : Brass;

        private static Mesh BuildHousing(int tier)
        {
            var m = new Builder();
            Vector3 z = Vector3.forward, x = Vector3.right, origin = Vector3.zero;
            m.Turn(origin, z, Timber(tier), 14, -.178f,.017f, -.161f,.025f, -.124f,.024f,
                -.082f,.0215f, -.035f,.0195f, .017f,.021f, .047f,.023f, .067f,.020f,
                .094f,.018f, .118f,.020f, .149f,.0205f, .178f,.018f, .199f,.014f);
            m.Turn(origin,z,Iron,24,-.181f,.013f, -.180f,.017f, -.176f,.022f, -.171f,.025f, -.164f,.026f, -.159f,.0258f, -.155f,.0235f);
            m.Band(origin, z, -.162f,.0257f,.004f, Brass);
            // Two leather hand rests, each with a raised seam and a contrasting whipping at its ends.
            float[] rearGrip = { -.135f,.022f, -.130f,.024f, -.112f,.0245f, -.068f,.022f,
                -.030f,.0215f, .012f,.023f, .027f,.023f, .032f,.0215f };
            m.Turn(origin,z,WrapColor(tier, Leather),24,rearGrip);
            m.Wrap(-.132f,.029f,7,(Color32)((Color)WrapColor(tier, new Color32(109,68,45,255)) * 1.2f),rearGrip);
            foreach (float p in new[]{-.134f,-.127f,.026f,.032f})
                m.Band(origin,z,p,p<0?.0258f:.024f,.005f,Teal);
            float[] foreGrip = { .089f,.018f, .097f,.0215f, .142f,.0225f, .173f,.020f, .182f,.0185f };
            m.Turn(origin,z,WrapColor(tier, Teal),24,foreGrip);
            m.Wrap(.093f,.177f,6,(Color32)((Color)WrapColor(tier, new Color32(52,107,97,255)) * 1.2f),foreGrip);
            foreach(float p in new[]{.090f,.181f,.193f}) m.Band(origin,z,p,p<.19f?.021f:.016f,.004f,Brass);
            m.Band(origin,z,.056f,.022f,.012f,Iron);
            m.Band(origin,z,.079f,.021f,.009f,Bronze);

            // Raised bands identify the rod even without relying on color.
            for (int band = 0; band < tier; band++)
                m.Band(origin, z, .110f + band * .022f, .0248f, .012f, TrimColor(tier));

            // Split yoke leaves the rear grip clear and carries the reel underneath the shaft.
            m.Beam(new Vector3(0,-.012f,.063f),new Vector3(-.008f,-.057f,.128f),.009f,.014f,Iron);
            Vector3 buildHub = new Vector3(-Hub.x, Hub.y, Hub.z);
            m.Beam(new Vector3(-.008f,-.057f,.128f), buildHub-x*.032f,.009f,.012f,Iron);
            m.Beam(new Vector3(0,-.014f,.181f), buildHub-x*.032f,.007f,.010f,Bronze);
            m.Turn(buildHub,x,Iron,20,-.040f,.011f,-.033f,.017f,.032f,.017f,.041f,.011f);
            return m.Finish("Bound oak rod and open spool");
        }

        private static Mesh BuildCrank(int tier)
        {
            var m = new Builder();
            Vector3 x = Vector3.right;
            m.Turn(Vector3.zero,x,Leather,24,-.024f,.041f,-.021f,.043f,.020f,.043f,.024f,.041f);
            for(int i=0;i<10;i++) m.Band(Vector3.zero,x,-.021f+i*.0046f,.0438f,.0035f,Flax);
            foreach(int side in new[]{-1,1})
            {
                Vector3 outward = side*x;
                Vector3 rim = outward*.027f;
                // Section sweeps back along the inside to form real open rings.
                m.Turn(rim,outward,RimColor(tier),32,-.004f,.054f,-.004f,.059f,0,.062f,.005f,.060f,.005f,.054f,-.004f,.054f);
                m.Turn(rim,outward,TrimColor(tier),32,.0044f,.056f,.0044f,.0585f,.006f,.058f,.006f,.056f,.0044f,.056f);
                m.Turn(rim,outward,Iron,24,-.008f,.015f, -.003f,.019f, .004f,.019f, .008f,.015f);
                for(int i=0;i<6;i++)
                {
                    float a = i*Mathf.PI/3;
                    Vector3 ray = new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
                    Vector3 tangent = Vector3.Cross(x,ray);
                    m.Beam(rim + ray*.012f, rim + ray*.037f + tangent*.009f,.0055f,.005f,Iron);
                    m.Beam(rim + ray*.037f + tangent*.009f, rim + ray*.057f + tangent*.006f,.005f,.0045f,Iron);
                    m.Band(rim + ray*.058f + outward*.006f,outward,0,.0022f,.002f,Edge,8);
                }
            }
            m.Turn(Vector3.zero,x,Iron,16,.028f,.017f,.036f,.020f,.043f,.016f,.046f,.010f);
            m.Beam(new Vector3(.040f,0,0),new Vector3(.049f,-.010f,.039f),.005f,.0085f,Bronze);
            m.Beam(new Vector3(.049f,-.010f,.039f),new Vector3(.055f,0,.072f),.005f,.007f,Brass);
            m.Band(Vector3.zero,x,.046f,.009f,.004f,Brass,8);
            var axle = Vector3.forward*.072f;
            m.Turn(axle,x,Iron,14,.048f,.009f,.054f,.013f,.064f,.010f,.109f,.008f);
            m.Turn(axle,x,WrapColor(tier, Oak),26,.057f,.009f, .059f,.012f, .063f,.016f, .069f,.018f, .075f,.0175f, .081f,.0169f, .093f,.018f, .100f,.0185f, .104f,.017f, .107f,.013f, .110f,.008f);
            foreach(float p in new[]{.063f,.10f}) m.Band(axle,x,p,.018f,.003f,Teal,16);
            m.Band(axle,x,.109f,.0085f,.003f,Brass,10);
            return m.Finish("Offset crank and palm knob");
        }

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> triangles = new List<int>();

            private void Vertex(Vector3 position, Vector3 normal, Color32 color)
            {
                vertices.Add(position);
                normals.Add(normal);
                colors.Add(color);
            }

            private static void Axes(Vector3 axis, out Vector3 u, out Vector3 v)
            {
                u = Vector3.Cross(Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up, axis).normalized;
                v = Vector3.Cross(axis, u);
            }

            internal void Turn(Vector3 center, Vector3 axis, Color32 color, int sides, params float[] profile)
            {
                Axes(axis, out var u, out var v);
                Sweep(center, axis, u, v, color, sides, profile);
            }

            private void Sweep(Vector3 center, Vector3 axis, Vector3 u, Vector3 v, Color32 color, int sides, params float[] profile)
            {
                int count = profile.Length / 2;
                bool closed = profile[0] == profile[profile.Length - 2] && profile[1] == profile[profile.Length - 1];
                int first = vertices.Count;
                for (int ring = 0; ring < count; ring++)
                {
                    int previous = ring == 0 ? (closed ? count - 2 : 0) : ring - 1;
                    int next = ring == count - 1 ? (closed ? 1 : ring) : ring + 1;
                    var before = new Vector2(profile[2*ring] - profile[2*previous], profile[2*ring+1] - profile[2*previous+1]);
                    var after = new Vector2(profile[2*next] - profile[2*ring], profile[2*next+1] - profile[2*ring+1]);
                    Vector2 tangent = (before.normalized + after.normalized).normalized;
                    Vector3 origin = center + axis * profile[2*ring];
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = 2f * Mathf.PI * side / sides;
                        float c = Mathf.Cos(angle), sn = Mathf.Sin(angle);
                        Vector3 radial = u*c + v*sn;
                        Vector3 normal = (tangent.x * (u*c/u.sqrMagnitude + v*sn/v.sqrMagnitude) - axis*tangent.y).normalized;
                        Vertex(origin + radial * profile[2*ring+1], normal, color);
                        if (ring == 0) continue;
                        int a = first + (ring - 1) * sides + side;
                        int b = first + (ring - 1) * sides + (side + 1) % sides;
                        Quad(a,b,b+sides,a+sides);
                    }
                }

                if (!closed)
                {
                    Cap(first, sides, center + axis*profile[0], -axis, color, true);
                    Cap(first + (count-1)*sides, sides, center + axis*profile[2*count-2], axis, color, false);
                }
            }

            private void Quad(int a, int b, int c, int d)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }

            private void Cap(int ring, int sides, Vector3 center, Vector3 normal, Color32 color, bool reverse)
            {
                int start = vertices.Count;
                Vertex(center, normal, color);
                for (int i = 0; i < sides; i++) Vertex(vertices[ring+i], normal, color);
                for (int i = 0; i < sides; i++)
                {
                    int a = start + 1 + i, b = start + 1 + (i+1)%sides;
                    triangles.Add(start);
                    triangles.Add(reverse ? b : a);
                    triangles.Add(reverse ? a : b);
                }
            }

            internal void Band(Vector3 center, Vector3 axis, float t, float radius, float width, Color32 color, int sides = 24)
            {
                Turn(center,axis,color,sides,t-width*.5f,radius*.88f,t-width*.42f,radius*.95f,
                    t-width*.26f,radius,t+width*.26f,radius,t+width*.42f,radius*.95f,t+width*.5f,radius*.88f);
            }

            internal void Beam(Vector3 start, Vector3 end, float halfWidth, float halfDepth, Color32 color)
            {
                Vector3 delta = end-start;
                Vector3 axis = delta.normalized;
                Axes(axis, out var u, out var v);
                float length = delta.magnitude;
                float bevel = Mathf.Min(length * .20f, Mathf.Min(halfWidth, halfDepth) * .40f);
                Sweep(start, axis, u*halfWidth, v*halfDepth, color, 12,
                    -bevel,.55f, 0f,.88f, bevel,1f, length-bevel,1f, length,.88f, length+bevel,.55f);
            }

            internal void Wrap(float from, float to, int turns, Color32 color, float[] grip)
            {
                const int sides = 6;
                int first = vertices.Count;
                int steps = turns * 20;
                int section = 0;
                for (int step = 0; step <= steps; step++)
                {
                    float t = (float)step / steps;
                    float z = Mathf.Lerp(from,to,t);
                    while (z > grip[section+2]) section += 2;
                    float radius = Mathf.Lerp(grip[section+1],grip[section+3],
                        Mathf.InverseLerp(grip[section],grip[section+2],z));
                    float angle = t * turns * 2f * Mathf.PI;
                    var radial = new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0f);
                    Vector3 center = radial*(radius-.0004f) + Vector3.forward*z;
                    float endTaper = Mathf.Lerp(.3f,1f,Mathf.Clamp01(Mathf.Min(step,steps-step)/4f));
                    for (int side = 0; side < sides; side++)
                    {
                        float roll = 2f * Mathf.PI * side / sides;
                        Vector3 outward = radial*Mathf.Cos(roll) - Vector3.forward*Mathf.Sin(roll);
                        Vertex(center + outward*(.00115f*endTaper),outward,color);
                        if (step == 0) continue;
                        int a = first+(step-1)*sides+side;
                        int b = first+(step-1)*sides+(side+1)%sides;
                        Quad(a,b,b+sides,a+sides);
                    }
                }
            }

            internal Mesh Finish(string name)
            {
                var mesh=new Mesh {name=name};
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
                mesh.SetNormals(normals);mesh.RecalculateBounds();
                return mesh;
            }
        }

        internal static void Dispose()
        {
            if (finish) UnityEngine.Object.Destroy(finish);
            foreach (var group in new[] { housings, cranks, shafts })
                for (int tier = 0; tier < group.Length; tier++)
                {
                    if (group[tier]) UnityEngine.Object.Destroy(group[tier]);
                    group[tier] = null;
                }



            foreach (var fitting in fittings) UnityEngine.Object.Destroy(fitting);
            fittings.Clear();
        }
    }
}
