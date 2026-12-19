using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Diorama.Editor;
namespace Diorama;

public partial class MainWindow
{
    private bool building621;
    private void BuildDno621(object? sender,RoutedEventArgs args)=>Build636(sender,false);
    private void BuildSelected636(object? sender,RoutedEventArgs args)=>Build636(sender,true);
    private async void Build636(object? sender,bool selected)
    {
        if(building621)return;
        building621=true;
        var menu=sender as MenuItem;
        if(menu!=null)menu.IsEnabled=false;
        try {
            if(selected&&!sceneController.CanBuildSelected636)return;
            var parts=selected?sceneController.Targets66.ToArray():Array.Empty<EditorGeometryObject>();
            var scenes=selected?parts.Select(g=>g.Parent.SceneOwner).Distinct().ToArray():sceneController.Scenes.ToArray();
            if(selected&&scenes.Any(s=>!sceneController.Scenes.Contains(s)))throw new InvalidOperationException("Selection no longer belongs to an open scene.");
            var subset=selected?Dno621.Selected636(parts):null;
            if(scenes.Length==0)throw new InvalidOperationException("Open a GSC or GHG first.");
            var stem=Path.GetFileNameWithoutExtension(scenes[0].Name)??"Terrain";
            if(stem.EndsWith("_DX11",StringComparison.OrdinalIgnoreCase))stem=stem[..^5];
            var file=await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions{
                Title=selected?"Build DNO from selected objects":$"Build DNO — all shapes in {scenes.Length} open scene(s)",
                SuggestedFileName=(scenes.Length==1?stem:"Combined")+(selected?"_Selected":"")+".DNO",
                DefaultExtension="DNO",ShowOverwritePrompt=true,
                FileTypeChoices=[new FilePickerFileType("LCU terrain collision"){Patterns=["*.DNO"]}]
            });
            if(file==null)return;
            var path=file.TryGetLocalPath()??throw new IOException("Choose a local folder.");
            if(!Path.GetExtension(path).Equals(".DNO",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose a file ending in .DNO.");
            var inputs=subset??Dno621.Snapshot(scenes);
            var result=await Task.Run(()=>Dno621.Export(inputs,path));
            Console.WriteLine($"Built {path} from {inputs.Length} geometry entries, {result} collision faces.");
        }catch(Exception ex){sceneController.ShowMessageDialog("Could not build DNO",[ex.Message]);}
        finally{building621=false;if(menu!=null)menu.IsEnabled=true;}
    }
}
