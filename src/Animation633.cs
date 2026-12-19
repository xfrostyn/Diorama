using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Diorama.Editor;
using OpenTK.Mathematics;
namespace Diorama;

public record PakClip633(string PathName,byte[] Bytes,int Start,int Size){
    public Track634 Edits=new();
    public static PakClip633 Standalone(string name,byte[] bytes){
        var clip=new PakClip633(name,bytes,0,bytes.Length);
        _=new Motion633(clip.Unpack());return clip;
    }
    public PakClip633 Duplicate634(string name)=>new(name,Bytes,Start,Size){Edits=Edits.Copy()};
    public override string ToString()=>PathName.Split('\\','/').Last().Replace("_dx11.an4","",StringComparison.OrdinalIgnoreCase).Replace(".an4","",StringComparison.OrdinalIgnoreCase);
    public static List<PakClip633> Open(string path){
        var b=File.ReadAllBytes(path);
        int I(int p)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(p));
        int n=I(4);
        if(I(0)!=0x1234567a||n<1||n>(b.Length-24)/28)throw new InvalidDataException("Choose a DX11 animation PAK.");
        var list=new List<PakClip633>();
        for(int i=0;i<n;i++){
            int h=24+i*28,p=I(h),start=I(h+4),size=I(h+8);
            var name=Encoding.ASCII.GetString(b,p,Array.IndexOf(b,(byte)0,p)-p);
            if(name.EndsWith(".an4",StringComparison.OrdinalIgnoreCase)&&size>0&&start>=0&&start<=b.Length-size)
                list.Add(new(name,b,start,size));
        }
        if(list.Count==0)throw new InvalidDataException("No AN4 clips found.");
        return list;
    }
    public byte[] Unpack(){
        var data=Bytes.AsSpan(Start,Size);
        if(!data.StartsWith("Deflate_v1.0"u8))return data.ToArray();
        int size=BinaryPrimitives.ReadInt32LittleEndian(data[32..]);
        if(size<1||size>64000000)throw new InvalidDataException("Invalid clip size.");
        byte[] raw=data[36..].ToArray();
        if((raw[0]&1)==1)raw[0]|=4;else RestoreBlocks(raw);
        using var stream=new DeflateStream(new MemoryStream(raw),CompressionMode.Decompress);
        byte[] decoded=new byte[size];stream.ReadExactly(decoded);
        if(stream.ReadByte()!=-1)throw new InvalidDataException("Wrong clip length.");
        return decoded;
    }
    // TT clears the high block-type bit, including at unaligned block boundaries.
    static void RestoreBlocks(byte[] b){
        int pos=0;
        int Read(int count){
            int v=0;
            for(int i=0;i<count;i++,pos++) v|=((b[pos>>3]>>(pos&7))&1)<<i;
            return v;
        }
        Func<int> Tree(int[] lengths){
            var dict=new Dictionary<int,int>();int code=1;
            for(int n=1;n<=15;n++){
                code*=2;
                for(int i=0;i<lengths.Length;i++)if(lengths[i]==n)dict.Add(code++,i);
            }
            return ()=>{
                int k=1;
                for(int i=0;i<15;i++){k=k*2+Read(1);if(dict.TryGetValue(k,out var s))return s;}
                throw new InvalidDataException("Invalid compressed block.");
            };
        }
        while(true){
            bool last=Read(1)!=0;
            if(Read(1)!=0)throw new InvalidDataException("Unsupported PAK block type.");
            b[pos>>3]|=(byte)(1<<(pos&7));Read(1);
            if(last)return;
            int nl=257+Read(5),nd=1+Read(5),nc=4+Read(4);
            int[] order=[16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15],cl=new int[19];
            for(int i=0;i<nc;i++)cl[order[i]]=Read(3);
            var symbol=Tree(cl);var lens=new List<int>();
            while(lens.Count<nl+nd){
                int s=symbol();
                if(s<16)lens.Add(s);
                else lens.AddRange(Enumerable.Repeat(s==16?lens[^1]:0,s==18?11+Read(7):3+Read(s-14)));
            }
            var lit=Tree(lens.Take(nl).ToArray());var distance=Tree(lens.Skip(nl).ToArray());
            while(true){
                int s=lit();if(s==256)break;if(s<256)continue;
                if(s>=265&&s<285)Read((s-261)/4);
                int d=distance();if(d>=4)Read(d/2-1);
            }
        }
    }
}

public partial class Motion633 {
    public readonly int Frames,Bones;
    readonly int sampleCount641;
    readonly Dictionary<int,float[]> keys=new();
    public Motion633(byte[] a){
        original=a;int h=a.AsSpan().IndexOf("ANID"u8),alt=a.AsSpan().IndexOf("ANIB"u8);
        if(h<0||alt>=0&&alt<h)h=alt;
        if(h<0)throw new InvalidDataException("Unsupported AN4 track.");
        int U(int p)=>BinaryPrimitives.ReadUInt16BigEndian(a.AsSpan(checked(h+p)));
        int I(int p)=>BinaryPrimitives.ReadInt32BigEndian(a.AsSpan(checked(h+p)));
        float F(int p)=>BitConverter.Int32BitsToSingle(I(p));
        Bones=U(4);Frames=I(20);int samples=U(6),stride=U(8),table=I(44),scale=I(36),data=I(48),offset=0;
        sampleCount641=samples;
        int width=U(12),blocks=(samples+3)/4;
        if(width is not (6 or 9)||Bones<1||Bones>256||Frames<1||Frames>65536||samples<1||samples>Frames||
           stride<1||table<0||scale<0||data<0||data+(long)stride*(blocks+1)>a.Length-h)
            throw new InvalidDataException("Unsupported AN4 body layout.");
        float min=F(28),step=F(32);
        for(int i=0;i<Bones*width;i++){
            int axis=i%width,joint=i/width;
            int id=axis<6?joint*6+axis:1536+joint*3+axis-6;
            int kind=U(table+2*i);
            if(kind!=6&&kind!=7){
                float fixedValue=kind switch{14=>0f,15=>1f,16=>-MathF.PI,>=17=>min+step*kind,
                    _=>throw new InvalidDataException($"Unknown AN4 channel type {kind}.")};
                if(!float.IsFinite(fixedValue))throw new InvalidDataException("Invalid constant.");
                constants[id]=fixedValue;
                continue;
            }
            bool wide=kind==7;
            if(offset+(wide?8:4)>stride||scale>data-8)throw new InvalidDataException("Invalid curve offset.");
            packed[id]=(h+scale,h+data+offset,stride,wide?16:8);
            float unit=F(scale),bias=F(scale+4);scale+=8;
            var values=new float[samples];
            for(int j=0;j<blocks;j++){
                int pos=data+offset+j*stride;
                int left=wide?U(pos):I(pos)&255;
                int right=wide?U(pos+stride):I(pos+stride)&255;
                // Four interpolation weights share two adjacent endpoints.
                for(int lane=0;lane<4 && j*4+lane<samples;lane++){
                    int weight=!wide?(I(pos)>>(8+6*lane))&63:
                        lane<3?U(pos+2+2*lane)&4095:
                        (U(pos+2)>>12)|((U(pos+4)>>12)<<4)|((U(pos+6)>>12)<<8);
                    float q=left+(right-left)*(weight/(wide?4095f:63f));
                    float value=bias+unit*q;
                    if(!float.IsFinite(value))throw new InvalidDataException("Invalid key.");
                    values[j*4+lane]=value;
                }
            }
            keys[id]=values;offset+=wide?8:4;
        }
        if(offset!=stride||keys.Count==0)throw new InvalidDataException("Unsupported packed keys.");
    }
    readonly Dictionary<int,float> constants=new();
    float Read(int channel,int frame,float fallback){
        if(!keys.TryGetValue(channel,out var k))return constants.GetValueOrDefault(channel,fallback);
        float u=(frame-1f)*(k.Length-1)/Math.Max(1,Frames-1);
        int p=(int)u;float t=u-p;int last=k.Length-1;
        return k[p]+(k[Math.Min(p+1,last)]-k[p])*t;
    }
    public Matrix4[] Pose(EditorScene scene,int frame){
        if(frame<1||frame>Frames)throw new ArgumentOutOfRangeException();
        var rig=scene.Rig639;
        var joints=rig.Loaded&&rig.Joints.Length==scene.AllJoints.Count?rig.Joints:scene.AllJoints.Cast<EditorJoint>().ToArray();
        if(joints.Length<Math.Min(Bones,27))throw new InvalidDataException("Choose a GHG with a matching skeleton.");
        var world=new Matrix4[joints.Length];var result=new Matrix4[world.Length];
        for(int i=0;i<joints.Length;i++){
            var j=joints[i];int parent=j.Original.ParentIndex;
            bool root=parent>=i||parent==255;
            Matrix4 local=root?j.WorldTransform:j.WorldTransform*joints[parent].WorldTransform.Inverted();
            Vector3 pos=local.ExtractTranslation();
            int c=i*6;
            var edit=Edits.At(i,frame,Frames);
            if(i<Bones){
                // AN4 is local to the parent and uses the opposite Z direction to GHG.
                pos=new(Read(c,frame,pos.X),Read(c+1,frame,pos.Y),-Read(c+2,frame,-pos.Z));
                // Interpolate orientations, not Euler components across a +/- pi seam.
                float sample=(frame-1f)*(sampleCount641-1)/Math.Max(1,Frames-1);
                int first=(int)sample,second=Math.Min(first+1,sampleCount641-1);
                float Axis(int id,int index)=>keys.TryGetValue(id,out var curve)?curve[index]:constants[id];
                Quaternion Rotation(int index){
                    var rotation=Matrix4.CreateRotationX(-Axis(c+3,index)+edit.Turn.X)
                                *Matrix4.CreateRotationY(-Axis(c+4,index)+edit.Turn.Y)
                                *Matrix4.CreateRotationZ(Axis(c+5,index)+edit.Turn.Z);
                    return rotation.ExtractRotation();
                }
                local=Matrix4.CreateFromQuaternion(Quaternion.Slerp(Rotation(first),Rotation(second),sample-first).Normalized());
                int sid=1536+i*3;
                var size=new Vector3(Read(sid,frame,1),Read(sid+1,frame,1),Read(sid+2,frame,1))*edit.Size;
                if(size!=Vector3.One)local=Matrix4.CreateScale(size)*local;
            }
            pos+=edit.Move;
            local.Row3=new(pos,1);
            world[i]=root?local:local*world[parent];
            result[i]=j.WorldTransform.Inverted()*world[i];
        }
        return result;
    }
}
