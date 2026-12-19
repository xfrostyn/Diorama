using Diorama.Core.Filetypes.GSC;
using Diorama.Core.Filetypes.GSC.Components;
using Diorama.Editor;
using Diorama.Core.Filetypes.TEXTURES;
using System.Runtime.CompilerServices;
using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL4;
using Diorama.Rendering.Shaders;
namespace Diorama.Rendering;

public partial class Builder625 {
    public record Mark(Vector3 Pos,float Angle,Vector3[] Model,bool Selected){public Vector3 Scale627 {get;init;}=Vector3.One;
        public Vector3 Rotation627 {get;init;}=new(0,Angle,0);
        public Matrix4 Local627=>Matrix4.CreateScale(Scale627)*Matrix4.CreateRotationX(Rotation627.X)*Matrix4.CreateRotationZ(Rotation627.Z)*Matrix4.CreateRotationY(Rotation627.Y);
        public Vector3 Fallback {get;init;}=new(1,.68f,.13f);}
    public volatile Mark[] Marks=[];
    public volatile Mark? Ghost;
    public Matrix4 Scene=Matrix4.CreateScale(1,1,-1);
    public volatile bool Show=false;
    public static Vector3[] Triangles(NuRenderMesh mesh,Matrix4 matrix){
        if(mesh.VerticesCount>4000000||mesh.IndicesCount>12000000)throw new InvalidDataException("Mesh too large");
        var vs=VertexList.CreateVerticesArray((int)mesh.VerticesCount);
        foreach(var b in mesh.VertexBuffers)if(b.Definitions.Any(d=>d.Variable==VertexDefinitionVariableEnum.position))b.FillBytes630(ref vs,mesh.ByteStart630(b));
        var pts=new Vector3[vs.Length];
        for(int j=0;j<vs.Length;j++){
            var p=vs[j].Position;pts[j]=Vector3.TransformPosition(new(p.X,p.Y,p.Z),matrix);
        }
        var result=new Vector3[mesh.IndicesCount];
        for(int i=0;i<result.Length;i++)result[i]=pts[mesh.Indices[mesh.IndicesBase+i]];
        return result;
    }
    // Keep Builder geometry separate from the live level, undo history and DNO export.
    record Batch626(int First,int Count,NuTexture? Image);
    record Skin626(Vector2[] UV,List<Batch626> Batches);
    static readonly ConditionalWeakTable<Vector3[],Skin626> skins=new();
    static readonly ConditionalWeakTable<GScene,NuTexture[]> sheets=new();
    static NuTexture[] Read626(string source){
        try{var path=Resources611.Side(source,".NXG_TEXTURES");if(File.Exists(path))return NxgTextures.Read(path).TextureSet.Textures;}
        catch(Exception e){Console.WriteLine("Builder textures: "+e.Message);}
        return [];
    }
    public static int Textured626(Vector3[] m)=>skins.TryGetValue(m,out var s)?s.Batches.Count(b=>b.Image!=null):0;
    public static Vector3[] Model(GScene g,Tool625 t){
        var d=g.DisplayScene;
        var uv=new List<Vector2>();var batches=new List<Batch626>();
        var names=t.Links.Append(t.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var pts=new List<Vector3>();var colors=new List<Vector3>();
        foreach(var s in d.SpecialObjects){
            var key=s.Name??g.NameTable.Names.GetString((int)s.NameIndex);
            if(!names.Contains(key)||(uint)s.InstanceIndex>=d.SceneInstances.Count)continue;
            int ci=d.SceneInstances[s.InstanceIndex].ClipObjectIndex;
            if((uint)ci>=d.ClipObjects.Count)continue;
            foreach(var el in d.ClipObjects[ci].Elements){
                int mesh=el.MeshIndex,matrix=el.TransformIndex;
                if(d.DisplayItems!=null){
                    int j=el.OldGeometryIndex;
                    mesh=(int)d.DisplayItems[j].Index;
                    while(j>=0&&d.DisplayItems[j].Command!=DisplayCommand.Matrix)j--;
                    matrix=j>=0?(int)d.DisplayItems[j].Index:-1;
                }
                var mat=matrix<0||d.TransformMtxs[matrix].IsZero()?Matrix4.Identity:d.TransformMtxs[matrix].AsMatrix();
                var native=g.MeshSceneBlock.Meshes[mesh];
                var triangles=Triangles(native,mat);
                pts.AddRange(triangles);
                int mi=d.DisplayItems==null?el.MaterialIndex:el.OldMaterialIndex;
                var materials=g.MaterialBlock?.Materials;
                var material=materials!=null&&(uint)mi<materials.Length?materials[mi]:null;
                NuTexture? image=null;
                int start=uv.Count;
                try{
                    if(material!=null&&material.Diffuse0Index>=0){
                        int idx=material.Diffuse0Index;
                        var sheet=sheets.GetValue(g,_=>Read626(t.Source));
                        if(idx<sheet.Length&&sheet[idx]!=null){
                            var tex=Shared626.Match(g,idx,sheet[idx]);
                            if(tex?.Data?.Length>0&&!tex.IsCubemap){
                                var vs=VertexList.CreateVerticesArray((int)native.VerticesCount);
                                foreach(var vb in native.VertexBuffers)vb.FillBytes630(ref vs,native.ByteStart630(vb));
                                int set=Math.Clamp((int)material.uvBlocks[0].UVSet,0,3);
                                for(int k=0;k<triangles.Length;k++){
                                    var v=vs[native.Indices[native.IndicesBase+k]];
                                    var pair=set>=2?v.UVSet23:v.UVSet01;
                                    uv.Add(set%2==0?new Vector2(pair.X,pair.Y):new Vector2(pair.Z,pair.W));
                                }
                                image=tex;
                            }
                        }
                    }
                }catch(Exception ex){Console.WriteLine("UV: "+ex.Message);}
                while(uv.Count<pts.Count)uv.Add(Vector2.Zero);
                batches.Add(new(start,triangles.Length,image));
                var color=material?.Colour1??-1;
                var baseColor=new Vector3(color&255,(color>>8)&255,(color>>16)&255)/255f;
                var stream=native.VertexBuffers.FirstOrDefault(v=>v.Definitions.Any(a=>a.Variable==VertexDefinitionVariableEnum.colorSet0));
                var attr=stream?.Definitions.First(a=>a.Variable==VertexDefinitionVariableEnum.colorSet0);
                var fallback=Palette(key);
                for(int j=0;j<triangles.Length;j++){
                    var rgb=baseColor;
                    if(stream!=null && attr?.Type is VertexDefinitionStorageEnum.color4char or VertexDefinitionStorageEnum.vec4mini){
                        long offset=(long)native.ByteStart630(stream)+native.Indices[native.IndicesBase+j]*stream.Stride+attr.Offset;
                        var bytes=stream.VerticesDump;
                        if(offset>=0&&offset+3<bytes.Length)rgb*=new Vector3(bytes[offset+2],bytes[offset+1],bytes[offset])/255f;
                    }else if(color==-1&&image==null)rgb=fallback;
                    colors.Add(rgb);
                }
                if(pts.Count>450000)return [];
            }
        }
        if(pts.Count==0)return [];
        var lo=pts.Aggregate(Vector3.ComponentMin);var hi=pts.Aggregate(Vector3.ComponentMax);
        var origin=new Vector3((lo.X+hi.X)/2,lo.Y,(lo.Z+hi.Z)/2);
        var data=pts.Select(p=>p-origin).ToArray();
        Colours.Add(data,colors.ToArray());if(batches.Any(b=>b.Image!=null))skins.Add(data,new(uv.ToArray(),batches));
        return data;
    }
    public sealed class DragSurface {
        readonly List<(Vector3 min,Vector3 max,Vector3[] tris)> chunks=new();
        public DragSurface(EditorScene? level){
            if(level==null)return;
            foreach(var o in level.Objects.OfType<EditorSceneObject>().Where(x=>x.IsActive))
            foreach(var geo in Copy66.Parts(o).Where(g=>g.IsVisible)){
                try{
                    var a=Triangles(geo.Mesh.OriginalMesh,geo.Transform);
                    if(a.Length>=3)chunks.Add((a.Aggregate(Vector3.ComponentMin),a.Aggregate(Vector3.ComponentMax),a));
                }catch(Exception ex){Console.WriteLine("Skipped drag surface: "+ex.Message);}
            }
        }
        public Vector3? Point(Camera camera,Matrix4 scene,float x,float y){
            var inv=(scene*camera.GetViewMatrix()*camera.Projection).Inverted();
            Vector3 Map(float z){var p=new Vector4(x,y,z,1)*inv;return p.Xyz/p.W;}
            var start=Map(-1);var dir=(Map(1)-start).Normalized();
            return Ray(start,dir);
        }
        public Vector3? Ray(Vector3 start,Vector3 dir){
            float best=float.PositiveInfinity;
            foreach(var (min,max,a) in chunks){
                float near=0,far=best;
                for(int k=0;k<3;k++){
                    if(Math.Abs(dir[k])<1e-8f){if(start[k]<min[k]||start[k]>max[k])far=-1;continue;}
                    float left=(min[k]-start[k])/dir[k],right=(max[k]-start[k])/dir[k];
                    near=Math.Max(near,Math.Min(left,right));far=Math.Min(far,Math.Max(left,right));
                }
                if(far<near)continue;
                for(int i=0;i+2<a.Length;i+=3){
                    var e=a[i+1]-a[i];var f=a[i+2]-a[i];var h=Vector3.Cross(dir,f);
                    float det=Vector3.Dot(e,h);if(Math.Abs(det)<1e-10f)continue;
                    var s=start-a[i];float u=Vector3.Dot(s,h)/det;if(u<0||u>1)continue;
                    var q=Vector3.Cross(s,e);float v=Vector3.Dot(dir,q)/det;if(v<0||u+v>1)continue;
                    float t=Vector3.Dot(f,q)/det;if(t>0&&t<best)best=t;
                }
            }
            if(!float.IsFinite(best)){
                if(chunks.Count!=0)return null;
                best=Math.Abs(dir.Y)>.0001f?-start.Y/dir.Y:0;
                if(best<=.1f||best>1000)best=3;
            }
            var hit=start+best*dir;
            return float.IsFinite(hit.LengthSquared)?hit:null;
        }
    }
}
public partial class SceneController {
    public Builder625 Builder=new();
    public EditorScene? Level625=>Current618;
}
