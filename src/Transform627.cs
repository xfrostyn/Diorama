using System.Text.Json;
using System.Security.Cryptography;
using V=OpenTK.Mathematics.Vector3;
namespace Diorama;
public sealed partial class Toolbox625 {
    void Transform627(int i,V rotation,V scale){
        if(!overlay.Show||i<0||i>=doc.Items.Count+pickups.Count)return;
        var list=i<doc.Items.Count?doc.Items:pickups;
        int k=i<doc.Items.Count?i:i-doc.Items.Count;
        var item=list[k];
        var next=item.Rotate627(rotation) with {Scale627=scale};
        if(item.Rotation627==next.Rotation627&&item.Scale627==scale)return;
        Remember();list[k]=next;Refresh(i);
    }
    void Local627(bool save){
        var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Diorama","GizmoTransforms");
        var file=Path.Combine(folder,Convert.ToHexString(SHA256.HashData(doc.Encode()))+".json");
        try{
            if(!save&&!File.Exists(file))return;
            var values=save?new Dictionary<int,float[]>():JsonSerializer.Deserialize<Dictionary<int,float[]>>(File.ReadAllText(file))??new();
            for(int i=0;i<doc.Items.Count+pickups.Count;i++){
                var list=i<doc.Items.Count?doc.Items:pickups;
                int k=i<doc.Items.Count?i:i-doc.Items.Count;
                var m=list[k];var s=m.Scale627;var r=m.EmbeddedRotation627;
                if(save){
                    if(s!=V.One||r!=V.Zero)values[i]=[s.X,s.Y,s.Z,r.X,r.Y,r.Z];
                }else if(values.TryGetValue(i,out var a)&&a.Length==6&&a.All(float.IsFinite)&&a.Take(3).All(n=>n>=.01f&&n<=100))
                    list[k]=m with{Scale627=new(a[0],a[1],a[2]),EmbeddedRotation627=new(a[3],a[4],a[5])};
            }
            if(save&&(values.Count>0||File.Exists(file))){
                Directory.CreateDirectory(folder);
                File.WriteAllText(file+".tmp",JsonSerializer.Serialize(values));
                File.Move(file+".tmp",file,true);
            }
        }catch(Exception ex){
            if(save)throw new IOException("GIZ saved. Local transform settings failed: "+ex.Message);
            Console.WriteLine(ex.Message);
        }
    }
}
