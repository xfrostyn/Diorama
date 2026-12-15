using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Diorama.Rendering;
using Diorama.UI.Controls;
namespace Diorama;
public partial class MainWindow
{
    private void Brightness67(object? sender,RoutedEventArgs e){
        if(sender is MenuItem item && int.TryParse(item.Tag?.ToString(),out int percent)){
            ViewportNewControl.CameraBrightnessV6=percent/100f;
            CameraMenu67.Header=$"Camera lighting · {percent}%";
        }
    }
    private async void Find67(object? sender,RoutedEventArgs e)
        => await sceneController.Reveal67(sceneController.SelectedPath67(),true);
    private async void Search67(object? sender,RoutedEventArgs e){
        var entries=sceneController.ObjectIndex67().ToArray();
        var dialog=new Window{Title="Search objects",Width=610,Height=470,MinWidth=375,MinHeight=260,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var query=new TextBox{Watermark="Type part of an object or file name…"};
        var results=new ListBox();
        var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center};
        var open=new Button{Content="Show in hierarchy",HorizontalAlignment=HorizontalAlignment.Right};
        var grid=new Grid{RowDefinitions=new RowDefinitions("Auto,*,Auto"),Margin=new Thickness(16)};
        results.Margin=new Thickness(0,12);
        grid.Children.Add(query);grid.Children.Add(results);grid.Children.Add(count);grid.Children.Add(open);
        Grid.SetRow(results,1);Grid.SetRow(count,2);Grid.SetRow(open,2);
        dialog.Content=grid;
        void Filter(){
            string term=query.Text?.Trim()??"";
            var filtered=entries.Where(x=>x.Label.Contains(term,StringComparison.OrdinalIgnoreCase)).OrderByDescending(x=>x.Label.StartsWith(term,StringComparison.OrdinalIgnoreCase)).ToArray();
            results.ItemsSource=filtered;
            results.SelectedIndex=filtered.Length>0?0:-1;
            open.IsEnabled=filtered.Length>0;
            count.Text=entries.Length==0?"Open a GSC or GHG first":filtered.Length==0?"No matches":$"{filtered.Length:N0} matches";
        }
        void Choose(){if(results.SelectedItem is ObjectResult67 hit)dialog.Close(hit);}
        query.TextChanged+=(_,_)=>Filter();open.Click+=(_,_)=>Choose();
        results.DoubleTapped+=(_,_)=>Choose();
        dialog.AddHandler(KeyDownEvent,(_,k)=>{
            if(k.Key==Key.Enter){k.Handled=true;Choose();}
            else if(k.Key==Key.Escape){k.Handled=true;dialog.Close();}
            else if(query.IsFocused && results.ItemCount>0 && k.Key is Key.Down or Key.Up){
                results.SelectedIndex=Math.Clamp(results.SelectedIndex+(k.Key==Key.Down?1:-1),0,results.ItemCount-1);
                results.ScrollIntoView(results.SelectedIndex);k.Handled=true;
            }
        },RoutingStrategies.Tunnel);
        dialog.Opened+=(_,_)=>query.Focus();Filter();
        var selected=await dialog.ShowDialog<ObjectResult67?>(this);
        if(selected!=null)await sceneController.Reveal67(selected);
    }
}
