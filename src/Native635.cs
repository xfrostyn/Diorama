using System.Text;
using System.Buffers.Binary;
using System.Security.Cryptography;
namespace Diorama;
public static class Native635{
    static int Read(byte[] b,int p)=>BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(p));
    static uint Sum(byte[] b){
        uint sum=0x12345678;
        for(int i=0;i<b.Length;i++)if(i<12||i>=16)sum=unchecked(sum+b[i]);
        return sum;
    }
    public static byte[] Bake(PakClip633 c){
        var raw=c.Unpack();
        if(!c.Edits.Keys.Values.Any(track=>track.Values.Any(key=>key!=Key634.Zero)))return raw;
        try{return new Motion633(raw){Edits=c.Edits}.Bake634();}
        catch(InvalidDataException e){throw new InvalidDataException(c+": "+e.Message);}
    }
    public static byte[] Pack(List<PakClip633> clips){
        var src=clips[0].Bytes;
        int n=Read(src,4);
        if(Read(src,0)!=0x1234567a||n<1||Read(src,8)!=src.Length||unchecked((uint)Read(src,12))!=Sum(src))throw new InvalidDataException("Unexpected PAK header or checksum. Original unchanged.");
        var rows=new List<(int header,byte[] name,byte[] data)>();
        int next=0;
        for(int i=0;i<n;i++){
            int h=24+28*i,p=Read(src,h),offset=Read(src,h+4),len=Read(src,h+8);
            byte[] name=src[p..Array.IndexOf(src,(byte)0,p)];
            byte[] payload=src.AsSpan(offset,len).ToArray();
            if(Encoding.ASCII.GetString(name).EndsWith(".an4",StringComparison.OrdinalIgnoreCase)){
                var clip=clips[next++];
                if(clip.Start!=offset||clip.Size!=len||!ReferenceEquals(clip.Bytes,src))throw new InvalidDataException("PAK order changed.");
                if(clip.Edits.Keys.Count>0){
                    var baked=Bake(clip);
                    if(!baked.SequenceEqual(clip.Unpack()))payload=baked;
                }
            }
            rows.Add((h,name,payload));
        }
        for(;next<clips.Count;next++){
            var clip=clips[next];
            if(clip.PathName.Any(ch=>ch>127||ch==0))throw new InvalidDataException("Invalid clip name.");
            rows.Add((rows.First(x=>Read(src,x.header+4)==clips[0].Start).header,Encoding.ASCII.GetBytes(clip.PathName),Bake(clip)));
        }
        using var m=new MemoryStream();
        using var w=new BinaryWriter(m);
        w.Write(src,0,24);
        foreach(var r in rows)w.Write(src,r.header,28);
        void Patch(int pos,int value){long end=m.Position;m.Position=pos;w.Write(value);m.Position=end;}
        Patch(4,rows.Count);
        for(int i=0;i<rows.Count;i++){
            Patch(24+i*28,checked((int)m.Position));w.Write(rows[i].name);w.Write((byte)0);
        }
        for(int i=0;i<rows.Count;i++){
            while(m.Position%4!=0)w.Write((byte)0);
            Patch(28+i*28,checked((int)m.Position));Patch(32+i*28,rows[i].data.Length);
            w.Write(rows[i].data);w.Write((ushort)0);
        }
        Patch(8,checked((int)m.Length));
        var result=m.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(12),Sum(result));
        return result;
    }
    public static byte[] Hash(string path)=>SHA256.HashData(File.ReadAllBytes(path));
    public static byte[] Write(string path,List<PakClip633> clips,PakClip633? selected,byte[]? expected){
        bool pak=path.EndsWith(".pak",StringComparison.OrdinalIgnoreCase);
        if(!pak&&!path.EndsWith(".an4",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a PAK or AN4.");
        byte[] bytes=pak?Pack(clips):Bake(selected??clips[0]);
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllBytes(tmp,bytes);
            if(pak){
                var check=PakClip633.Open(tmp);
                if(check.Count!=clips.Count)throw new IOException("PAK clip count changed.");
                for(int i=0;i<clips.Count;i++)
                    if(clips[i].PathName!=check[i].PathName||!check[i].Unpack().SequenceEqual(Bake(clips[i])))throw new IOException("PAK verification failed at "+i);
            }else _=new Motion633(File.ReadAllBytes(tmp));
            if(expected!=null){
                if(!File.Exists(path)||!Hash(path).SequenceEqual(expected))throw new IOException("File changed outside Diorama. Reopen it before saving.");
                if(!File.ReadAllBytes(path).SequenceEqual(bytes)){
                    Backups630.Keep(path);
                    File.Move(tmp,path,true);
                }
            }else File.Move(tmp,path,false);
            return SHA256.HashData(bytes);
        }finally{File.Delete(tmp);}
    }
}
