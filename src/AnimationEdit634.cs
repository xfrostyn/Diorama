using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Diorama.Editor;
using Diorama.Rendering;
using V=OpenTK.Mathematics.Vector3;
namespace Diorama;
public partial class MainWindow{
    sealed partial class AnimationPanel{
        readonly Button edit634=new(){Content="Edit"};
        readonly ComboBox bones=new(){Width=175};
        readonly TextBlock coords=new(){VerticalAlignment=VerticalAlignment.Center};
        readonly StackPanel extra=new(){IsVisible=false,Spacing=4};
        readonly Stack<Track634> history=new();
        PakClip633? current;


        EditorTransformGizmo Handles=>win.sceneController.TransformGizmo;
        int Joint=>Math.Max(0,bones.SelectedIndex);
        static string Friendly(EditorJoint joint,int index){
            var rig=joint.ParentScene.Rig639;
            if(index<rig.Names.Length&&!string.IsNullOrWhiteSpace(rig.Names[index]))return index+"  "+rig.Names[index];
            string[] names=["Root","Hips","Left leg","Left knee","Left foot","Left toe","Right leg","Right knee","Right foot","Right toe","Waist","Chest","Left shoulder","Left arm","Left elbow","Left forearm","Left wrist","Left hand","Left grip","Right shoulder","Right arm","Right elbow","Right forearm","Right wrist","Right hand","Right grip","Head"];
            return index+"  "+(!string.IsNullOrWhiteSpace(joint.Name)?joint.Name:joint.ParentScene.SuperCity618&&index<names.Length?names[index]:"Joint");
        }
        void Mode634(EditorTransformMode mode){
            (mode==EditorTransformMode.Move?win.sceneController.SetMoveToolCommand:mode==EditorTransformMode.Rotate?win.sceneController.SetRotateToolCommand:win.sceneController.SetScaleToolCommand).Execute(null);
            Handles634();
        }
        void Init634(Grid bar){
            var controls=Row(bones,Btn("Move",()=>Mode634(EditorTransformMode.Move)),Btn("Rotate",()=>Mode634(EditorTransformMode.Rotate)),Btn("Scale",()=>Mode634(EditorTransformMode.Scale)),Btn("+ Key",()=>Key634Edit(false)),Btn("Remove key",()=>Key634Edit(true)),Btn("Undo",Undo634),coords);
            extra.Children.Add(controls);
            var rows=new StackPanel{Children={bar,extra},Margin=new Thickness(0,0,0,4)};
            win.Time633.Content=new Border{Background=Avalonia.Media.Brush.Parse("#202027"),Child=rows};
            edit634.Click+=(_,_)=>{
                Stop();
                if(win.sceneController.Builder.Show){status.Text="Untick Show in Gizmo before editing poses.";return;}
                Editing(!extra.IsVisible);
            };
            bones.SelectionChanged+=(_,_)=>{if(extra.IsVisible&&bones.SelectedIndex>=0){Stop();Set(frame);}};
        }
        void Editing(bool on){
            Handles.EndDrag();Handles.Animation634=null;
            extra.IsVisible=on;edit634.Content=on?"Done":"Edit";
            if(on){Set(frame);status.Text="Pick a joint and frame. Drag a coloured handle to set a key.";}else status.Text="Preview • 60 fps";
        }
        void Stamp(){
            if(motion==null)return;
            history.Push(motion.Edits.Copy());Changed(current);
        }
        void Key634Edit(bool remove){
            if(motion==null)return;Stop();
            var keys=motion.Edits.Joint(Joint);
            if(remove&&!keys.ContainsKey(frame))return;
            Stamp();if(remove)keys.Remove(frame);else keys[frame]=motion.Edits.At(Joint,frame,motion.Frames);
            Set(frame);
        }
        public void Undo634(){
            if(!extra.IsVisible||motion==null||current==null||history.Count==0)return;
            Stop();current.Edits=motion.Edits=history.Pop();Changed(current);Set(frame);
        }
        void Handles634(){
            ruler.Marks=null;
            if(Scene?.Pose633==null||motion==null||!extra.IsVisible||Joint>=Scene.AllJoints.Count){Handles.Animation634=null;return;}
            var scene=Scene;int j=Joint,f=frame;var m=motion;
            var state=m.Edits.At(j,f,m.Frames);
            ruler.Marks=m.Edits.Joint(j).Keys;
            var v=Handles.Mode switch{EditorTransformMode.Rotate=>state.Turn*57.29578f,EditorTransformMode.Scale=>state.Size,_=>state.Move};
            coords.Text=$"X {v.X:0.###}    Y {v.Y:0.###}    Z {v.Z:0.###}";
            var joint=(EditorJoint)scene.AllJoints[j];
            var pivot=(joint.WorldTransform*scene.Pose633[j]).ExtractTranslation();
            var parentMatrix=joint.Parent==null?OpenTK.Mathematics.Matrix4.Identity:
                (joint.Parent.WorldTransform*scene.Pose633[joint.Original.ParentIndex]);
            var inverse=MathF.Abs(parentMatrix.Determinant)<1e-8f?OpenTK.Mathematics.Matrix4.Identity:parentMatrix.Inverted();
            Handles.Animation634=new(scene,pivot,()=>{Stop();Stamp();},(mode,delta)=>{
                if(motion!=m||Joint!=j||!extra.IsVisible||!Active||!float.IsFinite(delta.LengthSquared))return;
                m.Edits.Joint(j)[f]=mode switch{
                    EditorTransformMode.Rotate=>state with{Turn=state.Turn+delta},
                    EditorTransformMode.Scale=>state with{Size=V.ComponentMax(new V(.01f),state.Size+delta)},
                    _=>state with{Move=state.Move+V.TransformVector(delta,inverse)}
                };
                Set(f);
            });
        }
        async Task<string?> Name634(string title,string suggestion){
            var input=new TextBox{Text=suggestion};
            var prompt=new Window{Title=title,Width=380,Height=156,CanResize=false,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            void Accept(){
                var text=input.Text?.Trim();
                if(string.IsNullOrEmpty(text)||text.Any(c=>c<32||c>126||Path.GetInvalidFileNameChars().Contains(c)||c=='/'||c=='\\')){input.SelectAll();return;}
                prompt.Close(text);
            }
            prompt.Content=new StackPanel{Margin=new Thickness(12),Spacing=7,Children={new TextBlock{Text="Animation name"},input,Row(Btn("Add",Accept),Btn("Cancel",()=>prompt.Close()))}};
            prompt.Opened+=(_,_)=>{input.Focus();input.SelectAll();};
            input.KeyDown+=(_,e)=>{if(e.Key==Avalonia.Input.Key.Enter)Accept();};
            return await prompt.ShowDialog<string?>(win);
        }
        async Task Plus634(){
            if(!HasPak)return;Stop();
            var first=clips[0];
            var name=await Name634("Duplicate first animation",first+"_Copy");
            if(name==null)return;
            if(clips.Any(c=>c.ToString().Equals(name,StringComparison.OrdinalIgnoreCase))){status.Text="That clip already exists.";return;}
            var clone=first.Duplicate634(first.PathName[..(first.PathName.LastIndexOf('\\')+1)]+name+"_dx11.an4");
            clips.Add(clone);Changed(clone);filter.Text="";Filter();list.SelectedItem=clone;list.ScrollIntoView(clone);
            status.Text="First clip duplicated.";
        }
        async Task PlusAs634(){
            try{
                if(doc==null){await OpenAs();if(doc==null)return;}
                var name=await Name634("Add AS animation",current?.ToString()??"NewAnimation");
                if(name==null)return;
                bool template=!doc.HasTemplate;
                var set=doc;
                if(template){
                    var path=await Pick("Empty set • select an AS containing an animation to use as a template","AS");
                    if(path==null)return;
                    set=doc.WithTemplate(path);
                }
                set.Add634(name,current?.PathName,template);
                BindAs(set);actions.SelectedIndex=actions.ItemCount-1;fields.SelectedIndex=0;
                status.Text="Action added • Check file, actor and range, then Save As.";
            }catch(Exception e){status.Text=e.Message;}
        }
    }
}
