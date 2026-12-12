using System.Collections.Generic;
using UnityEngine;
namespace TownFishing
{
 // Local coordinates in fractions of length, nose at zero. All details are
 // baked once per prefab, including the markings on both flanks.
 internal sealed class FishingFishArt
 {
    static readonly List<Mesh> owned = new List<Mesh>();
    static Material skin;
    readonly List<Vector3> points=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> indices=new List<int>();
    readonly int kind, heat;
    static readonly int[,] paints={
        {0x233e39,0x91ac43,0xffdc73,0xfff0bc,0xcf4620,0xffad35,0x374c27},
        {0x652338,0xe46221,0xffb338,0xffe9a5,0x8f1834,0xff8a28,0x95372a},
        {0x222858,0x567cb3,0xa9e4f0,0xf3f5fc,0x584280,0xe49cc7,0x202351},
        {0x122f50,0x00868c,0x33dcca,0xdcfff2,0x114875,0x41f4da,0xffe460},
        {0x251e42,0x564677,0x8986ba,0xffdeb6,0x533679,0x57f1e1,0x83ffeb}
    };
    FishingFishArt(int k,int h){kind=k;heat=h;}
    static Color32 RGB(int c){return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);}
    Color C(int i){return RGB(paints[kind,i]);}
    int Add(Vector3 p,Color c){
        if(heat!=0){
            float l=c.r*.36f+c.g*.47f+c.b*.17f;
            if(-p.z>.30f && -p.z<.65f && Mathf.Abs(p.x)>.019f){
                float sear=Mathf.Clamp01((Mathf.Cos((p.z-p.y*.34f)*60f)-.32f)*1.7f);
                l*=1f-.43f*sear;
            }
            c=heat==1?Color.Lerp(RGB(0x421211),RGB(0xffae45),l):Color.Lerp(RGB(0x150f17),RGB(0x403339),l);
        }
        points.Add(p);colors.Add(c);return points.Count-1;
    }
    void Tri(int a,int b,int c,Vector3 normal){
        var n=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
        if(Vector3.Dot(n,normal)<0){int t=b;b=c;c=t;}
        indices.Add(a);indices.Add(b);indices.Add(c);
    }
    void Quad(int a,int b,int c,int d,Vector3 n){Tri(a,b,c,n);Tri(a,c,d,n);}
    // t, half width, half height, spine offset
    static readonly float[] ts={0,.037f,.095f,.165f,.255f,.38f,.5f,.63f,.705f,.765f,.836f};
    static readonly float[,] profiles={
      {.012f,.047f,.083f,.115f,.144f,.15f,.129f,.089f,.055f,.035f,.031f},
      {.018f,.059f,.096f,.128f,.161f,.171f,.155f,.096f,.052f,.038f,.034f},
      {.014f,.047f,.070f,.092f,.11f,.114f,.102f,.075f,.051f,.034f,.029f},
      {.006f,.025f,.046f,.062f,.083f,.09f,.075f,.044f,.028f,.018f,.017f},
      {.035f,.061f,.092f,.117f,.123f,.104f,.086f,.065f,.049f,.035f,.022f}
    };
    Vector3 Section(float t){
        int j=1;while(j<ts.Length-1&&t>ts[j])j++;
        float h=Mathf.Lerp(profiles[kind,j-1],profiles[kind,j],Mathf.InverseLerp(ts[j-1],ts[j],t));
        if(t>.79f) h*=Mathf.Lerp(1,.46f,(t-.79f)/.046f);
        float w=h*(kind==4?1.05f:kind==1?.53f:.67f);
        if(t>.78f)w*=Mathf.Lerp(1,.24f,(t-.78f)/.056f);
        float y=(kind==1?.018f:kind==3?.004f:.011f)*Mathf.Sin(t*6f);
        return new Vector3(w,h,y);
    }
    Vector3 At(float t,float v,int side,float lift=0){
        var r=Section(t);
        return new Vector3(side*(r.x*Mathf.Sqrt(Mathf.Max(0,1-v*v))+lift),r.z+r.y*v,-t);
    }
    Color Pigment(float t,float v){
        var c=v>.52f?Color.Lerp(C(1),C(0),(v-.52f)*2.1f):v>-.23f?Color.Lerp(C(2),C(1),(v+.23f)/.75f):Color.Lerp(C(2),C(3),(-v-.23f)*2);
        if(t<.21f)c=Color.Lerp(c,C(0),.25f);
        if(kind==0 && t>.26f && t<.74f && v>-.43f){
            float u=Mathf.Cos((t-.015f*v)*68);
            c=Color.Lerp(c,C(6),Mathf.Clamp01(u*2+.45f)*Mathf.Clamp01((v+.43f)*1.45f));
        }
        if(kind==2)c=Color.Lerp(c,C(5),Mathf.Clamp01(1-Mathf.Abs(v+.1f)*3)*.72f);
        if(kind==3&&t>.2f)c=Color.Lerp(c,C(6),Mathf.Clamp01(1-Mathf.Abs(v)*6));
        return c;
    }
    void Body(){
        const int sides=24;
        for(int i=0;i<=64;i++){
            float t=i*.836f/64;
            for(int j=0;j<sides;j++){
                float a=j*2*Mathf.PI/sides,v=Mathf.Sin(a);
                Add(At(t,v,Mathf.Cos(a)>0?1:-1),Pigment(t,v));
            }
            for(int j=0;j<sides;j++){
                int k=i*sides+j;
                if(i>0){
                    int l=j==0?k+sides-1:k-1;
                    var n=points[k-sides]+points[l-sides];n.z=0;
                    n.y-=2*Section(t).z;
                    Quad(k-sides,l-sides,l,k,n);
                }
            }
        }
        for(int j=1;j<sides-1;j++){
            Tri(0,j,j+1,Vector3.forward);
            int b=64*sides;Tri(b,b+j,b+j+1,Vector3.back);
        }
    }
    // Raised concentric rings with a domed centre.
    void Dot(Vector3 p,int s,float radius,Color rim,Color fill,float depth){
        int b=Add(p+Vector3.right*s*depth,fill);
        for(int i=0;i<12;i++){
            float a=i*Mathf.PI/6;
            var d=new Vector3(0,Mathf.Sin(a),Mathf.Cos(a))*radius;
            Add(p+d*.69f+Vector3.right*s*depth*.72f,fill);Add(p+d,rim);
        }
        for(int i=0;i<12;i++){
            int j=b+1+2*i,k=b+1+2*((i+1)%12);
            Tri(b,j,k,Vector3.right*s);Quad(j,j+1,k+1,k,Vector3.right*s);
        }
    }
    void Cord(Vector3 a,Vector3 b,float r,float end,Color c){
        var axis=(b-a).normalized;
        var x=Vector3.Cross(axis,Mathf.Abs(axis.x)>.9f?Vector3.up:Vector3.right).normalized;
        var y=Vector3.Cross(axis,x);
        int start=points.Count;
        for(int i=0;i<6;i++){
            var n=x*Mathf.Cos(i*Mathf.PI/3)+y*Mathf.Sin(i*Mathf.PI/3);
            Add(a+n*r,c);Add(b+n*end,c);
        }
        for(int i=0;i<6;i++){
            int j=start+i*2,k=start+(i+1)%6*2;
            Quad(j,j+1,k+1,k,points[j]-a);
        }
    }
    void Face(int s){
        var normal=Vector3.right*s;
        var eye=At(kind==4?.141f:.129f,.23f,s,.001f);
        float radius=kind==4?.032f:kind==3?.021f:.028f;
        // Continuous socket, iris and pupil so the eye stays seated at grazing angles.
        var iris=kind==4?C(6):(Color)RGB(0xffbb38);
        float[] radii={1.05f,1.20f,1.03f,.72f,.62f};
        float[] offsets={-.028f,.001f,.005f,.009f,.010f};
        Color[] tones={C(0),C(0),iris,iris,RGB(0x101728)};
        int origin=points.Count;
        for(int ring=0;ring<radii.Length;ring++){
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8;
                Add(eye+normal*offsets[ring]+new Vector3(0,Mathf.Sin(a),Mathf.Cos(a))*radius*radii[ring],tones[ring]);
            }
            if(ring==0)continue;
            for(int i=0;i<16;i++){
                int j=origin+ring*16+i,k=origin+ring*16+(i+1)%16;
                var n=points[j]-eye;n.x=0;
                Quad(j-16,k-16,k,j,ring==1?n:normal);
            }
        }
        int center=Add(eye+normal*.013f,RGB(0x101728));
        for(int i=0;i<16;i++)Tri(center,center-16+i,center-16+(i+1)%16,normal);
        Dot(eye+normal*.0125f+new Vector3(0,.006f,.005f),s,.005f,Color.white,Color.white,.001f);
        for(int i=0;i<12;i++){
            float a=i/12f,b=(i+1)/12f;
            Cord(Gill(s,a),Gill(s,b),.0036f,.0036f,C(0));
            Cord(Gill(s,a)+Vector3.forward*.009f,Gill(s,b)+Vector3.forward*.009f,.004f,.004f,C(2));
        }
        Cord(At(0,-.1f,s,.001f),At(.037f,-.32f,s,.001f),.004f,.0035f,C(0));
        Cord(At(.037f,-.32f,s,.001f),At(.084f,-.26f,s,.001f),.0035f,.001f,C(0));
        if(kind==4){
            var p=At(.042f,-.33f,s);
            for(int i=1;i<=10;i++){
                float a=i*.1f;
                var q=new Vector3(s*(.055f+.103f*a),-.015f-.10f*Mathf.Sin(2.15f*a),-.042f-.23f*a*a);
                Cord(p,q,.006f-.003f*a,.0057f-.003f*a,Color.Lerp(C(1),C(6),a));p=q;
            }
            Dot(p,s,.008f,C(5),C(6),.004f);
        }
    }
    Vector3 Gill(int s,float f){return At(.206f+.043f*Mathf.Sin(f*Mathf.PI),.69f-1.45f*f,s,.002f);}
    // A fan of tapered rays with a contrasting hem and a folded membrane.
    void Fan(Vector3 a,Vector3 b,Vector3[] tips,Color baseColor,Color edge){
        for(int s=-1;s<=1;s+=2){
            int start=points.Count;
            for(int i=0;i<tips.Length;i++){
                float f=i/(float)(tips.Length-1);
                var root=Vector3.Lerp(a,b,f);
                var tip=tips[i];
                var n=Vector3.right*s;
                var mid=Color.Lerp(baseColor,edge,i%2==0?.54f:.20f);
                int k=Add(root+n*.007f,baseColor);
                Add(Vector3.Lerp(root,tip,.83f)+n*(i%2==0?.0038f:.001f),mid);
                Add(tip,edge);
                if(k>start){
                    Quad(k-3,k-2,k+1,k,n);
                    Quad(k-2,k-1,k+2,k+1,n);
                }
            }
        }
        // Close the leading and trailing edges of each folded fin.
        int span=tips.Length*3;
        for(int edgeIndex=0;edgeIndex<2;edgeIndex++){
            int j=points.Count-2*span+(edgeIndex==0?0:span-3);
            var outward=points[j+1]-points[j+(edgeIndex==0?4:-2)];
            Quad(j,j+1,j+span+1,j+span,outward);
            Tri(j+1,j+2,j+span+1,outward);
        }
    }
    void Fins(){
        var tail=new Vector3[17];
        for(int i=0;i<17;i++){
            float u=i/8f-1,h=Mathf.Abs(u);
            float z=kind==1?.995f-.073f*h*h:kind==4?.99f-.108f*h*h:kind==3?.846f+.154f*Mathf.Pow(h,.88f):.902f+.098f*h;
            float y=u*(kind==3?.161f:kind==4?.088f:.127f);
            tail[i]=new Vector3(0,y,-z+(i%2)*.008f);
        }
        Fan(new Vector3(0,-.023f,-.746f),new Vector3(0,.023f,-.746f),tail,C(4),C(5));
        int count=kind==0?19:13;
        var top=new Vector3[count];
        for(int i=0;i<count;i++){
            float u=i/(float)(count-1);
            float t=.272f+u*.426f;
            float height;
            switch(kind){
              case 0: height=.105f+.135f*Mathf.Sin(.5f+u*2.9f)-(i%2)*.03f;break;
              case 1: height=.118f+.118f*Mathf.Sin(.53f+u*2.54f);break;
              case 2: t=.375f+u*.205f;height=.102f+.092f*Mathf.Sin(.16f+u*2.88f);break;
              case 3: t=.38f+.311f*u;height=.093f+.105f*Mathf.Sin(u*2.3f)-.144f*Mathf.Pow(u,6);break;
              default:height=.08f+.086f*Mathf.Sin(.51f+u*2.6f)-(i%2)*.024f;break;
            }
            top[i]=new Vector3(0,height,-t);
        }
        Fan(new Vector3(0,.05f,-.233f),new Vector3(0,.023f,-.65f),top,C(4),C(5));
        if(kind==2)Fan(new Vector3(0,.026f,-.62f),new Vector3(0,.02f,-.735f),
          new[]{new Vector3(0,.073f,-.65f),new Vector3(0,.092f,-.70f),new Vector3(0,.06f,-.722f)},C(4),C(5));
        for(int s=-1;s<=1;s+=2){
            var wing=new Vector3[9];
            for(int i=0;i<9;i++){
                float u=i/8f;
                wing[i]=new Vector3(s*(.125f+.021f*Mathf.Sin(u*3)), -.046f-u*.101f,-.32f-(kind==3?.34f:.175f)*Mathf.Sin(.39f+u*1.48f));
            }
            Fan(At(.258f,-.09f,s,-.013f),At(.29f,-.52f,s,-.01f),wing,C(4),C(5));
        }
        var lower=new Vector3[9];
        for(int i=0;i<9;i++)lower[i]=new Vector3(0,-.105f-.05f*Mathf.Sin(i*.41f),-.48f-.027f*i);
        Fan(new Vector3(0,-.04f,-.44f),new Vector3(0,-.02f,-.63f),lower,C(4),C(5));
    }
    void Marks(int s){
        for(int row=0;row<3;row++)
        for(int j=0;j<9;j++){
            float t=.285f+j*.048f+row*.013f;
            float v=.06f+row*.24f+.055f*Mathf.Sin(j*3.6f+row);
            float r=.0065f+.003f*Mathf.Sin(j*4+row);
            if(kind==2||kind==4){
                if(kind==4 && (row+j)%2==1)continue;
                Dot(At(t,v,s,.0017f),s,r,kind==2?C(3):C(0),C(6),.0015f);
            } else {
                if(kind==3) v+=.22f;
                var p=At(t,v,s,.0016f);
                var k=Add(p+Vector3.up*r,C(2));
                Add(p+Vector3.forward*.013f,C(1));Add(p-Vector3.up*r,C(2));Add(p-Vector3.forward*.013f,C(3));
                Quad(k,k+1,k+2,k+3,Vector3.right*s);
            }
        }
    }
    Mesh Build(Bounds bounds,string name){
        Body();Fins();
        foreach(int side in new[]{-1,1}){Face(side);Marks(side);}
        var ext=new Bounds(points[0],Vector3.zero);
        foreach(var p in points)ext.Encapsulate(p);
        var size=bounds.size;
        var scale=new Vector3(size.x/ext.size.x,size.y/ext.size.y,size.z/ext.size.z);
        for(int i=0;i<points.Count;i++)points[i]=Vector3.Scale(points[i]-ext.center,scale)+bounds.center;
        var m=new Mesh{name=name};
        m.SetVertices(points);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateNormals();
        owned.Add(m);
        return m;
    }
    internal static void Attach(GameObject root,GameObject template,int species,int stage,Bounds bounds){
        if(skin==null)skin=FishingSashimiVisual.CreateMaterial(template);
        var obj=new GameObject("Art");
        obj.transform.SetParent(root.transform,false);
        obj.AddComponent<MeshFilter>().sharedMesh=new FishingFishArt(species,stage).Build(bounds,root.name);
        obj.AddComponent<MeshRenderer>().sharedMaterial=skin;
    }
    internal static void Dispose(){
        foreach(var m in owned)Object.Destroy(m);
        owned.Clear();
        if(skin!=null)Object.Destroy(skin);
        skin=null;
    }
 }
}





