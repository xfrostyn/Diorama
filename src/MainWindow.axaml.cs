using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.VisualTree;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using BrickVault;
using BrickVault.Types;
using Diorama.Core.Filetypes.TEXTURES;
using Diorama.Core.IO;
using Diorama.Rendering;
using Diorama.UI.Controls;
using Diorama.UI.ViewModels;

namespace Diorama
{
    public partial class MainWindow : Window
    {
        private SceneController sceneController;
        
        private ViewportNewControl MainViewport;
        private SceneHierarchy Hierarchy;
        private InspectorPanel Inspector;
        //private InspectorPanel Geometry;

        internal void DismissObjectMenu69()=>sceneController?.DismissMenu69();
        public MainWindow()
        {
            InitializeComponent();

            AppSettings.Initialize();

            var renderService = new RenderService();

            var viewportRenderer = new ViewportRenderer();
            sceneController = new SceneController(viewportRenderer, this);
            Init633();
            sceneController.WatchMenu69(this);
            viewportRenderer.Controller = sceneController;

            MainViewport = new ViewportNewControl(sceneController);
            ViewportHost.Content = MainViewport;

            Hierarchy = new SceneHierarchy(sceneController);
            HierarchyHost.Content = Hierarchy;
            AddHandler(KeyDownEvent,(_,e)=>{
                if(sceneController.Builder.Show){
                    if(e.Source is TextBox || (e.Source is Control ctrl && ctrl.FindAncestorOfType<TextBox>()!=null))return;
                    if(e.KeyModifiers==KeyModifiers.Control&&e.Key==Key.Z){toolbox?.Undo();e.Handled=true;return;}
                    if(e.Key==Key.Delete||e.KeyModifiers.HasFlag(KeyModifiers.Control)&&e.Key is Key.C or Key.V or Key.M or Key.D or Key.Y or Key.Z){e.Handled=true;return;}
                }
                if(e.Key==Key.M && e.KeyModifiers==KeyModifiers.Control){e.Handled=true;Materials611(this,e);return;}
                if(e.Key==Key.F && (e.KeyModifiers==KeyModifiers.Control || e.KeyModifiers==(KeyModifiers.Control|KeyModifiers.Shift))){
                    e.Handled=true;
                    if(e.KeyModifiers.HasFlag(KeyModifiers.Shift))Find67(this,e);else Search67(this,e);
                    return;
                }
                if(e.KeyModifiers!=KeyModifiers.Control || e.Key is not (Key.C or Key.V))return;
                if(e.Source is TextBox || (e.Source is Control c && c.FindAncestorOfType<TextBox>()!=null)){if(e.Key==Key.C)sceneController.ClearCopy66();return;}
                if(e.Key==Key.C)sceneController.CopySelection66();else sceneController.Paste66();
                e.Handled=true;
            },Avalonia.Interactivity.RoutingStrategies.Tunnel);

            //InspectorHost.Content = new TexturePreviewControl(RenderService, new TextureRenderer());

            Inspector = new InspectorPanel(sceneController);
            InspectorHost.Content = Inspector;

            RenderOptionsItems.DataContext = new RenderOptions();

            //Geometry = new InspectorPanel(sceneController);
            //GeometryHost.Content = Geometry;

            Title = $"Diorama-{AppSettings.BuildDate}-{AppSettings.BuildType} · {AppSettings.BuildVersion}";

            Install636();
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1)
            {
                if (!File.Exists(args[1]))
                {
                    Console.WriteLine("Invalid file path provided for scene");
                    return;
                }
                Opened += (_,_) => LoadLocal623(args[1]);
            }

            this.AttachDevTools();
        }

        private void Window_DragDrop(object sender, DragEventArgs e)
        {
            string firstFile = string.Empty;
            if (e.DataTransfer.Formats.Contains(DataFormat.File))
            {
                var files = e.DataTransfer.TryGetFiles();
                if (files != null)
                {
                    firstFile = files.First().Path.LocalPath;
                }
            }

            if (firstFile == string.Empty) return;

#if DEBUG // When triggering a breakpoint, explorer sort of just freezes until the code continues which is insufferable
                    Dispatcher.UIThread.Invoke(new Action(() =>
            {
#endif
                LoadLocal623(firstFile);
#if DEBUG
            }), DispatcherPriority.Background);
#endif
        }

        private void LightmapItem_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ViewportNewControl.ShowLightmaps = !ViewportNewControl.ShowLightmaps;
        }

        private void UndoV6_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) {if(sceneController.Builder.Show)toolbox?.Undo();else sceneController.UndoV6();}
        private void RedoV6_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => sceneController.RedoV6();
        private void ShadowItem_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ViewportNewControl.ShowShadowImpostors = !ViewportNewControl.ShowShadowImpostors;
        }

        private void CullingItem_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            ViewportNewControl.UseFrustumCulling = !ViewportNewControl.UseFrustumCulling;
        }

        private async void Settings_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            SettingsWindow settings = new SettingsWindow();

            string before=AppSettings.Settings.Builder626;
            await settings.ShowDialog(this);
            if(before!=AppSettings.Settings.Builder626)await RefreshBuilder638();
        }

        private void OpenFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            OpenFileMenu();
        }

        private async void OpenFileMenu()
        {
            if (StorageProvider == null)
                throw new Exception("Unable to access filesystem");

            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open GSC, GHG, GIZ or DNO",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Scenes and collision files") { Patterns = new[] { "*.GSC", "*.GHG", "*.GIZ", "*.DNO" } }, new FilePickerFileType("DNO collision") { Patterns = new[] { "*.DNO" } }
                }
            });

            if (files.Count > 0)
            {
                string filePath = files[0].Path.LocalPath;

                LoadLocal623(filePath);
            }
        }

        private void OpenArchiveFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            OpenArchiveFile();
        }

        private async void OpenArchiveFile()
        {
            List<FileLocation> filePaths = new();

            foreach (var fileLocation in FileProvider.EnumerateLocations("gsc", "ghg"))
            {
                filePaths.Add(fileLocation);
            }

            OpenFromArchiveViewModel vm = new OpenFromArchiveViewModel(filePaths);
            OpenFromArchive modal = new OpenFromArchive()
            {
                DataContext = vm
            };

            await modal.ShowDialog(this);

            if (vm.Commited && vm.Selected != null)
            {
                var sceneLocation = vm.Selected;
                LoadCompleteScene(sceneLocation);
            }
        }

        private void LoadCompleteScene(FileLocation sceneLocation)
        {
#if DEBUG
            File.WriteAllText("openhistory.txt", sceneLocation.SerializedString);
#endif

            var texturesLocation = FileProvider.ReplaceLocationExtension(sceneLocation, "nxg_textures");
            var cubemapsLocation = FileProvider.ReplaceInLocation(texturesLocation, "_dx11.nxg_textures", "_cubemaps_dx11.nxg_textures");

            using RawFile scene = FileProvider.GetFile(sceneLocation);
            using RawFile textures = FileProvider.GetFile(texturesLocation);
            using RawFile cubemap_textures = FileProvider.GetFile(cubemapsLocation);

            if (scene == null)
                return;

            MainViewport.LoadScene(scene, textures, cubemap_textures, sceneLocation.FullPath);

            File.WriteAllText("openhistory.txt", sceneLocation.SerializedString);
        }

        public async Task<string?> OpenSaveMenu(string title, string extension)
        {
            if (StorageProvider == null)
                throw new Exception("Unable to access filesystem");

            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = title,
                DefaultExtension = extension,
                FileTypeChoices = [new FilePickerFileType(extension) { Patterns = [$"*.{extension.TrimStart('.')}"] }]
            });

            return file?.TryGetLocalPath();
        }

        private void SaveFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
        }

        private void MenuItem_Click_1(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
        }

        protected override async void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);if(e.Source is TextBox || (e.Source is Control text633 && text633.FindAncestorOfType<TextBox>()!=null))return;
            if(e.Handled||sceneController.Builder.Show && e.Key is Key.Z or Key.Y)return;

            if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.Z)
            {
                if(session633?.IsEditing==true)session633.Undo634();
                else sceneController.UndoV6();
                e.Handled=true;return;
            }
            if(session633?.Active==true && e.KeyModifiers==KeyModifiers.Control && e.Key==Key.S){
                e.Handled=true;session633.NativeSave635();return;
            }
            if ((e.KeyModifiers == KeyModifiers.Control && e.Key == Key.Y) ||
                (e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.Z))
            {
                sceneController.RedoV6(); e.Handled = true; return;
            }
            if (e.Key == Key.O && e.KeyModifiers == KeyModifiers.Alt)
            {
                OpenArchiveFile();
            }
            else if (e.Key == Key.O && e.KeyModifiers == KeyModifiers.Control)
            {
                OpenFileMenu();
            }
            else if (e.Key == Key.D1 && e.KeyModifiers == KeyModifiers.Alt)
            {
                if (Path.Exists("openhistory.txt"))
                {
                    string[] paths = File.ReadAllLines("openhistory.txt");
                    LoadCompleteScene(FileLocation.FromSerializedString(paths[0]));
                }
            }

        }
    }
}