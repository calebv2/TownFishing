using System;
using System.Collections.Generic;
using UnityEngine;

namespace TownFishing
{
    internal static class FishingReelArt
    {
        private static readonly Vector3 Hub = new Vector3(-.027f, -.083f, .16f);
        private static readonly Vector3 Knob = new Vector3(-.081f, 0, .072f);
        private static readonly Color32 Iron = new Color32(24, 37, 47, 255);
        private static readonly Color32 Bronze = new Color32(150, 86, 42, 255);
        private static readonly Color32 Brass = new Color32(228, 158, 62, 255);
        private static readonly Color32 Oak = new Color32(114, 52, 25, 255);
        private static readonly Color32 Leather = new Color32(80, 43, 29, 255);
        private static readonly Color32 Teal = new Color32(12, 93, 91, 255);
        private static readonly Color32 Flax = new Color32(206, 183, 131, 255);
        private static readonly Color32 Edge = new Color32(109, 125, 122, 255);
        private static Mesh housing, crank, shaft;
        private static readonly List<Mesh> fittings = new List<Mesh>();
        private static Material finish;

        internal static void Install(Transform art)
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
            if (!housing)
            {
                housing = MirrorAcrossShaft(BuildHousing());
                crank = MirrorAcrossShaft(BuildCrank());
                shaft = BuildShaft();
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
            Attach(art, shaft);
            centre.localPosition = crankRoot.localPosition = Hub;
            handle.localPosition = Hub + Knob;
            art.Find("Rod tip").localPosition = FishingRodGeometry.TipOffset;
            Attach(art, housing);
            Attach(crankRoot, crank);
            ThreadGuides(art);
        }

        private static float ShaftHeight(float z) => z < .55f
            ? Mathf.Lerp(0f, .012f, (z - .17f) / .38f)
            : Mathf.Lerp(.012f, .042f, (z - .55f) / .485f);

        private static float ShaftRadius(float z) => z < .55f
            ? Mathf.Lerp(.014f, .010f, (z - .17f) / .38f)
            : Mathf.Lerp(.010f, .004f, (z - .55f) / .485f);

        private static Mesh BuildShaft()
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
            builder.Turn(Vector3.zero, Vector3.forward, Oak, 24, profile.ToArray());
            foreach(float z in new[]{.212f,.535f,.805f,.982f}){
                float radius=ShaftRadius(z);
                builder.Turn(Vector3.zero,Vector3.forward,Teal,16,
                    z-.018f,radius+.0005f,z-.016f,radius+.0016f,z+.012f,radius+.001f,z+.014f,radius);
                foreach(float offset in new[]{-.014f,.009f})
                    builder.Band(Vector3.zero,Vector3.forward,z+offset,radius+.002f,.004f,Brass,16);
            }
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
            foot.Turn(new Vector3(0f, height, 0f), axis, Brass, 24,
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

        private static Mesh BuildHousing()
        {
            var m = new Builder();
            Vector3 z = Vector3.forward, x = Vector3.right, origin = Vector3.zero;
            m.Turn(origin, z, Oak, 14, -.178f,.017f, -.161f,.022f, -.124f,.020f,
                -.082f,.0215f, -.035f,.0195f, .017f,.021f, .047f,.023f, .067f,.020f,
                .094f,.018f, .118f,.020f, .149f,.0205f, .178f,.018f, .199f,.014f);
            m.Turn(origin,z,Iron,24,-.169f,.024f, -.164f,.026f, -.158f,.0258f, -.155f,.024f, -.139f,.024f, -.136f,.022f);
            m.Band(origin, z, -.162f,.027f,.004f, Brass);
            // Two leather hand rests, each with a raised seam and a contrasting whipping at its ends.
            float[] rearGrip = { -.135f,.022f, -.130f,.024f, -.112f,.0245f, -.068f,.022f,
                -.030f,.0215f, .012f,.023f, .027f,.023f, .032f,.0215f };
            m.Turn(origin,z,Leather,24,rearGrip);
            m.Wrap(-.132f,.029f,7,new Color32(168,93,50,255),rearGrip);
            foreach (float p in new[]{-.134f,-.127f,.026f,.032f})
                m.Band(origin,z,p,p<0?.0258f:.024f,.005f,Teal);
            float[] foreGrip = { .089f,.018f, .097f,.0215f, .142f,.0225f, .173f,.020f, .182f,.0185f };
            m.Turn(origin,z,Teal,24,foreGrip);
            m.Wrap(.093f,.177f,6,new Color32(56,158,144,255),foreGrip);
            foreach(float p in new[]{.090f,.181f,.193f}) m.Band(origin,z,p,p<.19f?.021f:.016f,.004f,Brass);
            m.Band(origin,z,.056f,.024f,.014f,Iron);
            m.Band(origin,z,.079f,.021f,.009f,Bronze);

            // Flared butt, crossed stitching and inlaid reel seat.
            m.Turn(origin,z,Bronze,24,-.181f,.014f,-.178f,.023f,-.171f,.027f,-.166f,.026f);
            m.Band(origin,z,-.173f,.0278f,.004f,Brass);
            m.Band(origin,z,-.147f,.0255f,.013f,Teal);
            m.Band(origin,z,-.14f,.0257f,.003f,Brass);
            m.Wrap(-.131f,.028f,-7,new Color32(143,78,41,255),rearGrip);
            m.Band(origin,z,.042f,.024f,.006f,Brass);
            m.Band(origin,z,.068f,.022f,.007f,Teal);
            m.Band(origin,z,.083f,.021f,.004f,Brass);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                var n=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                m.Band(z*.056f,n,.024f,.0035f,.003f,Brass,8);
            }

            // Split yoke leaves the rear grip clear and carries the reel underneath the shaft.
            m.Beam(new Vector3(0,-.012f,.063f),new Vector3(-.008f,-.057f,.128f),.009f,.014f,Iron);
            Vector3 buildHub = new Vector3(-Hub.x, Hub.y, Hub.z);
            m.Beam(new Vector3(-.008f,-.057f,.128f), buildHub-x*.032f,.009f,.012f,Iron);
            m.Beam(new Vector3(0,-.014f,.181f), buildHub-x*.032f,.007f,.010f,Bronze);
            m.Turn(buildHub,x,Iron,20,-.040f,.011f,-.033f,.017f,.032f,.017f,.041f,.011f);
            return m.Finish("Bound oak rod and open spool");
        }

        private static Mesh BuildCrank()
        {
            var m = new Builder();
            Vector3 x = Vector3.right;
            m.Turn(Vector3.zero,x,Leather,24,-.024f,.041f,-.021f,.043f,.020f,.043f,.024f,.041f);
            for(int i=0;i<12;i++) m.Band(Vector3.zero,x,-.021f+i*.0038f,.044f,.0036f,Flax,16);
            foreach(int side in new[]{-1,1})
            {
                Vector3 outward = side*x;
                Vector3 rim = outward*.027f;
                // Section sweeps back along the inside to form real open rings.
                m.Turn(rim,outward,Bronze,32,-.004f,.054f,-.004f,.059f,0,.062f,.005f,.060f,.005f,.054f,-.004f,.054f);
                m.Turn(rim,outward,Brass,32,.0044f,.056f,.0044f,.0585f,.006f,.058f,.006f,.056f,.0044f,.056f);
                m.Turn(rim,outward,Iron,24,-.008f,.015f, -.003f,.019f, .004f,.019f, .008f,.015f);
                // The winding remains visible between the two side plates.
                m.Turn(rim,outward,Iron,32,-.004f,.042f,-.002f,.047f,.000f,.046f);
                m.Band(rim,outward,.001f,.021f,.005f,Brass);
                m.Turn(rim,outward,Teal,32,.0002f,.037f,.0002f,.043f,.002f,.042f,.002f,.037f,.0002f,.037f);
                for(int i=0;i<5;i++)
                {
                    float a = i*2*Mathf.PI/5;
                    Vector3 ray = new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
                    Vector3 tangent = Vector3.Cross(x,ray);
                    var basePoint=rim+outward*.003f;
                    var elbow=basePoint+ray*.037f+tangent*.011f;
                    m.Beam(basePoint+ray*.013f,elbow,.0045f,.006f,Bronze);
                    m.Beam(elbow,basePoint+ray*.058f+tangent*.005f,.004f,.004f,Brass);
                    m.Band(elbow,outward,.004f,.0036f,.0035f,Brass,10);
                    m.Band(rim+ray*.058f,outward,.006f,.0024f,.002f,Iron,8);
                }
            }
            m.Turn(Vector3.zero,x,Iron,16,.028f,.017f,.036f,.020f,.043f,.016f,.046f,.010f);
            m.Beam(new Vector3(.040f,0,0),new Vector3(.049f,-.010f,.039f),.005f,.0085f,Bronze);
            m.Beam(new Vector3(.049f,-.010f,.039f),new Vector3(.055f,0,.072f),.005f,.007f,Brass);
            m.Turn(Vector3.zero,x,Brass,10,.045f,.011f,.051f,.011f,.053f,.009f);
            m.Band(Vector3.zero,x,.0535f,.0055f,.002f,Iron,8);
            var counter=new Vector3(.044f,0,-.032f);
            m.Beam(new Vector3(.041f,0,0),counter,.007f,.009f,Bronze);
            m.Turn(counter,x,Brass,16,-.007f,.009f,-.004f,.012f,.004f,.012f,.007f,.009f);
            m.Band(counter,x,.007f,.007f,.003f,Teal,12);
            var axle = Vector3.forward*.072f;
            m.Turn(axle,x,Iron,14,.048f,.009f,.054f,.013f,.064f,.010f,.109f,.008f);
            m.Turn(axle,x,Teal,26,.057f,.009f, .059f,.012f, .063f,.016f, .069f,.018f, .075f,.0175f, .081f,.0169f, .093f,.018f, .100f,.0185f, .104f,.017f, .107f,.013f, .110f,.008f);
            foreach(float p in new[]{.063f,.10f}) m.Band(axle,x,p,.019f,.004f,Brass,16);
            m.Band(axle,x,.081f,.0176f,.004f,Leather,18);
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

            internal void Band(Vector3 center, Vector3 axis, float t, float radius, float width, Color32 color, int sides = 16)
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
                Sweep(start, axis, u*halfWidth, v*halfDepth, color, 10,
                    -bevel,.55f, 0f,.88f, bevel,1f, length-bevel,1f, length,.88f, length+bevel,.55f);
            }

            internal void Wrap(float from, float to, int turns, Color32 color, float[] grip)
            {
                const int sides = 5;
                int first = vertices.Count;
                int steps = Math.Abs(turns) * 16;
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
            if (housing) UnityEngine.Object.Destroy(housing);
            if (crank) UnityEngine.Object.Destroy(crank);
            if (shaft) UnityEngine.Object.Destroy(shaft);
            housing = crank = shaft = null;
            foreach (var fitting in fittings) UnityEngine.Object.Destroy(fitting);
            fittings.Clear();
        }
    }
}
