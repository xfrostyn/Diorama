using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Diorama.Editor;
namespace Diorama;

public partial class MainWindow{
    string? indexed637;
    Catalog625? index637;
    async void BuildGizmo637(object? sender,RoutedEventArgs e)=>await Start625(null,true);
    async void ChangeBuilder637(object? sender,RoutedEventArgs e){
        if(opening625)return;
        opening625=true;
        try{
            await Index637(true);
        }catch(Exception ex){sceneController.ShowMessageDialog("Builder directory",[ex.Message]);}
        finally{opening625=false;}
    }
    async Task<bool> Index637(bool choose){
        var root=AppSettings.Settings.Builder626;
        if(choose||!Directory.Exists(root)){
            var folder=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions{
                Title=choose?"Change Builder directory":"Please Locate Your Builder Folder In LEVELS",
                AllowMultiple=false,
                SuggestedStartLocation=Directory.Exists(root)?await StorageProvider.TryGetFolderFromPathAsync(root):null});
            if(folder.FirstOrDefault()?.TryGetLocalPath() is not string selected)return false;
            root=selected;
        }
        if(!choose&&index637!=null&&indexed637==root)return true;
        return await ApplyBuilder638(root);
    }
    internal async Task<bool> ApplyBuilder638(string root){
        AppSettings.RememberBuilder(root);
        return await RefreshBuilder638();
    }
    internal async Task<bool> RefreshBuilder638(){
        var root=AppSettings.Settings.Builder626;
        var old=Title;
        try{
            ToolTip.SetTip(Directory637,root);
            if(root.Length>0){
                Title="Builder folder saved • Indexing Builder GSC strings…";
                try{
                    var next=await Task.Run(()=>Catalog625.Scan(root));
                    if(root!=AppSettings.Settings.Builder626)return false;
                    UseBuilder637(root,next);
                    return true;
                }catch(Exception ex){
                    if(root!=AppSettings.Settings.Builder626)return false;
                    sceneController.ShowMessageDialog("Builder folder saved",[
                        root,"Could not load the Builder catalogue. "+ex.Message,
                        "Use Gizmo > Change Builder Directory to choose another folder."]);
                }
            }
            indexed637=null;index637=null;
            toolbox?.ReplaceBuilder637(new Catalog625());
            return false;
        }finally{Title=old;}
    }
    void UseBuilder637(string root,Catalog625 next){
        index637=next;indexed637=root;
        ToolTip.SetTip(Directory637,$"{root} • {next.Files.Count} GSCs");
        toolbox?.ReplaceBuilder637(next);
    }
    async Task Start625(string? path,bool build=false){
        if(opening625)return;
        opening625=true;
        try{
            if(!await Index637(false))return;
            if(toolbox==null){
                toolbox=new Toolbox625(this,MainViewport,sceneController,index637!);
                Tools625.Content=toolbox;
            }
            if(build&&!await toolbox.Build637())return;
            session633?.Hide();
            Tools625.IsVisible=Arrow625.IsVisible=true;Arrow625.Content="▶";
            if(!build)await toolbox.LoadLevel(path);
        }catch(Exception ex){sceneController.ShowMessageDialog("Gizmo",[ex.Message]);}
        finally{opening625=false;}
    }
}

public sealed partial class Toolbox625{
    void Categories637(){
        foreach(var pair in extra)if(catalog.Files.TryGetValue(pair.Key,out var f))
            foreach(var key in pair.Value)
                if(!catalog.Tools.Any(x=>x.Category==pair.Key&&x.Key==key))
                    catalog.Tools.Add(new(pair.Key,key,f,null,[key]));
        category.ItemsSource=new[]{"All Categories","All Objects","This level"}
            .Concat(catalog.Tools.Select(t=>t.Category).Concat(catalog.Files.Keys).Distinct().Order()).ToArray();
        category.SelectedIndex=0;
    }
    void LocalTools637(){
        resolved.Clear();local.Clear();
        foreach(var o in doc.Items.DistinctBy(o=>o.Key)){
            var tool=catalog.Resolve(o);
            local.Add(new("This level",o.Key,tool?.Source??path??"",o,tool?.Links??[]));
            resolved[o.Key]=tool;
        }
    }
    internal void ReplaceBuilder637(Catalog625 next){
        int selection=placed.SelectedIndex;
        overlay.End626(true);CancelDrag();generation++;
        models.Clear();catalog=next;
        LocalTools637();search.Text="";Categories637();Filter();
        if(path!=null)Refresh(selection);
        summary.Text=$"Builder directory updated • {catalog.Files.Count} GSCs • {catalog.Names:N0} strings";
    }
    static string Name637(string? levelPath){
        string stem=Path.GetFileNameWithoutExtension(levelPath)??"";
        if(stem.EndsWith("_DX11",StringComparison.OrdinalIgnoreCase))stem=stem[..^5];
        return (stem.Length==0?"New_Level":stem)+".GIZ";
    }
    internal async Task<bool> Build637(){
        var active=sc.Level625;
        bool copy=false;
        if(path!=null&&level==active){
            var dialog=new Window{Title="Build Gizmo",Width=420,Height=145,CanResize=false,WindowStartupLocation=WindowStartupLocation.CenterOwner};
            dialog.Content=new StackPanel{Margin=new Thickness(14),Spacing=12,Children={
                new TextBlock{Text="What should the new GIZ contain?"},
                Row(Btn("Empty level",()=>dialog.Close(1)),Btn("Current placements",()=>dialog.Close(2)),Btn("Cancel",()=>dialog.Close(0)))}};
            int choice=await dialog.ShowDialog<int>(owner);
            if(choice==0)return false;
            copy=choice==2;
        }
        var scenePath=active?.OriginalScene?.Path;
        var dir=Path.GetDirectoryName(scenePath);
        var output=await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{
            Title="Build Gizmo",DefaultExtension="GIZ",ShowOverwritePrompt=true,
            SuggestedStartLocation=Directory.Exists(dir)?await owner.StorageProvider.TryGetFolderFromPathAsync(dir):null,
            SuggestedFileName=copy?Path.GetFileNameWithoutExtension(path)+"_Copy.GIZ":Name637(scenePath),
            FileTypeChoices=[new FilePickerFileType("Level gizmos"){Patterns=["*.GIZ"]}]});
        if(output?.TryGetLocalPath() is not string dest)return false;
        if(!copy&&dirty&&await Ask("Discard unsaved GIZ changes and start empty?","Discard",false)==null)return false;
        BuildFile637(dest,copy);
        return true;
    }
    internal void BuildFile637(string dest,bool copy){
        if(!dest.EndsWith(".GIZ",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a .GIZ filename.");
        if(overlay.Moving626)throw new InvalidOperationException("Finish moving the object before building.");
        if(copy&&path==null)throw new InvalidOperationException("Open a GIZ to copy placements.");
        var next=copy?doc:new Giz625();
        Backups630.Keep(dest);
        next.Save(dest);
        var verified=Giz625.Open(dest);
        if(copy){
            Local627(true);path=dest;dirty=false;show.IsChecked=true;Refresh(placed.SelectedIndex);
        }else Activate637(verified,dest,sc.Level625);
        summary.Text=copy?"Built "+Path.GetFileName(dest):"Empty GIZ ready. Drag an object onto the level, then use Save GIZ As.";
    }
}
