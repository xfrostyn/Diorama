using System.Text.Json;
using System.Buffers.Binary;
using OpenTK.Mathematics;
namespace Diorama;
public record Key634(Vector3 Move,Vector3 Turn,Vector3 Size){
    public static readonly Key634 Zero=new(Vector3.Zero,Vector3.Zero,Vector3.One);
    public static Key634 Blend(Key634 a,Key634 b,float t)=>new(Vector3.Lerp(a.Move,b.Move,t),Vector3.Lerp(a.Turn,b.Turn,t),Vector3.Lerp(a.Size,b.Size,t));
    public float[] Values()=>[Move.X,Move.Y,Move.Z,Turn.X,Turn.Y,Turn.Z,Size.X,Size.Y,Size.Z];
}
public class Track634{
    public readonly Dictionary<int,SortedDictionary<int,Key634>> Keys=new();
    public SortedDictionary<int,Key634> Joint(int j){
        if(!Keys.TryGetValue(j,out var k))Keys[j]=k=new();
        return k;
    }
    public Key634 At(int j,int f,int length){
        if(!Keys.TryGetValue(j,out var k)||k.Count==0)return Key634.Zero;
        if(k.TryGetValue(f,out var exact))return exact;
        int lo=1,hi=length;var a=Key634.Zero;var b=a;
        foreach(var pair in k){
            if(pair.Key<f){lo=pair.Key;a=pair.Value;}
            else {hi=pair.Key;b=pair.Value;break;}
        }
        return hi<=lo?a:Key634.Blend(a,b,(float)(f-lo)/(hi-lo));
    }
    public Track634 Copy(){
        var r=new Track634();foreach(var (j,k) in Keys)r.Keys[j]=new(k);return r;
    }
}
public static class Project634{
    public record Entry(string Name,byte[] Data,Dictionary<int,Dictionary<int,float[]>> Tracks);
    public record FileData(int Version,Entry[] Animations);
    public static void Save(string file,List<PakClip633> clips){
        if(!file.EndsWith(".danim",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a .danim project filename.");
        var entries=clips.Select(c=>new Entry(c.PathName,c.Unpack(),c.Edits.Keys.ToDictionary(p=>p.Key,p=>p.Value.ToDictionary(k=>k.Key,k=>k.Value.Values())))).ToArray();
        string tmp=file+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllBytes(tmp,JsonSerializer.SerializeToUtf8Bytes(new FileData(1,entries)));
            var check=Open(tmp);
            if(check.Count!=clips.Count)throw new IOException("Project check failed.");
            File.Move(tmp,file,true);
        }finally{File.Delete(tmp);}
    }
    public static List<PakClip633> Open(string file){
        var project=JsonSerializer.Deserialize<FileData>(File.ReadAllBytes(file));
        if(project?.Version!=1||project.Animations.Length==0)throw new InvalidDataException("Invalid animation project.");
        var result=new List<PakClip633>();
        foreach(var e in project.Animations){
            var clip=new PakClip633(e.Name,e.Data,0,e.Data.Length);
            var motion=new Motion633(e.Data);
            foreach(var (joint,keys) in e.Tracks)foreach(var (frame,v) in keys){
                if(joint<0||joint>=motion.Bones||frame<1||frame>motion.Frames||v.Length!=9||!v.All(float.IsFinite)||v.Skip(6).Any(n=>n<.001f))throw new InvalidDataException("Invalid transform.");
                clip.Edits.Joint(joint)[frame]=new(new(v[0],v[1],v[2]),new(v[3],v[4],v[5]),new(v[6],v[7],v[8]));
            }
            result.Add(clip);
        }
        return result;
    }
}
public partial class Motion633{
    readonly Dictionary<int,(int Scale,int Data,int Stride,int Bits)> packed=new();
    readonly byte[] original;
    public Track634 Edits=new();
    // Only change existing body curves. Never rebase offsets or alter face / lower LOD blocks.
    public byte[] Bake634(){
        var bytes=original.ToArray();
        foreach(var (j,track) in Edits.Keys){
            if(track.Values.Any(v=>v.Size!=Vector3.One))throw new InvalidDataException("Scale needs Export to DANIM. This AN4 body has no scale channels.");
            for(int axis=0;axis<6;axis++){
                if(!track.Values.Any(v=>v.Values()[axis]!=0))continue;
                int id=j*6+axis;
                if(!packed.TryGetValue(id,out var p)||(axis<3&&j>1))throw new InvalidDataException($"Joint {j} has no writable {("XYZXYZ"[axis])} {(axis<3?"move":"rotation")} curve. Use Export to DANIM.");
                float direction=axis is 2 or 3 or 4?-1:1;
                var src=keys[id];
                var values=src.ToArray();var assigned=new HashSet<int>();
                for(int i=0;i<src.Length;i++){
                    int f=1+(int)Math.Round(i*(Frames-1d)/Math.Max(1,src.Length-1));
                    values[i]+=direction*Edits.At(j,f,Frames).Values()[axis];
                }
                foreach(var (frame,key) in track){
                    int i=(int)Math.Round((frame-1d)*(src.Length-1)/Math.Max(1,Frames-1));
                    if(!assigned.Add(i))throw new InvalidDataException("Two keys use the same packed sample. Space them farther apart or export to DANIM.");
                    values[i]=src[i]+direction*key.Values()[axis];
                }
                float lo=values.Min(),step=Math.Max(1e-12f,(values.Max()-lo)/((1<<p.Bits)-1));
                BinaryPrimitives.WriteSingleBigEndian(bytes.AsSpan(p.Scale),step);
                BinaryPrimitives.WriteSingleBigEndian(bytes.AsSpan(p.Scale+4),lo);
                int blocks=(values.Length+3)/4;
                var ends=new int[blocks+1];
                // Bound each neighbouring pair of blocks with alternating minima and maxima.
                for(int block=0;block<=blocks;block++){
                    var range=values[Math.Max(0,4*block-4)..Math.Min(values.Length,4*block+4)];
                    bool low=(block&1)==0;
                    double q=((low?range.Min():range.Max())-lo)/step;
                    int v=ends[block]=Math.Clamp((int)(low?Math.Floor(q):Math.Ceiling(q)),0,(1<<p.Bits)-1);
                    int pos=p.Data+block*p.Stride;
                    if(p.Bits==8)bytes[pos+3]=(byte)v;
                    else BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(pos),(ushort)v);
                }
                for(int block=0;block<blocks;block++){
                    int pos=p.Data+block*p.Stride;
                    int Weight(int lane){
                        float q=(values[Math.Min(values.Length-1,block*4+lane)]-lo)/step;
                        int diff=ends[block+1]-ends[block];
                        if(diff==0)return 0;
                        int max=p.Bits==8?63:4095;
                        return Math.Clamp((int)MathF.Round((q-ends[block])*max/diff),0,max);
                    }
                    if(p.Bits==8){
                        int word=ends[block];
                        for(int k=0;k<4;k++)word|=Weight(k)<<(8+6*k);
                        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(pos),word);
                    }else for(int k=0;k<3;k++)
                        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(pos+2+2*k),(ushort)(Weight(k)|(((Weight(3)>>(4*k))&15)<<12)));
                }
            }
        }
        _=new Motion633(bytes);return bytes;
    }
}
