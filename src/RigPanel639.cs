using Avalonia.Controls;
using Avalonia.Media;
namespace Diorama;
public partial class MainWindow{
    sealed partial class AnimationPanel{
        readonly TextBlock skeleton639=new(){FontSize=12,TextTrimming=TextTrimming.CharacterEllipsis};
        readonly ComboBox slots639=new(){Width=156,PlaceholderText="Attachment"};
        readonly TextBlock anchor639=new(){FontSize=11,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center};
        readonly StackPanel row639=new(){Orientation=Avalonia.Layout.Orientation.Horizontal,Spacing=6};
        void Init639(){
            row639.Children.Add(slots639);row639.Children.Add(anchor639);
            slots639.SelectionChanged+=(_,_)=>Follow639();
        }
        void Rig639(){
            if(Scene==null)return;
            var rig=Scene.Rig639;
            skeleton639.Text=rig.Loaded?$"{rig.FileName} • {rig.Joints.Length} joints • {rig.Slots.Count} slots":
                rig.Warning==null?"Skeleton • GHG only":"CPD skipped • Using GHG";
            ToolTip.SetTip(skeleton639,rig.Warning??(rig.Loaded?rig.Model:"No matching CPD beside this GHG."));
            row639.IsVisible=rig.Slots.Count>0;
            slots639.ItemsSource=rig.Slots;
            Match639();
        }
        void Match639(){
            if(Scene==null)return;
            var name=doc?.Fields.FirstOrDefault(f=>f.Name=="Skeleton Name")?.Value;
            slots639.SelectedItem=Scene.Rig639.Slots.FirstOrDefault(s=>!string.IsNullOrWhiteSpace(name)&&
                (name.Equals(s.Animation,StringComparison.OrdinalIgnoreCase)||name.Equals(s.Name,StringComparison.OrdinalIgnoreCase)));
            Follow639();
        }
        void Follow639(){
            if(Scene==null||slots639.SelectedItem is not Slot639 slot){anchor639.Text="";return;}
            if(slot.Joint>=0&&slot.Joint<bones.ItemCount)bones.SelectedIndex=slot.Joint;
            Update639();
        }
        void Update639(){
            if(Scene==null||slots639.SelectedItem is not Slot639 slot)return;
            var rig=Scene.Rig639;
            if(slot.Joint<0){anchor639.Text="No joint match";return;}
            var pos=Scene.Pose633==null?null:rig.Position(slot,Scene.Pose633);
            anchor639.Text=pos is {} p?$"{p.X:F2}  {p.Y:F2}  {p.Z:F2}":rig.Names[slot.Joint];
            ToolTip.SetTip(slots639,$"Slot {slot.Id} • {rig.Names[slot.Joint]} • animated joint XYZ");
        }
    }
}
