using System.Globalization;
using Flux.Models;
using Flux.Models.StreamContainers;
namespace Diorama;
public sealed class Field633(PrimitiveField source,string group){
    public string Name=>source.Name;
    public string Value=>Convert.ToString(source.Value,CultureInfo.InvariantCulture)??"";
    public string Group=>group;
    public override string ToString()=>Name+"   ·   "+Value;
    public void Change(string text){
        if(text.Any(c=>c>127||c==0))throw new FormatException("Use ASCII game names.");
        var v=Convert.ChangeType(text,source.Value.GetType(),CultureInfo.InvariantCulture);
        if(v is float f&&!float.IsFinite(f))throw new FormatException("Enter a finite number.");
        source.Value=v;
    }
}
public sealed class Flux633{
    readonly StreamContainer doc;
    readonly byte[] original;
    readonly int header,generated;
    public string PathName;
    public readonly List<Field633> Fields=new();
    public bool Dirty;
    ObjectList? Entries=>doc.Stream.Objects.SelectMany(o=>o.Containers).SelectMany(m=>m.Components??[])
        .FirstOrDefault(l=>l?.Definition?.Name=="Character Anim Entry");
    public bool HasTemplate=>Entries?.Containers.Length>0;
    public Flux633 WithTemplate(string path){
        var model=new Flux633(path);
        if(!model.HasTemplate||model.doc.Stream.WriteVersion!=doc.Stream.WriteVersion)
            throw new InvalidDataException("Choose a matching AS with an existing animation.");
        var rows=model.Entries!;
        rows.Containers=[rows.Containers[0]];
        var root=model.doc.Stream.Objects[0].Containers[0];
        foreach(var field in Fields.Where(f=>f.Group=="Set")){
            if(root.Get(field.Name) is not PrimitiveField p)throw new InvalidDataException("AS set layouts differ.");
            new Field633(p,"Set").Change(field.Value);
        }
        model.PathName=PathName;model.Reindex();return model;
    }
    void Reindex(){
        Fields.Clear();
        foreach(var l in doc.Stream.Objects)foreach(var m in l.Containers)Collect(m,"Set");
    }
    public void Add634(string name,string? file,bool template=false){
        if(string.IsNullOrWhiteSpace(name)||name.Any(c=>c>127||c<32))throw new InvalidDataException("Enter a plain animation name.");
        if(!template&&Fields.Any(f=>f.Name=="Action"&&string.Equals(name,f.Value,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("That action name already exists.");
        if(Entries is not {} list||!HasTemplate||doc.Stream is not Flux.Models.StreamParts.StreamInfo_1E fmt)
            throw new InvalidDataException("This AS needs an animation template.");
        using var mem=new MemoryStream();using var io=new Flux.RawFile(mem);
        fmt.WriteMOBJ(io,list.Containers[0]);mem.Position=0;
        var clone=fmt.ReadMOBJ(list.Definition,io);
        void Set(string key,string text){
            if(clone.Get(key) is PrimitiveField field)new Field633(field,name).Change(text);
            else throw new InvalidDataException("Missing "+key+" in AS entry.");
        }
        Set("Action",name);
        if(!string.IsNullOrWhiteSpace(file)){
            var id=file.Replace('/','\\');
            if(id.StartsWith("Minifigs\\",StringComparison.OrdinalIgnoreCase))id=id[9..];
            if(id.EndsWith(".an4",StringComparison.OrdinalIgnoreCase))id=id[..^4];
            if(id.EndsWith("_dx11",StringComparison.OrdinalIgnoreCase))id=id[..^5];
            Set("ANI4 Animation File 1",id);
            Set("No. Animations","1");
        }
        var before=list.Containers;
        list.Containers=template?[clone]:[..before,clone];
        try{Reindex();Serialize();Dirty=true;}
        catch{list.Containers=before;Reindex();throw;}
    }
    static int Header(byte[] b){
        int offset=0;
        foreach(var expected in new[]{"StreamInfo","TypeList","ClassList"}){
            int length=BitConverter.ToInt32(b,offset);
            if(length<8+expected.Length||!b.AsSpan(offset+8).StartsWith(System.Text.Encoding.ASCII.GetBytes(expected)))throw new InvalidDataException("Unexpected AS section.");
            offset=checked(offset+length);
        }
        return offset;
    }
    byte[] Serialize(){
        using var ms=new MemoryStream();
        doc.Write(new Flux.RawFile(ms));
        return ms.ToArray();
    }
    public Flux633(string path){
        PathName=path;original=File.ReadAllBytes(path);header=Header(original);
        doc=StreamContainer.Parse(path);
        var bytes=Serialize();generated=Header(bytes);
        if(!original.AsSpan(header).SequenceEqual(bytes.AsSpan(generated)))throw new InvalidDataException("Flux cannot preserve this AS object layout.");
        foreach(var list in doc.Stream.Objects)foreach(var m in list.Containers)Collect(m,"Set");
    }
    void Collect(MemberObject? m,string parent){
        if(m==null)return;
        var group=m.Fields?.OfType<PrimitiveField>().FirstOrDefault(p=>p.Name=="Action")?.Value?.ToString()??parent;
        foreach(var field in m.Fields??[]){
            if(field is PrimitiveField p && p.Value is string or byte or sbyte or int or float or short or long or uint or ushort)Fields.Add(new(p,group));
            if(field is MemberObject child)Collect(child,group);
            if(field is FieldArray arr)foreach(var item in arr.Values.OfType<MemberObject>())Collect(item,group);
        }
        foreach(var list in m.Components??[])if(list!=null)foreach(var child in list.Containers)Collect(child,group);
    }
    public void Save(string path){
        if(!path.EndsWith(".AS",StringComparison.OrdinalIgnoreCase)||string.Equals(Path.GetFullPath(path),Path.GetFullPath(PathName),StringComparison.OrdinalIgnoreCase))
            throw new IOException("Pick a new .AS filename to keep the original.");
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".AS";
        try{
            var payload=Serialize();
            using(var file=File.Create(tmp)){file.Write(original,0,header);file.Write(payload.AsSpan(generated));}
            var check=new Flux633(tmp);
            if(!check.Fields.Select(f=>(f.Name,f.Value)).SequenceEqual(Fields.Select(f=>(f.Name,f.Value))))throw new IOException("AS verification failed.");
            File.Move(tmp,path,true);Dirty=false;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
