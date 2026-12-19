using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Diorama.Editor;

namespace Diorama.Rendering;
public sealed record ObjectResult67(object[] Path,string Label)
{
    public override string ToString()=>Label;
}
public partial class SceneController
{
    public IEnumerable<ObjectResult67> ObjectIndex67(bool includeGeometry=false)
    {
        foreach(var scene in Scenes.ToArray())
        foreach(var group in scene.HierarchyItems){
            int index=0;
            foreach(var entry in group.Children){
                index++;
                if(entry is not IHierarchySelectable item)continue;
                string title=entry.DisplayName??item.Name??"";
                if(string.IsNullOrWhiteSpace(title))title="Unnamed object";
                var root=new ObjectResult67([scene,group,item],$"{title}   ·   {scene.Name} / {group.Name} #{index}");
                yield return root;
                if(includeGeometry||item is EditorJoint)
                    foreach(var hit in Descend67(root))yield return hit;
            }
        }
    }
    static IEnumerable<ObjectResult67> Descend67(ObjectResult67 parent){
        var node=(IHierarchySelectable)parent.Path[^1];
        if(node is EditorGeometryObject || node.Children==null)yield break;
        var seen=new HashSet<IHierarchySelectable>();
        foreach(var child in node.Children){
            if(child==null||!seen.Add(child)||parent.Path.Contains(child))continue;
            var hit=new ObjectResult67([..parent.Path,child],child.Name+"   ·   "+parent.Label);
            yield return hit;
            foreach(var next in Descend67(hit))yield return next;
        }
    }
    public ObjectResult67? SelectedPath67(){
        var target=SelectedHierarchyObject;
        if(target==null)return null;
        if(target is EditorGeometryObject g && g.Parent?.Parent!=null){
            var root=ObjectIndex67().FirstOrDefault(r=>ReferenceEquals(r.Path[^1],g.Parent.Parent));
            if(root!=null)foreach(var r in Descend67(root))if(ReferenceEquals(r.Path[^1],target))return r;
        }
        return ObjectIndex67(true).FirstOrDefault(r=>ReferenceEquals(r.Path[^1],target));
    }
    public async Task Reveal67(ObjectResult67? hit,bool preserve=false){
        if(hit==null || tree66==null){ShowMessageDialog("Find Selected Object",["Select an object in the viewport or hierarchy first."]);return;}
        try{
            ItemsControl parent=tree66;
            TreeViewItem? current=null;
            foreach(var value in hit.Path){
                current=null;
                for(int i=0;i<5 && current==null;i++){
                    parent.UpdateLayout();
                    current=parent.ContainerFromItem(value) as TreeViewItem;
                    if(current==null){parent.ScrollIntoView(value);await Dispatcher.UIThread.InvokeAsync(()=>{},DispatcherPriority.Background);}
                }
                if(current==null)throw new InvalidOperationException("The object is no longer in the hierarchy. Search again.");
                if(!ReferenceEquals(value,hit.Path[^1]) || value is EditorSceneObject or EditorLodGroup or EditorJoint)
                    current.IsExpanded=true;
                parent=current;
            }
            if(!preserve || !ReferenceEquals(SelectedHierarchyObject,hit.Path[^1])) Apply66([(IHierarchySelectable)hit.Path[^1]]);
            tree66.UpdateLayout();
            current!.BringIntoView(new Rect(0,0,Math.Min(180,current.Bounds.Width),26));
            await Dispatcher.UIThread.InvokeAsync(()=>current.BringIntoView(new Rect(0,0,Math.Min(180,current.Bounds.Width),26)),DispatcherPriority.Loaded);
        }catch(Exception ex){ShowMessageDialog("Find Selected Object",[ex.Message]);}
    }
}
