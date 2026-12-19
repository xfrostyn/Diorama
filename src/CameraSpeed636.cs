using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
namespace Diorama;
public partial class MainWindow{
    string speedTitle636="";
    void Install636(){
        speedTitle636=Title??"Diorama";
        MainViewport.SpeedChanged636=multiplier=>Title=$"{speedTitle636}   ·   Camera {multiplier:0.###}×";
        if(OperatingSystem.IsWindows()){
            Win32Properties.AddWndProcHookCallback(this,SpeedWheel636);
            Closed+=(_,_)=>Win32Properties.RemoveWndProcHookCallback(this,SpeedWheel636);
        }
        AddHandler(KeyDownEvent,(_,e)=>{
            if(e.Handled||e.Key is not (Key.Up or Key.Down)||!Scene634.IsVisible)return;
            if((e.KeyModifiers&~KeyModifiers.Shift)!=0)return;
            // Keep normal arrow navigation in text fields, lists, menu panels and sliders.
            if(!MainViewport.Looking636&&e.Source is Control c && c!=this && c!=MainViewport &&
                c.GetSelfAndVisualAncestors().Any(v=>v is TextBox or ListBox or TreeView or ComboBox or Slider or MenuItem or NumericUpDown or TabControl))return;
            MainViewport.SpeedStep636(e.Key==Key.Up?1:-1);
            e.Handled=true;
        },Avalonia.Interactivity.RoutingStrategies.Tunnel);
        sceneController.PropertyChanged+=(_,e)=>{
            if(e.PropertyName==nameof(sceneController.CanBuildSelected636))Refresh636();
        };
        Collision634.PropertyChanged+=(_,e)=>{if(e.Property.Name=="IsVisible")Refresh636();};
        Refresh636();
    }
    void Refresh636(){
        if(!Avalonia.Threading.Dispatcher.UIThread.CheckAccess()){Avalonia.Threading.Dispatcher.UIThread.Post(Refresh636);return;}
        SelectedDno636.IsVisible=!Collision634.IsVisible&&sceneController.CanBuildSelected636;
    }
    nint SpeedWheel636(nint hwnd,uint msg,nint wp,nint lp,ref bool handled){
        if(!handled&&msg==0x020A&&Scene634.IsVisible&&MainViewport.Wheel636(wp))handled=true;
        return 0;
    }
}
