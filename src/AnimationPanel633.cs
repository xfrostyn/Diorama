using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Diorama.Editor;
using System.Diagnostics;
using System.Globalization;
namespace Diorama;
public partial class MainWindow{
    AnimationPanel? session633;
    bool opening633;
    void Init633(){
        void Check(){
            var target=sceneController.AnimationScene633;
            Anim633.IsVisible=target!=null&&!Collision634.IsVisible;
            if(session633?.Active==true&&session633.Scene!=target)session633.Hide();
        }
        Collision634.PropertyChanged+=(_,e)=>{if(e.Property.Name=="IsVisible")Check();};
        sceneController.Scenes.CollectionChanged+=(_,change)=>{
            var previous=session633;
            var old=previous?.Scene;
            Dispatcher.UIThread.Post(()=>{
                if(previous?.Active==true&&previous.Scene==old&&change.NewItems?.OfType<EditorScene>().Any(x=>x!=old)==true)previous.Hide();
                Check();
            });
        };
        sceneController.PropertyChanged+=(_,_)=>Dispatcher.UIThread.Post(Check);
        bool confirmed=false,asking=false;
        Closing+=async (_,e)=>{
            if(confirmed||session633?.NeedsSave!=true)return;
            e.Cancel=true;
            if(asking)return;
            asking=true;
            var prompt=new Window{Title="Unsaved changes",Width=422,Height=145,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var stay=new Button{Content="Keep editing"};var leave=new Button{Content="Discard and exit"};
            stay.Click+=(_,_)=>prompt.Close(false);leave.Click+=(_,_)=>prompt.Close(true);
            prompt.Content=new StackPanel{Margin=new Thickness(16),Spacing=14,Children={
                new TextBlock{Text="Animation or AS edits haven’t been saved."},
                new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,Children={stay,leave}}}};
            confirmed=await prompt.ShowDialog<bool>(this);asking=false;
            if(confirmed)Dispatcher.UIThread.Post(Close);
        };
        Closed+=(_,_)=>session633?.Hide();
    }
    async void Open633(object? sender,RoutedEventArgs e){
        try{await Start640(PickCpd640);}
        catch(Exception ex){sceneController.ShowMessageDialog("Animation",[ex.Message]);}
    }
    async Task<string?> PickCpd640(EditorScene scene){
        var dir=Path.GetDirectoryName(scene.OriginalScene?.Path);
        var files=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{
            Title="Find your CPD file for "+scene.Name,
            AllowMultiple=false,
            SuggestedStartLocation=Directory.Exists(dir)?await StorageProvider.TryGetFolderFromPathAsync(dir):null,
            FileTypeFilter=[new FilePickerFileType("Character skeleton (*.CPD)"){Patterns=["*.CPD","*.cpd"]}]
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }
    async Task Start640(Func<EditorScene,Task<string?>> pick){
        if(opening633||sceneController.AnimationScene633 is not {} target)return;
        opening633=true;
        try{
            var selected=await pick(target);
            if(selected==null||sceneController.AnimationScene633!=target)return;
            var rig=Skeleton639.Select640(selected,target);
            target.Rig639=rig;
            if(session633==null)session633=new AnimationPanel(this);
            if(session633.Scene==target&&session633.HasPak){session633.Show();return;}
            await session633.Load(target);
        }finally{opening633=false;}
    }
    sealed partial class AnimationPanel{
        readonly MainWindow win;
        public EditorScene? Scene;
        public bool Active;
        public bool IsEditing=>Active&&extra.IsVisible;
        public bool HasPak=>clips.Count>0;
        List<PakClip633> clips=[];
        Motion633? motion;
        Flux633? doc;
        readonly ComboBox actions=new(){HorizontalAlignment=HorizontalAlignment.Stretch,IsVisible=false};
        readonly ListBox list=new(),fields=new();
        readonly TextBox filter=new(){Watermark="Find animation"},search=new(){Watermark="Find action or field"},value=new(){Watermark="Select a field to edit"};
        readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,FontSize=12},label=new(){TextTrimming=TextTrimming.CharacterEllipsis},group=new(){TextTrimming=TextTrimming.CharacterEllipsis},counter=new(){Width=120,VerticalAlignment=VerticalAlignment.Center};
        readonly Button play=new(){Content="Play",MinWidth=68};
        readonly Slider slider=new(){Minimum=1,Maximum=2,TickFrequency=1,IsSnapToTickEnabled=true,Height=26};
        readonly Ruler633 ruler=new(){Height=20};
        readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(15)};
        readonly Stopwatch clock=new();
        int frame=1,from;
        bool updating;
        bool previousTools;
        static Button Btn(string name,Action action){
            var b=new Button{Content=name};b.Click+=(_,_)=>action();return b;
        }
        static StackPanel Row(params Control[] items){
            var r=new StackPanel{Orientation=Orientation.Horizontal,Spacing=5};
            foreach(var c in items)r.Children.Add(c);return r;
        }
        public AnimationPanel(MainWindow owner){
            win=owner;Init639();save635.Click+=(_,_)=>NativeSave635();
            var body=new Grid{RowDefinitions=new("Auto,Auto,*,Auto,Auto,*,Auto,Auto,Auto"),Margin=new Thickness(10),RowSpacing=5};
            void Add(Control c){Grid.SetRow(c,body.Children.Count);body.Children.Add(c);}
            Add(new StackPanel{Spacing=4,Children={
                Row(new TextBlock{Text="Animations",FontSize=17,VerticalAlignment=VerticalAlignment.Center},Btn("+",async()=>await Plus634()),Btn("Open file",async()=>{if(Scene!=null)await Load(Scene);}),Btn("Close",Hide)),
                Row(save635,Btn("Export to DANIM",async()=>await Export635())),file635,skeleton639,row639}});
            Add(filter);Add(list);
            Add(Row(Btn("Open AS",async()=>await OpenAs()),Btn("+ Animation",async()=>await PlusAs634()),Btn("Save As…",async()=>await Save())));
            Add(new StackPanel{Spacing=3,Children={actions,search}});Add(fields);Add(group);
            var edit=new Grid{ColumnDefinitions=new("*,Auto"),ColumnSpacing=4};
            edit.Children.Add(value);var apply=Btn("Apply",Apply);Grid.SetColumn(apply,1);edit.Children.Add(apply);Add(edit);Add(status);
            win.Panel633.Content=new Border{Background=Brushes.Black,Child=body};
            var bar=new Grid{ColumnDefinitions=new("Auto,*,Auto"),Margin=new Thickness(10,4),ColumnSpacing=12};
            var left=Row(Btn("|◀",()=>Seek(1)),Btn("◀",()=>Seek(frame-1)),play,Btn("▶",()=>Seek(frame+1)),Btn("▶|",()=>Seek(motion?.Frames??1)),edit634);
            left.VerticalAlignment=VerticalAlignment.Center;
            bar.Children.Add(left);
            var centre=new StackPanel{Children={ruler,slider}};Grid.SetColumn(centre,1);bar.Children.Add(centre);
            var right=new StackPanel{Width=128,Children={counter,label}};Grid.SetColumn(right,2);bar.Children.Add(right);
            Init634(bar);
            play.Click+=(_,_)=>Toggle();
            timer.Tick+=(_,_)=>{
                if(motion==null)return;
                int next=1+(int)((from-1+(long)(clock.Elapsed.TotalSeconds*60))%motion.Frames);
                if(next!=frame)Set(next);
            };
            slider.ValueChanged+=(_,_)=>{if(!updating&&motion!=null)Seek((int)Math.Round(slider.Value));};
            slider.AddHandler(InputElement.PointerPressedEvent,(_,_)=>Stop(),RoutingStrategies.Tunnel);
            ruler.PointerPressed+=(_,e)=>Seek(1+(int)Math.Round((e.GetPosition(ruler).X-10)/Math.Max(1,ruler.Bounds.Width-20)*(ruler.Count-1)));
            filter.TextChanged+=(_,_)=>Filter();
            list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is PakClip633 clip)Select(clip);};
            actions.SelectionChanged+=(_,_)=>Search();
            search.TextChanged+=(_,_)=>Search();
            fields.SelectionChanged+=(_,_)=>{
                var f=fields.SelectedItem as Field633;value.Text=f?.Value;group.Text=f==null?"":f.Group+"  /  "+f.Name;
                ToolTip.SetTip(group,group.Text);
            };
            value.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Apply();e.Handled=true;}};
        }
        public void Show(){
            Rig639();
            if(!Active)previousTools=win.Tools625.IsVisible;
            Active=true;win.Tools625.IsVisible=false;win.Panel633.IsVisible=win.Arrow625.IsVisible=true;win.Arrow625.Content="▶";
            if(motion!=null)Set(frame);
        }
        public void Hide(){
            if(!Active)return;
            Stop();Editing(false);Active=false;if(Scene!=null)Scene.Pose633=null;
            win.Time633.IsVisible=win.Panel633.IsVisible=false;win.Tools625.IsVisible=previousTools;
            win.Arrow625.IsVisible=win.toolbox!=null;win.Arrow625.Content=previousTools?"▶":"◀";
        }
        async Task<string?> Pick(string title,string ext){
            var files=await win.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{Title=title,AllowMultiple=false,FileTypeFilter=[new FilePickerFileType(ext){Patterns=ext=="PAK"?["*.PAK","*.AN4","*.danim"]:["*."+ext]}]});
            return files.FirstOrDefault()?.TryGetLocalPath();
        }
        public async Task Load(EditorScene target){
            Stop();
            try{
                var path=await Pick("Select animation PAK, AN4 or Diorama project","PAK");
                if(path!=null&&target==win.sceneController.AnimationScene633)Switch635(target,path);
            }catch(Exception ex){
                if(Scene==target){Show();status.Text=ex.Message;}
                else win.sceneController.ShowMessageDialog("Animation file",[ex.Message]);
            }
        }
        void Filter(){
            var filtered=clips.Where(c=>c.PathName.Contains(filter.Text??"",StringComparison.OrdinalIgnoreCase)).ToArray();
            list.ItemsSource=filtered;
            if(current!=null&&filtered.Contains(current))list.SelectedItem=current;
        }
        void Search(){
            var q=search.Text??"";
            var source=doc?.Fields.Where(f=>actions.SelectedIndex<=0||f.Group==actions.SelectedItem as string);
            fields.ItemsSource=source?.Where(f=>(f.Group+" "+f).Contains(q,StringComparison.OrdinalIgnoreCase))
                .OrderBy(f=>f.Name=="Action"?0:f.Name.StartsWith("ANI4 Animation File")&&f.Value!=""?1:f.Value==""?3:2).ToArray();
        }
        void BindAs(Flux633 next){
            doc=next;Match639();
            var groups=next.Fields.Select(f=>f.Group).Distinct().ToList();
            actions.IsVisible=groups.Count>1;
            actions.ItemsSource=new[]{"All actions"}.Concat(groups).ToArray();
            actions.SelectedIndex=0;search.Text="";Search();
        }
        async Task OpenAs(){
            try{

                var path=await Pick("Select animations AS file","AS");if(path==null)return;
                if(doc?.Dirty==true)sets[doc.PathName]=doc;
                var next=sets.GetValueOrDefault(path)??await Task.Run(()=>new Flux633(path));
                sets.Remove(path);
                BindAs(next);status.Text=Path.GetFileName(path)+"  •  "+next.Fields.Count+" fields";
            }catch(Exception ex){status.Text=ex.Message;}
        }
        void Apply(){
            if(fields.SelectedItem is not Field633 f||doc==null)return;
            try{
                f.Change(value.Text??"");if(f.Name=="Skeleton Name")Match639();doc.Dirty=true;Search();fields.SelectedItem=f;
                status.Text="Applied • Save As to write an AS copy.";
            }catch(Exception ex){status.Text=ex.Message;}
        }
        async Task Save(){
            if(doc==null){status.Text="Open an AS file first.";return;}
            try{
                if(fields.SelectedItem is Field633 f&&value.Text!=f.Value){f.Change(value.Text??"");if(f.Name=="Skeleton Name")Match639();doc.Dirty=true;}
                var file=await win.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{Title="Save AS copy",DefaultExtension="AS",ShowOverwritePrompt=true,SuggestedFileName=Path.GetFileNameWithoutExtension(doc.PathName)+"_EDIT.AS"});
                if(file?.TryGetLocalPath() is not string path)return;
                doc.Save(path);Search();status.Text="Saved and checked "+Path.GetFileName(path);
            }catch(Exception ex){status.Text=ex.Message;}
        }
        void Select(PakClip633 clip){
            Stop();if(Scene==null||current==clip&&motion!=null)return;
            try{
                Handles.EndDrag();Handles.Animation634=null;
                current=clip;history.Clear();motion=new Motion633(clip.Unpack()){Edits=clip.Edits};
                frame=1;int old=bones.SelectedIndex;
                int count=Math.Min(motion.Bones,Scene.AllJoints.Count);
                bones.ItemsSource=Scene.AllJoints.OfType<EditorJoint>().Take(count).Select((joint,i)=>Friendly(joint,i)).ToArray();
                bones.SelectedIndex=count>0?Math.Min(old<0?1:old,count-1):-1;
                Follow639();
                label.Text=clip.ToString();ToolTip.SetTip(label,clip.PathName);
                Set(1);if(motion!=null)status.Text="Preview • 60 fps • Interpolated motion";
            }catch(Exception ex){Scene.Pose633=null;motion=null;win.Time633.IsVisible=false;status.Text=ex.Message;}
        }
        void Stop(){timer.Stop();clock.Reset();play.Content="Play";}
        void Toggle(){
            if(timer.IsEnabled){Stop();return;}
            from=frame;clock.Restart();timer.Start();play.Content="Pause";
        }
        void Seek(int f){Stop();Set(f);}
        void Set(int f){
            if(!Active||motion==null||Scene==null)return;
            frame=Math.Clamp(f,1,motion.Frames);
            try{Scene.Pose633=motion.Pose(Scene,frame);}
            catch(Exception ex){Stop();Scene.Pose633=null;motion=null;win.Time633.IsVisible=false;status.Text=ex.Message;return;}
            Update639();Handles634();win.Time633.IsVisible=true;
            updating=true;slider.Maximum=Math.Max(2,motion.Frames);slider.Value=frame;updating=false;
            counter.Text=$"Frame {frame} / {motion.Frames}";
            ruler.Count=motion.Frames;ruler.Current=frame;ruler.InvalidateVisual();
        }
    }
}
class Ruler633:Control{
    public IEnumerable<int>? Marks;
    public int Count=1,Current=1;
    public override void Render(DrawingContext c){
        double w=Math.Max(1,Bounds.Width-20),dx=w/Math.Max(1,Count-1);
        c.DrawRectangle(Brushes.Transparent,null,new Rect(Bounds.Size));
        int stride=Math.Max(1,(int)Math.Ceiling(48/dx));
        var tick=new Pen(Brushes.Gray);
        for(int i=0;i<Count;i++){
            double x=10+i*dx;
            if(i%stride!=0){if(dx>=3)c.DrawLine(tick,new Point(x,17),new Point(x,20));continue;}
            c.DrawLine(tick,new Point(x,14),new Point(x,20));
            c.DrawText(new FormattedText((i+1).ToString(),CultureInfo.InvariantCulture,FlowDirection.LeftToRight,Typeface.Default,11,Brushes.LightGray),new Point(x-4,0));
        }
        if(Marks!=null)foreach(int key in Marks)c.DrawEllipse(Brushes.Gold,null,new Point(10+(key-1)*dx,15),4,4);
        double playhead=10+(Current-1)*dx;
        c.DrawLine(new Pen(Brushes.DeepSkyBlue,2),new Point(playhead,0),new Point(playhead,20));
    }
}
