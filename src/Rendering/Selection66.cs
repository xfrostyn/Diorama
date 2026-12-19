using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Diorama.Editor;
using OpenTK.Mathematics;
namespace Diorama.Rendering;

public partial class SceneController
{
    private Copy66? clipboard66;
    private IHierarchySelectable[] rows66=[];
    private bool syncing66;
    private TreeView? tree66;
    internal EditorGeometryObject[] Targets66=[];
    internal bool CanBuildSelected636=>!Builder.Show && rows66.Length>=2 && Targets66.Length>=2 &&
        rows66.Distinct().Count(r=>r is not EditorGeometryObject g || !rows66.Contains(g.Parent.Parent))>=2;
    internal int Count66=>rows66.Length;
    internal void Attach66(TreeView tree){
        tree66=tree;
        tree.SelectionChanged+=(_,_)=>{
            if(syncing66||tree!=tree66)return;
            var rows=tree.SelectedItems.OfType<IHierarchySelectable>().ToArray();
            Apply66(rows,false);
        };
    }
    internal static bool Valid66(object? item)=>item is EditorSceneObject or EditorGeometryObject;
    internal void Apply66(IHierarchySelectable[] rows,bool updateTree=true){
        if(tree66!=null&&!Avalonia.Threading.Dispatcher.UIThread.CheckAccess()){
            Avalonia.Threading.Dispatcher.UIThread.Post(()=>Apply66(rows,updateTree));return;
        }
        if(syncing66)return;
        DismissMenu69();
        syncing66=true;
        try{
            var last=rows.LastOrDefault();
            var scene=last==null?null:Copy66.Parts(last).FirstOrDefault()?.Parent.SceneOwner;
            if(rows.Length>1 && (scene==null || rows.Any(r=>!Valid66(r)||Copy66.Parts(r).FirstOrDefault()?.Parent.SceneOwner!=scene))){
                rows=last==null?[]:[last];updateTree=true;
            }
            rows66=rows.Where(Valid66).ToArray();
            Targets66=rows66.SelectMany(Copy66.Parts).Distinct().ToArray();
            SelectedHierarchyObject=last;
            OnPropertyChanged(nameof(CanBuildSelected636));
            if(updateTree && tree66!=null){
                tree66.SelectedItems.Clear();
                foreach(var row in rows)tree66.SelectedItems.Add(row);
            }
        }finally{syncing66=false;}
    }
    internal void Pick66(IHierarchySelectable? row,bool ctrl){
        if(ctrl && Valid66(row)){
            if(row is EditorGeometryObject g && rows66.Any(x=>x is EditorSceneObject) && g.Parent.Parent!=null)row=g.Parent.Parent;
            Apply66(rows66.Contains(row)?rows66.Where(x=>x!=row).ToArray():[..rows66,row!]);
        }else if(!ctrl)Apply66(row==null?[]:[row]);
    }
    internal void ClearCopy66()=>clipboard66=null;
    internal void CopySelection66(){
        clipboard66=null;
        if(rows66.Length==0||Targets66.Length==0)return;
        try{clipboard66=new Copy66(Targets66[0].Parent.SceneOwner,rows66);}
        catch(Exception ex){ShowMessageDialog("Cannot copy",new[]{ex.Message});}
    }
    private ContextMenu? activeMenu69;
    internal void DismissMenu69(){
        var menu=activeMenu69;
        activeMenu69=null;
        if(menu?.IsOpen==true)menu.Close();
    }
    internal void WatchMenu69(Window owner){
        owner.AddHandler(InputElement.PointerPressedEvent,(_,e)=>{
            if(activeMenu69==null)return;
            if(e.Source is Control c && (c==activeMenu69 || c.FindAncestorOfType<ContextMenu>()==activeMenu69))return;
            DismissMenu69();
        },Avalonia.Interactivity.RoutingStrategies.Tunnel,true);
        owner.AddHandler(InputElement.KeyDownEvent,(_,e)=>{
            if(e.Key==Key.Escape && activeMenu69!=null){DismissMenu69();e.Handled=true;}
        },Avalonia.Interactivity.RoutingStrategies.Tunnel,true);
        owner.Deactivated+=(_,_)=>DismissMenu69();
        owner.Closed+=(_,_)=>DismissMenu69();
    }
    internal void Menu66(TreeViewItem host,IHierarchySelectable row){
        DismissMenu69();
        if(!Valid66(row)||!ReferenceEquals(host.DataContext,row))return;
        if(!rows66.Contains(row))Apply66([row]);
        if(rows66.Length==0)return;
        var menu=new ContextMenu();
        var item=new MenuItem{Header="Copy"};
        item.Click+=(_,_)=>{DismissMenu69();CopySelection66();};
        menu.Items.Add(item);
        var uv=new MenuItem{Header="Generate UV Map",IsEnabled=Targets66.Length>0};
        var selected=Targets66.ToArray();
        uv.Click+=(_,_)=>{DismissMenu69();Avalonia.Threading.Dispatcher.UIThread.Post(()=>Generate68(selected));};
        activeMenu69=menu;
        menu.Closed+=(_,_)=>{if(activeMenu69==menu)activeMenu69=null;};
        menu.Items.Add(uv);menu.Open(host);
    }
    internal void Paste66(){
        var data=clipboard66;
        if(data==null)return;
        var scene=data.Scene;
        if(!Scenes.Contains(scene)){clipboard66=null;return;}
        if((Targets66.Length>0&&Targets66[0].Parent.SceneOwner!=scene) ||
            (tree66?.SelectedItem is EditorScene other && other!=scene) || (tree66?.SelectedItem is EditorHierarchyGroup grp && grp.TargetScene!=scene)){
            ShowMessageDialog("Paste",new[]{"Select the original scene. Mesh and texture references belong to that scene."});return;
        }
        EditorV6ObjectOperations.State? before=null;
        try{
            before=new(scene);
            var items=data.Paste();
            var after=new EditorV6ObjectOperations.State(scene);
            var previous=rows66;
            HistoryV6.Record(()=>{before.Restore();Apply66(previous);},()=>{after.Restore();Apply66(items);});
            Apply66(items);
        }catch(Exception ex){before?.Restore();ShowMessageDialog("Cannot paste",new[]{ex.Message});}
    }
    private void Nudge66(IHierarchySelectable? row,Vector3 delta){
        if(row==null)return;
        var items=(rows66.Contains(row)?Targets66:Copy66.Parts(row)).Where(g=>g.CanEditTransform).ToArray();
        var start=items.Select(g=>g.Position).ToArray();
        void Offset(Vector3 d){for(int i=0;i<items.Length;i++)items[i].Position=start[i]+d;}
        Offset(delta);
        HistoryV6.Record(()=>Offset(Vector3.Zero),()=>Offset(delta));
    }
}
