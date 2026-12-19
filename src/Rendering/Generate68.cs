using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Diorama.Core.Filetypes.GSC.Components;
using Diorama.Editor;
namespace Diorama.Rendering;

public partial class SceneController
{
    private async void Generate68(EditorGeometryObject[] selection){
        if(selection.Length==0)return;
        var scene=selection[0].Parent.SceneOwner;
        var original=selection.Select(g=>g.Mesh).ToArray();
        var progress=new TextBlock{Text="Unwrapping geometry…",TextWrapping=Avalonia.Media.TextWrapping.Wrap};
        var preview=new Image{Margin=new Thickness(0,10)};
        var apply=new Button{Content="Apply UVs",IsEnabled=false};
        var export=new Button{Content="Save PNG template",IsEnabled=false};
        var cancel=new Button{Content="Cancel"};
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,Children={export,cancel,apply},HorizontalAlignment=HorizontalAlignment.Right};
        var panel=new Grid{Margin=new Thickness(18),RowDefinitions=new RowDefinitions("Auto,*,Auto")};
        panel.Children.Add(progress);panel.Children.Add(preview);panel.Children.Add(buttons);Grid.SetRow(preview,1);Grid.SetRow(buttons,2);
        var dialog=new Window{Title="Generate UV Map",Width=570,Height=640,MinWidth=450,MinHeight=290,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
        using var cts=new CancellationTokenSource();
        Bitmap? image=null;bool running=false;
        dialog.Closing+=(_,e)=>{if(running)e.Cancel=true;};
        dialog.Closed+=(_,_)=>cts.Cancel();
        cancel.Click+=(_,_)=>dialog.Close();
        try{
            var closed=dialog.ShowDialog(MainWindow);
            try{
                var (atlas,png)=await Task.Run(async()=>{
                    var a=await UvAtlas68.Generate(original.Select(m=>m.OriginalMesh).ToArray(),cts.Token);
                    return (a,a.Template());
                });
                if(closed.IsCompleted)return;
                image=new Bitmap(new MemoryStream(png));preview.Source=image;
                progress.Text=$"{selection.Length} mesh(es) · {atlas.Charts} UV islands · 2048 × 2048 template\nApply replaces UV0. Existing textures stay assigned.";
                apply.IsEnabled=export.IsEnabled=true;
                export.Click+=async (_,_)=>{
                    try{
                        var file=await dialog.StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions{
                            Title="Save transparent UV template",SuggestedFileName="UV_Map.png",DefaultExtension="png",
                            FileTypeChoices=[new Avalonia.Platform.Storage.FilePickerFileType("PNG"){Patterns=["*.png"]}]});
                        if(file!=null){await using var stream=await file.OpenWriteAsync();stream.SetLength(0);await stream.WriteAsync(png);}
                    }catch(Exception ex){progress.Text=ex.Message;}
                };
                apply.Click+=async (_,_)=>{
                    running=true;apply.IsEnabled=cancel.IsEnabled=export.IsEnabled=false;
                    try{
                        var uploaded=new TaskCompletionSource<RenderMesh[]>(TaskCreationOptions.RunContinuationsAsynchronously);
                        RenderService.Current.Enqueue(()=>{
                            try{uploaded.SetResult(atlas.Meshes.Select(m=>Upload68(scene,m)).ToArray());}
                            catch(Exception ex){uploaded.SetException(ex);}
                        });
                        var meshes=await uploaded.Task;
                        if(!Scenes.Contains(scene)||selection.Where((g,i)=>g.Mesh!=original[i]).Any())throw new InvalidOperationException("Selection changed. Generate the map again.");
                        var change=new UvChange68(scene,selection,meshes);
                        change.Set(true);
                        HistoryV6.Record(()=>change.Set(false),()=>change.Set(true));
                        running=false;dialog.Close();
                    }catch(Exception ex){running=false;progress.Text=ex.Message;cancel.IsEnabled=export.IsEnabled=true;}
                };
            }catch(Exception ex){if(!closed.IsCompleted)progress.Text="UVs unchanged. "+ex.Message;}
            await closed;
        }catch(Exception ex){ShowMessageDialog("Generate UV Map",[ex.Message]);}
        finally{image?.Dispose();}
    }
    static RenderMesh Upload68(EditorScene scene,NuRenderMesh mesh){
        var buffers=mesh.VertexBuffers.Select(v=>{var vb=RenderVertexBuffer.FromBuffer(v);vb.Finalise();return vb;}).ToArray();
        var indices=RenderIndicesBuffer.FromBuffer(mesh.Indices);indices.Finalise();
        return new RenderMesh(buffers,indices){OriginalMesh=mesh,VerticesCount=(int)mesh.VerticesCount,IndicesCount=(int)mesh.IndicesCount};
    }
}
public sealed class UvChange68
{
    readonly NuMeshSceneBlock block;
    readonly NuRenderMesh[] before,after;
    readonly List<Action<bool>> updates=new();
    public UvChange68(EditorScene scene,EditorGeometryObject[] items,RenderMesh[] replacements){
        var d=scene.OriginalScene.DisplayScene;block=scene.OriginalScene.MeshSceneBlock;
        before=block.Meshes;
        if(scene.OriginalScene.CharacterData?.Count>0 && items.Length==1 && d.Version<0x22){
            var part=items[0];var prior=part.Mesh;var replacement=replacements[0];
            var index=part.Original.OldGeometryIndex;var cmd=d.DisplayItems[index];
            // Keep the original stream owner when other face parts reference offsets into it.
            var owner=prior.OriginalMesh;
            bool sharedOwner=owner.VertexBuffers.Where((vb,k)=>owner.VertexBufferOffsets[k]==0 &&
                !replacement.OriginalMesh.VertexBuffers.Contains(vb)).Any(vb=>before.Any(other=>
                    other!=owner && other.VertexBuffers.Where((v,j)=>v==vb && other.VertexBufferOffsets[j]>0).Any()));
            if(!sharedOwner && cmd.Command==DisplayCommand.Mesh && before[cmd.Index]==prior.OriginalMesh &&
               d.DisplayItems.Count(c=>c.Command==DisplayCommand.Mesh && c.Index==cmd.Index)==1 &&
               d.ClipObjects.Sum(c=>c.Elements.Count(e=>e.OldGeometryIndex==index))==1){
                after=before.ToArray();after[cmd.Index]=replacement.OriginalMesh;
                updates.Add(on=>part.Mesh=on?replacement:prior);
                return;
            }
        }
        if(before.Length+items.Length>short.MaxValue)throw new InvalidOperationException("Mesh table is full.");
        after=[..before,..replacements.Select(m=>m.OriginalMesh)];
        var ids=new HashSet<int>();
        for(int i=0;i<items.Length;i++){
            var g=items[i];var old=g.Mesh;var next=replacements[i];var id=checked((short)(before.Length+i));
            if(d.Version<0x22){
                var idx=g.Original.OldGeometryIndex;
                var command=d.DisplayItems[idx];
                if(command.Command!=DisplayCommand.Mesh || !ids.Add(idx) || d.ClipObjects.Sum(c=>c.Elements.Count(e=>e.OldGeometryIndex==idx))!=1)
                    throw new InvalidOperationException("Shared legacy command. Copy the object first and edit the copy.");
                var oldId=command.Index;
                updates.Add(on=>command.Index=on?(uint)id:oldId);
            }else{
                var oldId=g.Original.MeshIndex;
                updates.Add(on=>g.Original.MeshIndex=on?id:oldId);
            }
            updates.Add(on=>g.Mesh=on?next:old);
        }
    }
    public void Set(bool on){
        block.Meshes=on?after:before;
        foreach(var update in updates)update(on);
    }
}
