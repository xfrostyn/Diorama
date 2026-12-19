using Diorama.Editor;
using Flux.Models;
using Flux.Models.StreamContainers;
using OpenTK.Mathematics;

namespace Diorama;

public sealed record Slot639(int Id,string Name,string Animation,int Joint){
    public override string ToString()=>Name+(Joint<0?" (unbound)":"");
}

public sealed class Skeleton639 {
    public string? FileName;
    public string Model="";
    public string? Warning;
    public List<Slot639> Slots=new();
    public bool Loaded=>FileName!=null;
    public EditorJoint[] Joints=[];
    public string[] Names=[];
    public int Hips=1;
    static string Stem(string path){
        string s=Path.GetFileName(path.Replace('\\','/'));
        if(s.EndsWith(".ghg",StringComparison.OrdinalIgnoreCase))s=s[..^4];
        s=System.Text.RegularExpressions.Regex.Replace(s,@"\s*\(\d+\)$","");
        foreach(string suffix in new[]{"_DX11","_NXG","_DX9","_PC"})
            if(s.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))return s[..^suffix.Length];
        return s;
    }
    public static Skeleton639 Select640(string file,EditorScene scene){
        if(!file.EndsWith(".CPD",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Choose a .CPD file.");
        return Read(file,Stem(scene.OriginalScene?.Path??scene.Name),scene);
    }
    static Skeleton639 Read(string file,string stem,EditorScene scene){
        if(new FileInfo(file).Length is <32 or >16777216)throw new InvalidDataException("Invalid CPD size.");
        using(var r=new BinaryReader(File.OpenRead(file))){
            if(r.ReadInt32()!=23||r.ReadInt32()!=11||!r.ReadBytes(11).AsSpan().SequenceEqual("StreamInfo\0"u8))
                throw new InvalidDataException("Invalid CPD header.");
        }
        var data=StreamContainer.Parse(file);
        var root=data.Stream.Objects.First(x=>x.Definition.Name=="Character Skeleton").Containers.Single();
        string Value(MemberObject o,string name)=>o.Fields.OfType<PrimitiveField>().FirstOrDefault(p=>p.Name==name)?.Value?.ToString()??"";
        string model=Value(root,"Model File");
        if(!Stem(model).Equals(stem,StringComparison.OrdinalIgnoreCase)){
            model=Value(root,"Krawly Model File");
            if(!Stem(model).Equals(stem,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Model name does not match GHG.");
        }
        var rig=new Skeleton639{Model=model,FileName=Path.GetFileName(file),Joints=scene.AllJoints.Cast<EditorJoint>().ToArray()};
        var names=scene.OriginalScene?.NameTable?.Names;
        string Resolve(string? name,uint index)=>!string.IsNullOrWhiteSpace(name)?name:
            names?.Buffer!=null&&index<names.Buffer.Length?names.GetString((int)index):"";
        rig.Names=rig.Joints.Select(j=>Resolve(j.Name,j.Original.NameIndex)).ToArray();
        int Joint(string name)=>Array.FindIndex(rig.Names,n=>name.Length>0&&n.Equals(name,StringComparison.OrdinalIgnoreCase));
        int hips=Joint("Hips");
        if(hips>=0)rig.Hips=hips;
        int Bind(string name){
            var i=Joint(name);
            if(i>=0)return i;
            foreach(var p in scene.PoIs.OfType<EditorPointOfInterest>())
                if(Resolve(p.Name,p.Original.NameIndex).Equals(name+"_Locator",StringComparison.OrdinalIgnoreCase)&&p.Parent!=null)
                    return Array.IndexOf(rig.Joints,p.Parent);
            return -1;
        }
        // Attachment IDs belong to the CPD. They are not joint or AN4 channel numbers.
        foreach(var list in root.Components??[])if(list?.Definition?.Name=="Character Attachment Slot")
            foreach(var slot in list.Containers){
                string name=Value(slot,"Slot Name"),anim=Value(slot,"Animation Name");
                int j=Bind(name);
                if(j<0&&anim.Length>0)j=Bind(anim);
                if(j<0&&name=="Face")j=Joint("Head");
                if(j<0&&name=="Hair")j=Joint("Hat");
                rig.Slots.Add(new(int.Parse(Value(slot,"Attachment Id")),name,anim,j));
            }
        if(int.TryParse(Value(root,"No. Attachment Slots"),out var count)&&count!=rig.Slots.Count)
            throw new InvalidDataException("Incomplete CPD attachment list.");
        return rig;
    }
    public Vector3? Position(Slot639 slot,Matrix4[] pose){
        int j=slot.Joint;
        if((uint)j>=Joints.Length||j>=pose.Length)return null;
        return (Joints[j].WorldTransform*pose[j]).ExtractTranslation();
    }
}
