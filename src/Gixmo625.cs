using Avalonia;
using Avalonia.Layout;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Platform.Storage;
using Diorama.Editor;
using Diorama.Rendering;
using Diorama.Core.Filetypes.GSC;
using System.Text.Json;
using V=OpenTK.Mathematics.Vector3;

namespace Diorama;

public partial class MainWindow {
    internal void Lock626(bool visible){
        sceneController.DismissMenu69();
        sceneController.ModeLock627();
        InspectorHost.IsEnabled=Materials626.IsEnabled=Redo626.IsEnabled=!visible;
    }
    Toolbox625? toolbox;
    bool opening625;
    async void Gixmo625(object? sender,RoutedEventArgs e)=>await Start625(null);
    void Fold625(object? sender,RoutedEventArgs e){
        Tools625.IsVisible=!Tools625.IsVisible;
        Arrow625.Content=Tools625.IsVisible?"▶":"◀";
    }
    async Task Start625(string? path){
        if(opening625)return;
        opening625=true;
        try{
            if(toolbox==null){
                string? root=AppSettings.Settings?.Builder626;
                if(string.IsNullOrWhiteSpace(root)){
                var selection=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{
                    Title="Please Locate Your Builder Folder In LEVELS",AllowMultiple=false});
                root=selection.FirstOrDefault()?.TryGetLocalPath();
                if(root==null)return;}
                if(!Directory.Exists(root))throw new Exception("Change your Builder folder in Settings.");
                var old=Title;
                Catalog625 index;
                try{Title="Indexing Builder GSC strings…";index=await Task.Run(()=>Catalog625.Scan(root));}
                finally{Title=old;}
                if(AppSettings.Settings!=null&&AppSettings.Settings.Builder626!=root){AppSettings.Settings.Builder626=root;AppSettings.Settings.Save();}
                toolbox=new Toolbox625(this,MainViewport,sceneController,index);
                Tools625.Content=toolbox;
            }
            Tools625.IsVisible=Arrow625.IsVisible=true;Arrow625.Content="▶";
            await toolbox.LoadLevel(path);
        }catch(Exception ex){sceneController.ShowMessageDialog("Gizmo",[ex.Message]);}
        finally{opening625=false;}
    }
}
public sealed partial class Toolbox625:Grid {
    readonly Window owner;
    readonly Control viewport;
    readonly SceneController sc;
    readonly Catalog625 catalog;
    readonly ComboBox category=new(){HorizontalAlignment=HorizontalAlignment.Stretch,MaxDropDownHeight=400};
    readonly TextBox search=new(){Watermark="Search all names or GSCs"};
    readonly TextBox[] coords627=Enumerable.Range(0,3).Select(i=>new TextBox{Width=69,Padding=new Thickness(3),Watermark="XYZ"[i].ToString(),MinWidth=0}).ToArray();
    readonly StackPanel edit627=new(){Spacing=5,Orientation=Orientation.Horizontal,IsVisible=false};
    void Sync627(){
        edit627.IsVisible=overlay.Show && placed.SelectedItem is Placement625;
        if(placed.SelectedItem is not Placement625 item)return;
        var value=overlay.Mode627 switch{EditorTransformMode.Rotate=>item.Rotation627*(180f/MathF.PI),EditorTransformMode.Scale=>item.Scale627,_=>item.Position};
        for(int i=0;i<3;i++)coords627[i].Text=value[i].ToString("G8",System.Globalization.CultureInfo.InvariantCulture);
        summary.Text=item.Id+" • "+(overlay.Mode627 switch{
            EditorTransformMode.Rotate=>item.Tail.Length<6?"Rotation ° (editor only)":"Rotation °",
            EditorTransformMode.Scale=>"Scale (editor only)",_=>"Position"});
    }
    void Apply627(){
        int i=placed.SelectedIndex;
        if(!overlay.Show||overlay.Moving626||i<0||placed.SelectedItem is not Placement625 item)return;
        var pos=V.Zero;
        for(int k=0;k<3;k++){
            if(!float.TryParse(coords627[k].Text?.Trim().Replace(',','.'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var n)||!float.IsFinite(n)||Math.Abs(n)>100000){
                summary.Text="Enter a number between -100000 and 100000 for "+"XYZ"[k]+".";return;
            }
            pos[k]=n;
        }
        if(overlay.Mode627==EditorTransformMode.Rotate)Transform627(i,pos*(MathF.PI/180f),item.Scale627);
        else if(overlay.Mode627==EditorTransformMode.Scale){
            if(pos.X<.01f||pos.Y<.01f||pos.Z<.01f||pos.X>100||pos.Y>100||pos.Z>100){summary.Text="Scale must be from 0.01 to 100.";return;}
            Transform627(i,item.Rotation627,pos);
        }else if(item.Position!=pos){MoveItem(i,pos);Refresh(i);}
    }
    readonly ListBox tools=new(),placed=new();
    readonly TextBlock summary=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock title=new(){FontWeight=FontWeight.Bold,TextTrimming=TextTrimming.CharacterEllipsis};
    readonly CheckBox show=new(){Content="Show",IsChecked=false};
    readonly string custom=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Diorama","GixmoStrings.json");
    readonly Dictionary<string,List<string>> extra=new();
    readonly Dictionary<Tool625,V[]> models=new();
    readonly Dictionary<string,Tool625?> resolved=new(StringComparer.OrdinalIgnoreCase);
    readonly List<Placement625> pickups=new();
    readonly List<int> pickupOffsets=new();
    readonly Stack<(Placement625[] placed,Placement625[] pickups)> history=new();
    readonly List<Tool625> local=new();
    Giz625 doc=new();
    EditorScene? level;
    string? path;
    bool dirty;
    int generation;
    Builder625 overlay=>sc.Builder;
    static Button Btn(string text,Action act){var b=new Button{Content=text,Padding=new Thickness(7,5)};b.Click+=(_,_)=>act();return b;}
    static StackPanel Row(params Control[] children){
        var p=new StackPanel{Spacing=5,Orientation=Orientation.Horizontal};
        foreach(var c in children)p.Children.Add(c);return p;
    }
    public Toolbox625(Window window,Control host,SceneController controller,Catalog625 index){
        owner=window;viewport=host;sc=controller;catalog=index;
        Margin=new Thickness(9,5);
        RowDefinitions=new RowDefinitions("Auto,Auto,Auto,Auto,Auto,*,Auto,*,Auto,Auto");
        void Add(Control c,int row){SetRow(c,row);c.Margin=new Thickness(0,3);Children.Add(c);}
        Add(Row(Btn("Open GIZ",async ()=>await LoadLevel(null,true)),Btn("Save GIZ As",Save),show),0);
        Add(title,1);
        Add(Row(new TextBlock{Text="Toolbox",FontWeight=FontWeight.Bold,VerticalAlignment=VerticalAlignment.Center},
            Btn("+",Custom),Btn("Sections",Sections),Btn("Undo",Undo)),2);
        Add(category,3);Add(search,4);Add(tools,5);
        Add(Row(new TextBlock{Text="Placed",FontWeight=FontWeight.Bold,VerticalAlignment=VerticalAlignment.Center},
            Btn("Focus",FocusItem),Btn("Duplicate",Duplicate),Btn("Remove",Remove)),6);
        Add(placed,7);
        for(int i=0;i<3;i++){
            edit627.Children.Add(new TextBlock{Text="XYZ"[i].ToString(),VerticalAlignment=VerticalAlignment.Center});
            edit627.Children.Add(coords627[i]);
            coords627[i].KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Apply627();e.Handled=true;}else if(e.Key==Key.Escape){Sync627();e.Handled=true;}};
        }
        edit627.Children.Add(Btn("Set",Apply627));Add(edit627,8);Add(summary,9);
        void Switch(){
            bool on=show.IsChecked==true&&path!=null;
            if(!on){CancelDrag();overlay.End626(true);}else Publish();
            overlay.Show=on;Sync627();
            if(owner is MainWindow main)main.Lock626(on);
            foreach(var el in Children)if(GetRow(el)>=2&&GetRow(el)<8)el.IsEnabled=on;
        }
        show.IsCheckedChanged+=(_,_)=>Switch();show.IsEnabled=false;Switch();
        category.SelectionChanged+=(_,_)=>Filter();
        search.TextChanged+=(_,_)=>Filter();
        placed.SelectionChanged+=(_,_)=>{Publish();Sync627();};
        tools.SelectionChanged+=(_,_)=>{
            if(tools.SelectedItem is string cat){category.SelectedItem=cat;return;}
            if(tools.SelectedItem is Tool625 t){
                summary.Text=Path.GetFileName(t.Source)+" • "+(t.Template?.Kind??"Unverified simple prop")+"\nDrag onto the viewport.";
                Request([t]);
            }
        };
        Hook(tools);Hook(placed);
        overlay.Edit627=(i,m)=>Transform627(i,m.Rotation627,m.Scale627);
        overlay.ModeChanged627=Sync627;
        overlay.Select626=i=>{placed.SelectedIndex=i;placed.ScrollIntoView(i);};
        overlay.Commit626=(i,pos)=>{if(!overlay.Show)return;MoveItem(i,pos);Refresh(i);};
        if(File.Exists(custom))extra=JsonSerializer.Deserialize<Dictionary<string,List<string>>>(File.ReadAllText(custom))??new();
        foreach(var pair in extra)if(index.Files.TryGetValue(pair.Key,out var f))
            foreach(var key in pair.Value)index.Tools.Add(new(pair.Key,key,f,null,[key]));
        category.ItemsSource=new[]{"All Categories","All Objects","This level"}.Concat(index.Tools.Select(t=>t.Category).Concat(index.Files.Keys).Distinct().Order()).ToArray();
        category.SelectedIndex=0;
        owner.Closing+=Closing;
    }
    bool quitting;
    async void Closing(object? sender,WindowClosingEventArgs e){
        if(!dirty||quitting)return;
        e.Cancel=true;
        if(await Ask("Discard unsaved GIZ edits and exit?","Discard",false)!=null){quitting=true;owner.Close();}
    }
    async Task<string?> Ask(string question,string label,bool input){
        var text=new TextBox{IsVisible=input,MaxLength=240};
        var dialog=new Window{Title="Gizmo",SizeToContent=SizeToContent.Height,Width=390,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        dialog.Content=new StackPanel{Margin=new Thickness(18),Spacing=12,Children={
            new TextBlock{Text=question,TextWrapping=TextWrapping.Wrap},text,
            Row(Btn(label,()=>dialog.Close(text.Text?.Trim()??"")),Btn("Cancel",()=>dialog.Close()))}};
        return await dialog.ShowDialog<string?>(owner);
    }
    void Sections(){
        var win=new Window{Title="GIZ sections • preserved",Width=490,Height=500};
        var rows=new List<string>();
        foreach(var (kind,b) in doc.Blocks){
            rows.Add(kind+"   ·   "+b.Length+" bytes");
            rows.AddRange(Catalog625.Tokens(b).Select(x=>"     "+x.Key));
        }
        win.Content=new ListBox{ItemsSource=rows};win.Show(owner);
    }
    async void Custom(){
        try{
            var group=category.SelectedItem as string;
            if(group==null)return;
            if(!catalog.Files.TryGetValue(group,out var source)){
                if(tools.SelectedItem is not Tool625 t||!catalog.Files.ContainsValue(t.Source)){summary.Text="Select a GSC category or a Builder string first.";return;}
                source=t.Source;group=catalog.Files.First(x=>x.Value==source).Key;
            }
            var key=await Ask("What's the string in this GSC?\n"+Path.GetFileName(source),"Add",true);
            if(string.IsNullOrWhiteSpace(key))return;
            if(key.Any(c=>c<32||c>255))throw new Exception("Use a Latin-1 string without control characters.");
            var item=catalog.Tools.FirstOrDefault(t=>t.Category==group&&t.Key==key);
            if(item==null){
                if(!extra.ContainsKey(group))extra[group]=new();
                extra[group].Add(key);
                Directory.CreateDirectory(Path.GetDirectoryName(custom)!);
                File.WriteAllText(custom+".tmp",JsonSerializer.Serialize(extra));File.Move(custom+".tmp",custom,true);
                item=new(group,key,source,null,[key]);catalog.Tools.Add(item);
                resolved.Remove(key);
            }
            search.Text="";category.SelectedItem=group;Filter();tools.SelectedItem=item;tools.ScrollIntoView(item);
            summary.Text="Added to toolbox. The Builder GSC itself is unchanged.";
        }catch(Exception ex){summary.Text=ex.Message;}
    }
    void Filter(){
        var group=category.SelectedItem as string;
        var q=search.Text?.Trim()??"";
        if(group=="All Categories"&&q==""){tools.ItemsSource=category.Items.Cast<string>().Skip(2).ToArray();return;}
        IEnumerable<Tool625> source=group=="This level"?local:group is "All Objects" or "All Categories"?local.Concat(catalog.Tools):catalog.Tools.Where(t=>t.Category==group);
        source=source.OrderBy(t=>t.Key,StringComparer.OrdinalIgnoreCase).ThenBy(t=>t.Category);
        tools.ItemsSource=source.Where(t=>q==""||t.Key.Contains(q,StringComparison.OrdinalIgnoreCase)||t.Category.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    public async Task LoadLevel(string? file,bool browse=false){
        try{
            var active=sc.Level625;
            if(file==null&&!browse&&active==level&&path!=null){show.IsChecked=true;return;}
            if(file==null&&!browse&&active?.OriginalScene?.Path is string gsc){
                string stem=Path.GetFileNameWithoutExtension(gsc);
                if(stem.EndsWith("_DX11",StringComparison.OrdinalIgnoreCase))stem=stem[..^5];
                var dir=Path.GetDirectoryName(gsc)??"";
                file=new[]{Path.Combine(dir,stem+".GIZ"),Path.ChangeExtension(gsc,".GIZ"),Path.Combine(dir,stem+"_TECH.GIZ")}.FirstOrDefault(File.Exists);
            }
            if(file==null){
                var result=await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{Title="Open your level GIZ",AllowMultiple=false,
                    FileTypeFilter=[new FilePickerFileType("Level gizmos"){Patterns=["*.GIZ"]}]});
                file=result.FirstOrDefault()?.TryGetLocalPath();
            }
            if(file==null)return;
            var next=Giz625.Open(file);
            if(dirty&&await Ask("Discard unsaved GIZ changes?","Discard",false)==null)return;
            overlay.End626(true);generation++;CancelDrag();doc=next;level=active;path=file;dirty=false;history.Clear();resolved.Clear();local.Clear();pickups.Clear();pickupOffsets.Clear();
            overlay.Scene=level?.SceneTransform??OpenTK.Mathematics.Matrix4.CreateScale(1,1,-1);
            foreach(var o in doc.Items.DistinctBy(o=>o.Key)){
                var tool=catalog.Resolve(o);
                local.Add(new("This level",o.Key,tool?.Source??file,o,tool?.Links??[]));
                resolved[o.Key]=tool;
            }
            int offset=8;
            foreach(var (kind,b) in doc.Blocks){
                offset+=8+kind.Length;
                if(kind=="GizmoPickup")Pickups(b,offset);
                else foreach(var (key,p) in Catalog625.Embedded626(kind,b)){
                    pickupOffsets.Add(offset+p);
                    pickups.Add(new(key,kind,key,new V(BitConverter.ToSingle(b,p),BitConverter.ToSingle(b,p+4),BitConverter.ToSingle(b,p+8)),new byte[2]));
                }
                offset+=b.Length;
            }
            Local627(false);show.IsEnabled=true;show.IsChecked=true;Filter();Refresh(-1);
            summary.Text=$"{catalog.Files.Count} GSCs • {catalog.Names:N0} strings • {pickups.Count} embedded objects. Drag in 3D. Shift-drag for height."+(catalog.Warnings.Count>0?$" {catalog.Warnings.Count} scan warnings.":"");
            if(active==null&&doc.Items.Count>0){
                var middle=doc.Items.Aggregate(V.Zero,(sum,x)=>sum+x.Position)/doc.Items.Count;
                Look(middle,Math.Max(2,doc.Items.Max(x=>(x.Position-middle).Length)*2.6f));
            }
        }catch(Exception ex){summary.Text=ex.Message;}
    }
    void Pickups(byte[] b,int offset){
        if(b.Length<36||BitConverter.ToInt32(b)!=14)return;
        int n=BitConverter.ToInt32(b,4),p=36;
        var temp=new List<Placement625>();var offsets=new List<int>();
        for(int i=0;i<n;i++){
            p+=10;if(p>=b.Length)return;
            int len=b[p++];
            if(len<1||p+len+22>b.Length||b[p+len-1]!=0)return;
            var key=System.Text.Encoding.Latin1.GetString(b,p,len-1);p+=len;
            offsets.Add(offset+p);
            temp.Add(new(key,"Pickup",key,new V(BitConverter.ToSingle(b,p),BitConverter.ToSingle(b,p+4),BitConverter.ToSingle(b,p+8)),new byte[2]));p+=22;
        }
        if(p==b.Length){pickups.AddRange(temp);pickupOffsets.AddRange(offsets);}
    }
    void Look(V p,float dist){
        var cam=sc.Camera;cam.Pitch=-18;cam.Yaw=-90;
        cam.Position=V.TransformPosition(p,overlay.Scene)-cam.GetFront()*dist;
    }
    void FocusItem(){if(placed.SelectedItem is Placement625 item)Look(item.Position,2);}
    void Refresh(int selection){
        title.Text=(dirty?"* ":"")+Path.GetFileName(path)+$"  ({doc.Items.Count+pickups.Count})";
        placed.ItemsSource=doc.Items.Concat(pickups).ToArray();placed.SelectedIndex=selection;
        if(selection>=0)placed.ScrollIntoView(selection);Sync627();
        Publish();
        Request(doc.Items.Concat(pickups.Where(o=>o.Kind!="Pickup")).Select(o=>Resolve(o)).OfType<Tool625>().Distinct().ToArray());
    }
    Tool625? Resolve(Placement625 item){
        if(!resolved.TryGetValue(item.Key,out var t))resolved[item.Key]=t=catalog.Resolve(item);
        return t;
    }
    V[] Mesh(Tool625? t)=>t!=null&&models.TryGetValue(t,out var pts)?pts:[];
    void Publish(){
        Builder625.Mark Mark(Placement625 item,int i){
            var mesh=item.Kind=="Pickup"?Array.Empty<V>():Mesh(Resolve(item));
            return new(item.Position,item.Angle,mesh.Length>0?mesh:Builder625.Proxy626(item.Kind,item.Key),i==placed.SelectedIndex){Scale627=item.Scale627,Rotation627=item.Rotation627,Fallback=Builder625.Tint626(item.Kind,item.Key)};
        }
        if(overlay.Moving626)return;
        var a=doc.Items.Select(Mark).ToList();
        a.AddRange(pickups.Select((x,i)=>Mark(x,doc.Items.Count+i)));
        overlay.Marks=a.ToArray();
    }
    readonly SemaphoreSlim reading=new(1);
    async void Request(IEnumerable<Tool625> toolsToRead){
        var batch=generation;
        foreach(var group in toolsToRead.Where(t=>!models.ContainsKey(t)&&t.Source.EndsWith(".GSC",StringComparison.OrdinalIgnoreCase)).GroupBy(t=>t.Source)){
            await reading.WaitAsync();
            try{
                if(batch!=generation)return;
                var pending=group.Where(t=>!models.ContainsKey(t)).Distinct().ToArray();
                if(pending.Length==0)continue;
                var result=await Task.Run(()=>{
                    var scene=GScene.Parse(group.Key);
                    return pending.Select(t=>Builder625.Model(scene,t)).ToArray();
                });
                for(int i=0;i<pending.Length;i++)models[pending[i]]=result[i];
                Publish();
            }catch(Exception ex){Console.WriteLine(group.Key+" preview: "+ex.Message);}
            finally{reading.Release();}
        }
    }
    void Remember(){history.Push((doc.Items.ToArray(),pickups.ToArray()));dirty=true;}
    void WritePickup(int i){
        int p=pickupOffsets[i];var pos=pickups[i].Position;
        for(int j=0;j<3;j++)BitConverter.TryWriteBytes(doc.Prefix.AsSpan(p+j*4),pos[j]);
    }
    void MoveItem(int i,V pos){
        if(i<0||i>=doc.Items.Count+pickups.Count||!float.IsFinite(pos.LengthSquared))return;
        Remember();
        if(i<doc.Items.Count)doc.Items[i]=doc.Items[i] with{Position=pos};
        else{
            i-=doc.Items.Count;pickups[i]=pickups[i] with{Position=pos};WritePickup(i);
        }
    }
    public void Undo(){if(!overlay.Show||overlay.Moving626)return;if(history.TryPop(out var prev)){doc.Items.Clear();doc.Items.AddRange(prev.placed);
        for(int i=0;i<pickups.Count;i++){pickups[i]=prev.pickups[i];WritePickup(i);}
        dirty=true;Refresh(-1);}}
    void Remove(){int i=placed.SelectedIndex;if(i<0)return;if(i>=doc.Items.Count){summary.Text="Embedded objects support movement only.";return;}Remember();doc.Items.RemoveAt(i);Refresh(-1);}
    void Duplicate(){
        if(placed.SelectedItem is not Placement625 item)return;
        if(placed.SelectedIndex>=doc.Items.Count){summary.Text="Embedded objects support movement only.";return;}
        Remember();doc.Items.Add(doc.New(item.Key,item.Position+new V(.3f,0,0),item));Refresh(doc.Items.Count-1);
    }
    async void Save(){
        try{
            if(path==null){summary.Text="Open a level GIZ first.";return;}if(overlay.Moving626)return;
            var file=await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title="Save GIZ As",ShowOverwritePrompt=true,DefaultExtension="GIZ",
                SuggestedFileName=Path.GetFileNameWithoutExtension(path)+"_EDIT.GIZ",FileTypeChoices=[new FilePickerFileType("Gizmo level"){Patterns=["*.GIZ"]}]});
            if(file?.TryGetLocalPath() is not string dest)return;
            if(!dest.EndsWith(".giz",StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a .GIZ filename.");
            doc.Save(dest);path=dest;Local627(true);dirty=false;Refresh(placed.SelectedIndex);summary.Text="Saved and rechecked "+Path.GetFileName(dest);
        }catch(Exception ex){summary.Text=ex.Message;}
    }
    Builder625.DragSurface? surface;
    Tool625? source;
    int moving=-1;
    Point anchor;
    IPointer? pointer;
    bool dragging;
    void CancelDrag(){
        overlay.Ghost=null;surface=null;source=null;moving=-1;dragging=false;
        var p=pointer;pointer=null;p?.Capture(null);
    }
    void Hook(ListBox list){
        list.AddHandler(PointerPressedEvent,(_,e)=>{
            if(!overlay.Show||!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed||e.Source is not Control c)return;
            var row=c as ListBoxItem??c.FindAncestorOfType<ListBoxItem>();
            if(row==null||path==null)return;
            CancelDrag();
            list.SelectedItem=row.DataContext;
            if(row.DataContext is Placement625 o){moving=placed.SelectedIndex;source=moving<doc.Items.Count?Resolve(o):null;}
            else if(row.DataContext is Tool625 t)source=t;
            else return;
            if(moving<0&&source==null)return;
            anchor=e.GetPosition(owner);pointer=e.Pointer;e.Pointer.Capture(list);e.Handled=true;
        },RoutingStrategies.Tunnel);
        list.PointerCaptureLost+=(_,_)=>{if(pointer!=null)CancelDrag();};
        list.PointerMoved+=(_,e)=>{
            if(pointer!=e.Pointer)return;
            try{
                if(!dragging){
                    if(((Avalonia.Vector)(e.GetPosition(owner)-anchor)).Length<5)return;
                    if(level!=null&&!sc.Scenes.Contains(level))throw new Exception("Reopen Gizmo for the active level.");
                    surface=new Builder625.DragSurface(level);dragging=true;show.IsChecked=true;
                }
                Follow(e.GetPosition(viewport));e.Handled=true;
            }catch(Exception ex){summary.Text=ex.Message;CancelDrag();}
        };
        list.PointerReleased+=(_,e)=>{
            if(pointer!=e.Pointer)return;
            try{
                if(!dragging)return;
                Follow(e.GetPosition(viewport));
                if(overlay.Ghost is not {} drop){summary.Text="Cancelled. Drop on a visible level surface.";return;}
                int index=moving;
                if(index>=0){
                    MoveItem(index,drop.Pos);
                }else if(source!=null){
                    var t=source;
                    if(t.Key.Length>254||t.Key.Any(c=>c==0||c>255))throw new Exception("Name cannot fit in a GIZ record.");
                    var item=doc.New(t.Key,drop.Pos,t.Template);
                    Remember();index=doc.Items.Count;doc.Items.Add(item);
                    if(Resolve(item)==null||t.Links.Length>0)resolved[item.Key]=t;
                }
                Refresh(index);
                summary.Text=source?.Template==null&&moving<0?"Simple prop reference added. A matching game definition is required.":"Placed. Drag a placed row to move it.";
            }catch(Exception ex){summary.Text=ex.Message;}
            finally{CancelDrag();e.Handled=true;}
        };
    }
    void Follow(Point p){
        overlay.Ghost=null;
        var bounds=viewport.Bounds;
        if(p.X<0||p.X>=bounds.Width||p.Y<0||p.Y>=bounds.Height)return;
        var hit=surface!.Point(sc.Camera,overlay.Scene,(float)(2*p.X/bounds.Width-1),(float)(1-2*p.Y/bounds.Height));
        if(hit==null){summary.Text="Move over visible geometry.";return;}
        overlay.Ghost=new(hit.Value,moving>=0&&moving<doc.Items.Count?doc.Items[moving].Angle:source?.Template?.Angle??0,Mesh(source),false);
        summary.Text=$"Drop   {hit.Value.X:F2}   {hit.Value.Y:F2}   {hit.Value.Z:F2}";
    }
}
