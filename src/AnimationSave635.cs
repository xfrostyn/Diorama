using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Diorama.Editor;
namespace Diorama;
public partial class MainWindow {
    sealed partial class AnimationPanel{
        sealed class Draft(string path,List<PakClip633> data){
            public readonly string PathName=path;
            public readonly List<PakClip633> Clips=data;
            public byte[] Fingerprint=Native635.Hash(path);
            public readonly HashSet<int> Dirty=[];
            public readonly Dictionary<int,byte[]> Copies=new();
            public int Index=-1,Frame=1;
        }
        readonly Dictionary<string,Draft> drafts=new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,Flux633> sets=new(StringComparer.OrdinalIgnoreCase);
        Draft? source;
        readonly Button save635=new(){Content="Save"};
        readonly TextBlock file635=new(){FontSize=12,TextTrimming=Avalonia.Media.TextTrimming.CharacterEllipsis};
        bool unsaved=>source?.Dirty.Count>0;
        public bool NeedsSave=>unsaved||drafts.Count>0||doc?.Dirty==true||sets.Count>0;
        void Changed(PakClip633? clip){
            if(source==null||clip==null)return;
            source.Dirty.Add(clips.IndexOf(clip));Label635();
        }
        void Label635(){
            if(source==null)return;
            string path=source.PathName;
            file635.Text=(unsaved?"* ":"")+Path.GetFileName(path);
            ToolTip.SetTip(file635,path);
            save635.Content="Save "+Path.GetExtension(path)[1..].ToUpperInvariant();
        }
        void Switch635(EditorScene target,string path){
            path=Path.GetFullPath(path);
            if(source!=null){
                source.Index=current==null?-1:clips.IndexOf(current);source.Frame=frame;
                if(unsaved)drafts[source.PathName]=source;
            }
            if(!drafts.TryGetValue(path,out var next)){
                var data=Path.GetExtension(path).ToLowerInvariant() switch{
                    ".an4"=>new List<PakClip633>{PakClip633.Standalone(Path.GetFileName(path),File.ReadAllBytes(path))},
                    ".danim"=>Project634.Open(path),
                    _=>PakClip633.Open(path)
                };
                next=new Draft(path,data);
            }
            if(source!=null&&source!=next&&Scene!=target){
                if(doc?.Dirty==true)sets[doc.PathName]=doc;
                doc=null;actions.ItemsSource=null;actions.IsVisible=false;Search();
            }
            drafts.Remove(path);
            Hide();source=next;Scene=target;clips=source.Clips;motion=null;current=null;
            filter.Text="";Filter();Label635();Show();
            status.Text=$"{clips.Count} clips • Select one to preview.";
            if(next.Index>=0||clips.Count==1){list.SelectedIndex=Math.Max(0,next.Index);Set(next.Frame);}
        }
        public void NativeSave635(){
            if(source==null)return;
            Stop();
            try{
                var path=source.PathName;
                var ext=Path.GetExtension(path).ToLowerInvariant();
                if(ext==".danim"){
                    if(!Native635.Hash(path).SequenceEqual(source.Fingerprint))throw new IOException("Project changed on disk.");
                    Backups630.Keep(path);Project634.Save(path,clips);source.Fingerprint=Native635.Hash(path);
                    source.Dirty.Clear();
                }else if(ext==".pak"){
                    source.Fingerprint=Native635.Write(path,clips,current,source.Fingerprint);
                    source.Dirty.Clear();
                }else{
                    int index=current==null?0:clips.IndexOf(current);
                    if(index>0){
                        path=Path.Combine(Path.GetDirectoryName(path)!,Path.GetFileName(clips[index].PathName));
                        source.Copies[index]=Native635.Write(path,clips,clips[index],source.Copies.GetValueOrDefault(index));
                    }else source.Fingerprint=Native635.Write(path,clips,clips[0],source.Fingerprint);
                    source.Dirty.Remove(index);
                }
                drafts.Remove(source.PathName);Label635();
                status.Text="Saved "+Path.GetFileName(path);
            }catch(Exception e){status.Text=e.Message;}
        }
        async Task Export635(){
            if(source==null)return;
            Stop();var item=source;
            try{
                var file=await win.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{
                    Title="Export to DANIM",DefaultExtension="danim",ShowOverwritePrompt=true,
                    SuggestedFileName=Path.GetFileNameWithoutExtension(item.PathName)+".danim"});
                if(file?.TryGetLocalPath() is not string dest)return;
                Backups630.Keep(dest);Project634.Save(dest,item.Clips);
                item.Dirty.Clear();drafts.Remove(item.PathName);
                if(string.Equals(dest,item.PathName,StringComparison.OrdinalIgnoreCase))item.Fingerprint=Native635.Hash(dest);
                Label635();status.Text="Exported "+Path.GetFileName(dest);
            }catch(Exception e){status.Text=e.Message;}
        }
    }
}
