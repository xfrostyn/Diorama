using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Platform.Storage;
using Diorama.Editor;
using Diorama.Rendering;
using Diorama.UI.ViewModels;
using OpenTK.Graphics.OpenGL4;
namespace Diorama;

public class VertexPanel622 : ScrollViewer
{
    readonly CheckBox preview=new(){Content="Preview vertex colors only"};
    readonly ColorPicker picker=new(){Color=Colors.White,IsAlphaEnabled=true};
    readonly NumericUpDown percent=new(){Minimum=0,Maximum=100,Increment=1,Value=100,Width=105,FormatString="0"};
    bool alphaEdited;
    readonly TextBox hex=new(){Text="#FFFFFF",MaxLength=7,Width=110};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    readonly StackPanel body=new(){Spacing=8,Margin=new Thickness(7)};
    EditorGeometryObject? target;
    bool busy,updating;
    static StackPanel Row(params Control[] children){
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=8};
        foreach(var c in children)row.Children.Add(c);
        return row;
    }
    public VertexPanel622(){
        Content=body;
        var file=new Button{Content="Choose Image",HorizontalAlignment=HorizontalAlignment.Left};
        var fill=new Button{Content="Fill"};
        var tint=new Button{Content="Tint"};
        body.Children.Add(file);
        body.Children.Add(new Separator());
        body.Children.Add(new TextBlock{Text="Change color",FontWeight=FontWeight.Bold});
        body.Children.Add(Row(picker,hex,fill,tint));
        body.Children.Add(Row(new TextBlock{Text="Opacity (%)",VerticalAlignment=VerticalAlignment.Center},percent));
        body.Children.Add(preview);
        body.Children.Add(status);
        picker.ColorChanged+=(_,e)=>{
            if(updating)return;
            updating=true;
            hex.Text=$"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";
            if(e.OldColor.A!=e.NewColor.A){
                alphaEdited=true;percent.Value=Math.Round(e.NewColor.A*100m/255);
            }
            updating=false;
        };
        percent.ValueChanged+=(_,_)=>{
            if(updating||percent.Value is not decimal value)return;
            updating=true;alphaEdited=true;
            var c=picker.Color;
            picker.Color=Color.FromArgb((byte)Math.Round(Math.Clamp(value,0,100)*255/100),c.R,c.G,c.B);
            updating=false;
        };
        hex.TextChanged+=(_,_)=>{
            if(!updating&&Parse(out var c)){updating=true;picker.Color=Color.FromArgb(picker.Color.A,c.R,c.G,c.B);updating=false;}
        };
        AttachedToVisualTree+=(_,_)=>Refresh();
        DetachedFromVisualTree+=(_,_)=>{if(target!=null)target.VertexPreview622=false;};
        DataContextChanged+=(_,_)=>{if(this.IsAttachedToVisualTree())Refresh();};
        preview.IsCheckedChanged+=(_,_)=>{if(target!=null)target.VertexPreview622=preview.IsChecked==true;};

        fill.Click+=(_,_)=>Apply(false);
        tint.Click+=(_,_)=>Apply(false,true);
        file.Click+=async (_,_)=>{
            var g=target;
            try{
                var files=await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{
                    Title="Bake image onto selected geometry",AllowMultiple=false,FileTypeFilter=[new FilePickerFileType("Texture"){Patterns=["*.png","*.jpg","*.jpeg","*.dds"]}]});
                if(files.FirstOrDefault()?.TryGetLocalPath() is string path && target==g)Apply(true,false,path);
            }catch(Exception ex){status.Text=ex.Message;}
        };
        DragDrop.SetAllowDrop(this,true);
        AddHandler(DragDrop.DragOverEvent,(_,e)=>{e.DragEffects=DragDropEffects.Copy;e.Handled=true;});
        AddHandler(DragDrop.DropEvent,(_,e)=>{
            e.Handled=true;
            if(e.Data.GetFiles()?.FirstOrDefault()?.TryGetLocalPath() is string path)Apply(true,false,path);
        });
    }
    bool Parse(out Color c){
        c=Colors.White;
        var s=hex.Text?.Trim().TrimStart('#');
        return s?.Length==6 && Color.TryParse("#"+s,out c);
    }
    void Refresh(){
        var g=DataContext as EditorGeometryObject;
        if(target!=g){
            if(target!=null)target.VertexPreview622=false;
            target=g;preview.IsChecked=false;
            updating=true;alphaEdited=false;
            var a=Vertex622.UniformAlpha624(g?.Mesh?.OriginalMesh)??255;
            var c=picker.Color;
            picker.Color=Color.FromArgb(a,c.R,c.G,c.B);
            percent.Value=Math.Round(a*100m/255);updating=false;
        }
        if(g==null)return;
        g.VertexPreview622=preview.IsChecked==true;
        status.Text=g.Transparent624?"Transparent materials always display at 50%.":"";
    }
    public void Send(EditorGeometryObject? g,RenderTexture? tex,int set){
        if(!this.IsAttachedToVisualTree() || g==null || DataContext!=g)return;
        Refresh();
        Apply(true,texture:tex,slot:set);
    }
    async void Apply(bool bake,bool tint=false,string? path=null,RenderTexture? texture=null,int? slot=null){
        if(busy || target==null)return;
        var g=target;
        var controller=(this.FindAncestorOfType<InspectorPanel>()?.DataContext as InspectorPanelViewModel)?.Controller;
        if(controller==null || controller.SelectedGeometry!=g){status.Text="Select a geometry object first.";return;}
        var src=g.Mesh;
        int set=Math.Clamp(slot??g.Material?.Diffuse0UVSet??0,0,3);
        if(slot==null && set!=0){
            var wanted=set<2?"uvSet01":"uvSet2";
            if(!src.OriginalMesh.VertexBuffers.Any(v=>v.Definitions.Any(d=>d.Variable.ToString()==wanted &&
                (set%2==0||d.Type.ToString().StartsWith("vec4")))))set=0;
        }
        byte? opacity=!bake && alphaEdited ? picker.Color.A:null;
        if(bake&&path==null&&texture==null){status.Text="Choose a texture first.";return;}
        if(!Parse(out var color)&&!bake){status.Text="Use six hex digits, for example #FF5C00.";return;}
        busy=true;body.IsEnabled=false;status.Text="Applying colors…";
        try{
            var ready=new TaskCompletionSource<RenderMesh>(TaskCreationOptions.RunContinuationsAsynchronously);
            RenderService.Current.Enqueue(()=>{
                try{
                    var image=!bake?null:path!=null?Pixels622.Load(path):Pixels622.Read(texture!);
                    var mesh=Vertex622.Paint(src.OriginalMesh,image,set,false,color.R,color.G,color.B,tint,opacity);
                    ready.SetResult(Vertex622.Upload(mesh));
                }catch(Exception ex){ready.SetException(ex);}
            });
            var result=await ready.Task;
            if(target!=g || controller.SelectedGeometry!=g || g.Mesh!=src || !controller.Scenes.Contains(g.Parent.SceneOwner) || !this.IsAttachedToVisualTree())return;
            InspectorPanelViewModel.ApplyReplacement615(g,result,controller.HistoryV6);
            g.VertexPreview622=preview.IsChecked==true;
            status.Text=g.Transparent624?"Transparent materials always display at 50%.":$"{result.VerticesCount:N0} vertices updated. Ctrl+Z to undo.";
        }catch(Exception ex){if(g==target)status.Text=ex.Message;}
        finally{busy=false;body.IsEnabled=true;}
    }
}
