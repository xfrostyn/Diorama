using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Diorama.Core.Filetypes.TEXTURES;
using Diorama.Editor;
using Diorama.Rendering;
using Diorama.UI.ViewModels;
namespace Diorama;
public partial class MainWindow {
 private async void Materials611(object? sender,RoutedEventArgs args){
  var scenes=sceneController.Scenes.ToArray();
  if(scenes.Length==0){sceneController.ShowMessageDialog("Materials",["Open a GHG or GSC first."]);return;}
  var geo=sceneController.SelectedGeometry;
  var current=geo?.Parent?.SceneOwner??sceneController.SelectedSceneObject?.ClipObject?.SceneOwner??scenes.Last();
  var win=new Window{Title="Materials and Cubemaps",Width=780,Height=660,MinWidth=590,MinHeight=480,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var column=new StackPanel{Spacing=10,Margin=new Thickness(18)};
  win.Content=new ScrollViewer{Content=column};
  StackPanel Row(){var r=new StackPanel{Orientation=Avalonia.Layout.Orientation.Horizontal,Spacing=10};column.Children.Add(r);return r;}
  TextBlock Label(string text)=>new(){Text=text,TextWrapping=Avalonia.Media.TextWrapping.Wrap,VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center};
  var top=Row();var sceneList=new ComboBox{Width=340,ItemsSource=scenes.Select(s=>s.Name).ToArray()};
  var lod=new ComboBox{Width=122};top.Children.Add(sceneList);top.Children.Add(lod);
  var link=new Button{Content="Link PC_SHADERS"};top.Children.Add(link);
  var baseOnly=new CheckBox{Content="Base body only",IsVisible=false};
  var visibility=Row();
  var showAll=new Button{Content="Show all parts (all LODs)"};
  visibility.Children.Add(showAll);visibility.Children.Add(baseOnly);
  var report=Label("");column.Children.Add(new ScrollViewer{MaxHeight=112,Content=report});
  var mat=Row();var mats=new ComboBox{Width=345};mat.Children.Add(mats);
  var maps=new ComboBox{Width=198};mat.Children.Add(maps);
  var first=Row();var flat=new TexturePreviewControl{Width=156,Height=156};var detail=Label("");detail.Width=370;first.Children.Add(flat);first.Children.Add(detail);
  var cuberow=Row();var cubes=new ComboBox{Width=305};cuberow.Children.Add(cubes);
  var open=new Button{Content="Load cubemap"};cuberow.Children.Add(open);
  var studio=new Button{Content="Reset to room"};cuberow.Children.Add(studio);
  var last=Row();var preview=new TexturePreviewControl{Width=200,Height=160};last.Children.Add(preview);
  var info=new StackPanel{Spacing=8,Width=330};last.Children.Add(info);
  var status=Label("");var force=new CheckBox{Content="Preview on all materials"};
  info.Children.Add(status);info.Children.Add(force);info.Children.Add(Label("Preview only. Game files stay unchanged."));
  var msg=Label("");column.Children.Add(msg);
  RenderTexture[] all=[];RenderTexture[] slots=[];int[] levels=[];bool updating=false;
  void ShowMat(){
   int i=mats.SelectedIndex;flat.Texture=null;detail.Text="";slots=[];maps.ItemsSource=null;
   if(i<0||i>=current.Materials.Count)return;
   var m=current.Materials[i];
   var pairs=new (string,RenderTexture?)[]{("Diffuse 0",m.Diffuse0),("Diffuse 1",m.Diffuse1),("Diffuse 2",m.Diffuse2),("Normal 0",m.Normal0),("Normal 1",m.Normal1),("Specular",m.Specular0),("Environment",m.EnvMap)}.Where(x=>x.Item2!=null).ToArray();
   slots=pairs.Select(x=>x.Item2!).ToArray();maps.ItemsSource=pairs.Select(x=>x.Item1).ToArray();
   if(slots.Length>0)maps.SelectedIndex=0;
   detail.Text=$"{m.Name}\nShader  {m.Shader}\nReflection  {m.Reflection}\n{slots.Length} assigned maps   ·   {current.Textures.Count} scene textures";
  }
  maps.SelectionChanged+=(_,_)=>flat.Texture=slots.ElementAtOrDefault(maps.SelectedIndex);
  mats.SelectionChanged+=(_,_)=>ShowMat();
  void ShowCube(){
   var c=all.ElementAtOrDefault(cubes.SelectedIndex);
   preview.Texture=c;current.ActiveCube611=c;force.IsEnabled=c!=null;
   studio.IsEnabled=current.Room617!=null;
   status.Text=c!=null&&c==current.Room617?"Default room   ·   256 × 256 per face":c==null?"No cubemap linked. Load a cubemap DDS or NXG_TEXTURES sheet.":$"{c.Name}   {c.Original.Width} × {c.Original.Height}\n{Path.GetFileName(current.CubeFile611)}";
  }
  void RefreshCubes(){
   updating=true;all=Resources611.Cubes(current).ToArray();
   cubes.ItemsSource=all.Select((c,i)=>$"{i}   {c.Name}").ToArray();
   cubes.SelectedIndex=all.Length==0?-1:Math.Max(0,Array.IndexOf(all,current.ActiveCube611));
   force.IsChecked=current.PreviewCube611;updating=false;ShowCube();
  }
  cubes.SelectionChanged+=(_,_)=>{if(!updating)ShowCube();};
  force.IsCheckedChanged+=(_,_)=>{if(!updating){current.PreviewCube611=force.IsChecked==true;if(current.PreviewCube611)RenderOptions.ShowEnvMap=true;}};
  showAll.Click+=(_,_)=>{
   if(updating||sceneList.SelectedIndex<0)return;
   updating=true;
   try{
    Resources611.ShowAll614(current);
   sceneController.RefreshParts618();
    baseOnly.IsChecked=false;
    lod.SelectedIndex=Array.IndexOf(levels,-1);
   }finally{updating=false;}
  };
  baseOnly.IsCheckedChanged+=(_,_)=>{
   if(updating||lod.SelectedIndex<0||current.BaseParts613==null)return;
   current.BaseOnly613=baseOnly.IsChecked==true;
   sceneController.RefreshParts618();
   Resources611.SetLod(current,levels[lod.SelectedIndex]);
  };
  lod.SelectionChanged+=(_,_)=>{if(!updating&&lod.SelectedIndex>=0)Resources611.SetLod(current,levels[lod.SelectedIndex]);};
  sceneList.SelectionChanged+=(_,_)=>{
   if(sceneList.SelectedIndex<0)return;
   updating=true;current=scenes[sceneList.SelectedIndex];report.Text=current.ShaderReport611;msg.Text="";
   baseOnly.IsVisible=current.BaseParts613!=null;baseOnly.IsChecked=current.BaseOnly613;
   var objs=current.Objects.OfType<EditorSceneObject>().Where(o=>o.SpecialObject?.LODGroup>=0).ToArray();
   levels=objs.Select(o=>o.SpecialObject.LODGroup).Distinct().Order().Append(-1).ToArray();
   lod.ItemsSource=levels.Select(i=>i<0?"All LODs":"LOD "+i).ToArray();lod.IsEnabled=levels.Length>1;showAll.IsVisible=objs.Length>0;
   var active=objs.Where(o=>o.IsActive).Select(o=>o.SpecialObject.LODGroup).Distinct().ToArray();
   lod.SelectedIndex=Array.IndexOf(levels,active.Length==1?active[0]:-1);
   mats.ItemsSource=current.Materials.Select(m=>$"{m.OriginalIndex}   {m.Name}").ToArray();
   if(current.Materials.Count>0)mats.SelectedIndex=Math.Max(0,current.Materials.IndexOf(geo?.Material));
   ShowMat();RefreshCubes();
  };
  async Task<string?> Pick(string title,string[] types){
   var picked=await win.StorageProvider.OpenFilePickerAsync(new(){Title=title,FileTypeFilter=[new FilePickerFileType(title){Patterns=types}]});
   return picked.FirstOrDefault()?.TryGetLocalPath();
  }
  link.Click+=async(_,_)=>{try{var p=await Pick("PC shaders",["*.PC_SHADERS","*.pc_shaders"]);if(p!=null)report.Text=current.ShaderReport611=Resources611.Report(current,p);}catch(Exception ex){msg.Text=ex.Message;}};
  void Load(string file){
   var target=current;msg.Text="Loading cubemap…";open.IsEnabled=studio.IsEnabled=false;
   RenderService.Current.Enqueue(()=>{
    try{
     var tex=Path.GetExtension(file).Equals(".dds",StringComparison.OrdinalIgnoreCase)
      ?new[]{NuTexture.ImportDds65(file,new(){Name=Path.GetFileNameWithoutExtension(file)})}
      :NxgTextures.Read(file)?.TextureSet?.Textures;
     var found=tex?.Where(t=>t.IsCubemap&&t.Data?.Length>0&&t.Width==t.Height).ToArray();
     if(found==null||found.Length==0)throw new InvalidDataException("No six-face cubemap found in this file.");
     var loaded=found.Select(RenderTexture.FromNuTexture).ToArray();
     Dispatcher.UIThread.Post(()=>{
      target.CubemapTextures=new(loaded);target.CubeFile611=file;target.ActiveCube611=loaded[0];
      if(current==target)RefreshCubes();msg.Text="";open.IsEnabled=studio.IsEnabled=true;
     });
    }catch(Exception ex){Dispatcher.UIThread.Post(()=>{msg.Text=ex.Message;open.IsEnabled=studio.IsEnabled=true;});}
   });
  }
  open.Click+=async(_,_)=>{try{var p=await Pick("Cubemap",["*.NXG_TEXTURES","*.nxg_textures","*.dds","*.DDS"]);if(p!=null)Load(p);}catch(Exception ex){msg.Text=ex.Message;}};
  studio.Click+=(_,_)=>{
   if(current.Room617==null)return;
   current.ActiveCube611=current.Room617;
   current.PreviewCube611=true;
   RenderOptions.ShowEnvMap=true;
   RefreshCubes();
  };
  sceneList.SelectedIndex=Math.Max(0,Array.IndexOf(scenes,current));
  await win.ShowDialog(this);
 }
}
