using Avalonia.Input;
using Avalonia.Threading;
using Diorama.Core;
using Diorama.Core.Filetypes.GSC;
using Diorama.Core.Filetypes.GSC.Components;
using Diorama.Core.Filetypes.TEXTURES;
using Diorama.Editor;
using Diorama.Editor.glTF;
using Diorama.UI;
using Diorama.UI.ViewModels;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Diorama.Rendering
{
    public partial class SceneController : INotifyPropertyChanged
    {
        private MainWindow MainWindow;

        public ObservableCollection<EditorScene> Scenes { get; } = new();
        public EditorScene? AnimationScene633 {
            get {
                var s=(SelectedHierarchyObject as object) as EditorScene ?? (SelectedHierarchyObject as EditorJoint)?.ParentScene;
                if(s==null||!Scenes.Contains(s))s=Current618;
                return s?.Name?.EndsWith(".GHG",StringComparison.OrdinalIgnoreCase)==true?s:null;
            }
        }
        private EditorScene? Current618 {
            get {
                var owner = SelectedGeometry?.Parent?.SceneOwner ?? SelectedSceneObject?.ClipObject?.SceneOwner
                    ?? (SelectedHierarchyObject as EditorHierarchyGroup)?.TargetScene;
                return owner!=null && Scenes.Contains(owner) ? owner : Scenes.LastOrDefault();
            }
        }
        public bool CanHideOtherParts618 => Current618 is {SuperCity618:true, BaseParts613:not null};
        public bool HideOtherParts618 {
            get => CanHideOtherParts618 && Current618?.BaseOnly613==true;
            set {
                if(Current618 is not {SuperCity618:true, BaseParts613:not null} scene || scene.BaseOnly613==value)return;
                scene.BaseOnly613=value;
                RefreshParts618();
            }
        }
        internal void RefreshParts618(){
            OnPropertyChanged(nameof(CanHideOtherParts618));
            OnPropertyChanged(nameof(HideOtherParts618));
        }
        public IRenderer Renderer;

        public EditorSceneObject? SelectedSceneObject =>
            SelectedHierarchyObject switch
            {
                EditorSceneObject obj => obj,
                EditorGeometryObject geo => geo.Parent.Parent,
                _ => null
            };

        public EditorGeometryObject? SelectedGeometry =>
            SelectedHierarchyObject as EditorGeometryObject;

        public ObservableCollection<RenderTexture> SelectedTextures => SelectedGeometry?.Parent.SceneOwner.Textures;

        private IHierarchySelectable? selectedHierarchyObject;
        public IHierarchySelectable? SelectedHierarchyObject
        {
            get => selectedHierarchyObject;
            set
            {
                if(!syncing66){Apply66(value==null?[]:[value]);return;}
                if (selectedHierarchyObject == value)
                    return;

                selectedHierarchyObject = value;

                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedSceneObject));
                OnPropertyChanged(nameof(SelectedGeometry));
                OnPropertyChanged(nameof(SelectedTextures));
                RefreshParts618();
            }
        }
        public ICommand SafeRestructure { get; }
        public ICommand SaveSceneCommand { get; }
        public ICommand RemoveSceneCommand { get; }
        public ICommand ExportSceneCommand { get; }
        public ICommand EditResourceHeaderCommand { get; }
        public ICommand EditTexturesCommand { get; }
        public ICommand SaveTexturesCommand { get; }
        public EditorV6History HistoryV6 { get; } = new();
        public ICommand AddWholeObjectV6Command { get; }
        public ICommand DeleteWholeObjectV6Command { get; }
        public bool CanUndoV6 => HistoryV6.CanUndo;
        public bool CanRedoV6 => HistoryV6.CanRedo;
        public ICommand DuplicateGeometryCommand { get; }
        public ICommand DeleteGeometryCommand { get; }
        public ICommand AddGeometryToObjectCommand { get; }
        public ICommand ToggleGeometryEditCommand { get; }
        public ICommand MoveGeometryLeftCommand { get; }
        public ICommand MoveGeometryRightCommand { get; }
        public ICommand MoveGeometryUpCommand { get; }
        public ICommand MoveGeometryDownCommand { get; }
        public ICommand MoveGeometryForwardCommand { get; }
        public ICommand MoveGeometryBackCommand { get; }
        public ICommand ToggleObjectEditCommand { get; }
        public ICommand MoveObjectLeftCommand { get; }
        public ICommand MoveObjectRightCommand { get; }
        public ICommand MoveObjectUpCommand { get; }
        public ICommand MoveObjectDownCommand { get; }
        public ICommand MoveObjectForwardCommand { get; }
        public ICommand MoveObjectBackCommand { get; }
        public ICommand EditTextureItemCommand { get; }
        public ICommand DeleteTextureItemCommand { get; }


        // Blender-style global tools. Always available; Move is the default.
        public EditorTransformGizmo TransformGizmo { get; }
        public ICommand SetMoveToolCommand { get; }
        public ICommand SetRotateToolCommand { get; }
        public ICommand SetScaleToolCommand { get; }
        public ICommand AddGeometryAtRootCommand { get; }
        public bool CanEditScene627=>!Builder.Show;
        public void ModeLock627(){OnPropertyChanged(nameof(CanEditScene627));OnPropertyChanged(nameof(CanBuildSelected636));}
        public bool IsMoveMode => TransformGizmo.Mode == EditorTransformMode.Move;
        public bool IsRotateMode => TransformGizmo.Mode == EditorTransformMode.Rotate;
        public bool IsScaleMode => TransformGizmo.Mode == EditorTransformMode.Scale;
        private void SetTransformMode(EditorTransformMode mode)
        {
            Builder.Mode627=mode;
            TransformGizmo.SelectMode(mode);
            Builder.ModeChanged627?.Invoke();
            OnPropertyChanged(nameof(IsMoveMode));
            OnPropertyChanged(nameof(IsRotateMode));
            OnPropertyChanged(nameof(IsScaleMode));
        }
        public CameraController CameraController { get; }
        public Camera Camera { get; }

        public SceneController(IRenderer renderer, MainWindow window)
        {
            Renderer = renderer;
            MainWindow = window;
            Scenes.CollectionChanged+=(_,_)=>{
                RefreshParts618();
                if(clipboard66!=null&&!Scenes.Contains(clipboard66.Scene))clipboard66=null;
                if(Targets66.Any(g=>!Scenes.Contains(g.Parent.SceneOwner)))Apply66([]);
            };

            // Visible controls for Geometry Objects and Scene Objects.
            DuplicateGeometryCommand = new RelayCommand<EditorGeometryObject>((EditorGeometryObject? geo) =>
            {
                if (geo == null) return;
                try
                {
                    var scene = geo.Parent.SceneOwner;
                    var before = new EditorV6ObjectOperations.State(scene);
                    var duplicated = MeshEditingOps.DuplicateInstance(geo);
                    EditorV6Cube.ApplyMaterialPreset(scene, duplicated);
                    var after = new EditorV6ObjectOperations.State(scene);
                    NotifyGeometryTree(geo);
                    HistoryV6.Record(() => { before.Restore(); SelectedHierarchyObject = geo; },
                                     () => { after.Restore(); SelectedHierarchyObject = duplicated; });
                    SelectedHierarchyObject = duplicated;
                }
                catch (Exception ex) { ShowMessageDialog("Cannot add geometry", new[] { ex.Message }); }
            });
            DeleteGeometryCommand = new RelayCommand<EditorGeometryObject>((EditorGeometryObject? geo) =>
            {
                if (geo == null) return;
                try
                {
                    var scene = geo.Parent.SceneOwner;
                    var before = new EditorV6ObjectOperations.State(scene);
                    if (MeshEditingOps.DeleteInstance(geo))
                    {
                        var after = new EditorV6ObjectOperations.State(scene);
                        HistoryV6.Record(() => { before.Restore(); SelectedHierarchyObject = geo; },
                                         () => { after.Restore(); SelectedHierarchyObject = null; });
                        NotifyGeometryTree(geo);
                    }
                    SelectedHierarchyObject = null;
                }
                catch (Exception ex) { ShowMessageDialog("Cannot delete geometry", new[] { ex.Message }); }
            });
            AddGeometryToObjectCommand = new RelayCommand<EditorSceneObject>((EditorSceneObject? obj) =>
            {
                if (obj == null) return;
                EditorGeometryObject? original = obj.ClipObject?.Elements?.FirstOrDefault();
                if (original == null && obj.Lods != null)
                {
                    foreach (var lod in obj.Lods)
                    {
                        original = lod?.ClipObject?.Elements?.FirstOrDefault();
                        if (original != null) break;
                    }
                }
                if (original == null)
                {
                    ShowMessageDialog("Add Geometry", new[] { "This object has no existing geometry to duplicate. Importing a completely new mesh needs a separate native mesh writer." });
                    return;
                }
                try
                {
                    var duplicated = MeshEditingOps.DuplicateInstance(original);
                    NotifyGeometryTree(original);
                    SelectedHierarchyObject = duplicated;
                }
                catch (Exception ex) { ShowMessageDialog("Cannot add geometry", new[] { ex.Message }); }
            });
            ToggleGeometryEditCommand = new RelayCommand<EditorGeometryObject>(g => { if (g != null) g.IsEditing = !g.IsEditing; });
            MoveGeometryLeftCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, -.10f, 0, 0));
            MoveGeometryRightCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, +.10f, 0, 0));
            MoveGeometryUpCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, 0, +.10f, 0));
            MoveGeometryDownCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, 0, -.10f, 0));
            MoveGeometryForwardCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, 0, 0, +.10f));
            MoveGeometryBackCommand = new RelayCommand<EditorGeometryObject>(g => MoveGeometry(g, 0, 0, -.10f));
            ToggleObjectEditCommand = new RelayCommand<EditorSceneObject>(o => { if (o != null) o.IsEditingMove = !o.IsEditingMove; });
            MoveObjectLeftCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, -.10f, 0, 0));
            MoveObjectRightCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, +.10f, 0, 0));
            MoveObjectUpCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, 0, +.10f, 0));
            MoveObjectDownCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, 0, -.10f, 0));
            MoveObjectForwardCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, 0, 0, +.10f));
            MoveObjectBackCommand = new RelayCommand<EditorSceneObject>(o => MoveObject(o, 0, 0, -.10f));
            EditTextureItemCommand = new RelayCommand<EditorTextureTreeItem>(async (EditorTextureTreeItem? item) =>
            {
                if (item == null) return;
                var vm = new EditTexturesViewModel(item.Owner.Textures) { Owner=item.Owner, Texture=item.Texture };
                var window = new EditTexturesWindow(vm);
                await window.ShowDialog(MainWindow);
                item.Owner.RefreshTextureNodes();
            });
            DeleteTextureItemCommand = new RelayCommand<EditorTextureTreeItem>((EditorTextureTreeItem? item) =>
            {
                if (item == null) return;
                var texture = item.Texture;
                // Don't invalidate native material references by deleting a live texture.
                bool referenced = item.Owner.Materials.Any(m =>
                    ReferenceEquals(m.Diffuse0, texture) || ReferenceEquals(m.Diffuse1, texture) ||
                    ReferenceEquals(m.Diffuse2, texture) || ReferenceEquals(m.Normal0, texture) ||
                    ReferenceEquals(m.Normal1, texture) || ReferenceEquals(m.Specular0, texture) ||
                    ReferenceEquals(m.EnvMap, texture));
                if (referenced)
                {
                    ShowMessageDialog("Texture still used", new[] { "A material is using this texture. Replace the material reference first; deleting it now could corrupt the scene." });
                    return;
                }
                item.Owner.Textures.Remove(texture);
                // Do not call RenderTexture.Delete(): it mutates the native header.
                // Only the unused item is removed from the editable texture collection.
            });
            HistoryV6.Changed += () =>
            {
                OnPropertyChanged(nameof(CanUndoV6));
                OnPropertyChanged(nameof(CanRedoV6));
            };
            AddWholeObjectV6Command = new RelayCommand<EditorHierarchyGroup>(async (EditorHierarchyGroup? group) =>
            {
                if (Builder.Show||group?.TargetScene == null) return;
                var scene = group.TargetScene;
                var prototype = SelectedGeometry;
                if (prototype?.Parent.SceneOwner != scene) prototype = null;
                if (prototype == null)
                {
                    foreach (EditorSceneObject obj in scene.Objects)
                    {
                        prototype = obj.ClipObject?.Elements?.FirstOrDefault();
                        if (prototype == null && obj.Lods != null)
                            foreach (var lod in obj.Lods)
                                if (prototype == null) prototype = lod?.ClipObject?.Elements?.FirstOrDefault();
                        if (prototype != null) break;
                    }
                }
                if (prototype == null)
                {
                    ShowMessageDialog("Add Object", new [] { "There is no existing geometry to clone. Import an OBJ into a mesh first." });
                    return;
                }
                prototype = EditorV6Cube.PreferLegoHardBasePrototype(scene, prototype);
                var chooser=new Avalonia.Controls.Window{Title="Add Object",Width=330,SizeToContent=Avalonia.Controls.SizeToContent.Height,WindowStartupLocation=Avalonia.Controls.WindowStartupLocation.CenterOwner};
                var choices=new Avalonia.Controls.StackPanel{Margin=new Avalonia.Thickness(16),Spacing=7};
                foreach(var option in new[]{"Cube","Circle","Select Model","Lights"}){
                    var button=new Avalonia.Controls.Button{Content=option,HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch};
                    button.Click+=(_,_)=>chooser.Close(option);choices.Children.Add(button);
                }
                chooser.Content=choices;
                var kind=await chooser.ShowDialog<string?>(MainWindow);
                if(kind==null)return;
                string? file626=null;
                if(kind=="Select Model"){
                    var files=await MainWindow.StorageProvider.OpenFilePickerAsync(new(){Title="Select Model",FileTypeFilter=[new Avalonia.Platform.Storage.FilePickerFileType("Wavefront OBJ"){Patterns=["*.obj"]}]});
                    file626=files.FirstOrDefault()?.Path.LocalPath;
                    if(file626==null)return;
                }else if(kind!="Cube")file626=System.IO.Path.Combine(AppContext.BaseDirectory,"assets",kind=="Lights"?"light626.obj":"circle626.obj");
                string? desiredName = await PromptV6ObjectName(scene,kind);
                if (desiredName == null||Builder.Show) return;
                int? tt=null;
                if(scene.SuperCity618){
                    var numbers=Enumerable.Range(37,24).Where(n=>Ghg628.Free(scene,n)).ToArray();
                    if(numbers.Length==0){ShowMessageDialog("TT layers",new[]{"All layers from TT37 to TT60 are in use."});return;}
                    var popup=new Avalonia.Controls.Window{Title="SUPER_CITY layer",Width=350,SizeToContent=Avalonia.Controls.SizeToContent.Height,WindowStartupLocation=Avalonia.Controls.WindowStartupLocation.CenterOwner};
                    var list=new Avalonia.Controls.ComboBox{ItemsSource=numbers,Width=290};
                    var ok=new Avalonia.Controls.Button{Content="Assign layer",IsEnabled=false};
                    list.SelectionChanged+=(_,_)=>ok.IsEnabled=list.SelectedItem is int;
                    ok.Click+=(_,_)=>popup.Close(list.SelectedItem);
                    var cancel=new Avalonia.Controls.Button{Content="Cancel"};cancel.Click+=(_,_)=>popup.Close();
                    popup.Content=new Avalonia.Controls.StackPanel{Margin=new Avalonia.Thickness(18),Spacing=10,Children={
                        new Avalonia.Controls.TextBlock{Text="Choose an unused TT number (37–60)"},list,
                        new Avalonia.Controls.StackPanel{Orientation=Avalonia.Layout.Orientation.Horizontal,Spacing=10,Children={ok,cancel}}}};
                    tt=await popup.ShowDialog<int?>(MainWindow);
                    if(!tt.HasValue||Builder.Show)return;
                }
                // Build the cube as independent native mesh data on the GL thread.
                RenderService.Current.Enqueue(() =>
                {
                    Diorama.Rendering.RenderMesh importedCube;
                    try { importedCube = EditorV6Cube.ImportCubeOnRenderThread(scene, prototype.Mesh,file626); }
                    catch (Exception ex)
                    {
                        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                            ShowMessageDialog("Cannot create object", new[] { ex.Message }));
                        return;
                    }
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        var before = new EditorV6ObjectOperations.State(scene);
                        try
                        {
                            var created = EditorV6ObjectOperations.Create(scene, prototype, desiredName, Camera);
                            EditorV6Cube.Attach(scene, created, importedCube);
                            EditorV6Cube.PrepareNewCube(scene, created);
                            if(tt.HasValue)Ghg628.Assign(scene,created,tt.Value);
                            var after = new EditorV6ObjectOperations.State(scene);
                            HistoryV6.Record(() => { before.Restore(); SelectedHierarchyObject = null; },
                                             () => { after.Restore(); SelectedHierarchyObject = created; });
                            SelectedHierarchyObject = created;
                        }
                        catch (Exception ex)
                        {
                            before.Restore();
                            ShowMessageDialog("Cannot add object", new[] { ex.Message });
                        }
                    });
                });
            });
            DeleteWholeObjectV6Command = new RelayCommand<EditorSceneObject>((EditorSceneObject? obj) =>
            {
                if (obj == null) return;
                var scene = obj.ClipObject?.SceneOwner ?? obj.Lods?.FirstOrDefault(l => l?.ClipObject != null)?.ClipObject?.SceneOwner;
                if (scene == null) { ShowMessageDialog("Delete Object", new[] { "Cannot find the object's native scene." }); return; }
                var before = new EditorV6ObjectOperations.State(scene);
                try
                {
                    EditorV6ObjectOperations.Remove(obj, scene);
                    var after = new EditorV6ObjectOperations.State(scene);
                    SelectedHierarchyObject = null;
                    HistoryV6.Record(() => { before.Restore(); SelectedHierarchyObject = obj; },
                                     () => { after.Restore(); SelectedHierarchyObject = null; });
                }
                catch (Exception ex)
                {
                    before.Restore();
                    ShowMessageDialog("Cannot delete object", new [] { ex.Message });
                }
            });
            Camera = new Camera(Vector3.Zero);
            CameraController = new CameraController(Camera);
            TransformGizmo = new EditorTransformGizmo(this);
            SetMoveToolCommand = new RelayCommand<SceneController>((_) => SetTransformMode(EditorTransformMode.Move));
            SetRotateToolCommand = new RelayCommand<SceneController>((_) => SetTransformMode(EditorTransformMode.Rotate));
            SetScaleToolCommand = new RelayCommand<SceneController>((_) => SetTransformMode(EditorTransformMode.Scale));
            AddGeometryAtRootCommand = new RelayCommand<EditorHierarchyGroup>((EditorHierarchyGroup? group) =>
            {
                if (Builder.Show||group?.TargetScene == null) return;
                EditorGeometryObject? example = SelectedGeometry;
                if (example?.Parent.SceneOwner != group.TargetScene) example = null;
                if (example == null)
                {
                    foreach (EditorSceneObject obj in group.TargetScene.Objects)
                    {
                        example = obj.ClipObject?.Elements?.FirstOrDefault();
                        if (example == null && obj.Lods != null)
                        {
                            foreach (var lod in obj.Lods)
                            {
                                example = lod?.ClipObject?.Elements?.FirstOrDefault();
                                if (example != null) break;
                            }
                        }
                        if (example != null) break;
                    }
                }
                if (example == null)
                {
                    ShowMessageDialog("Add Geometry", new [] { "This scene has no existing mesh instance to duplicate. Importing a completely new OBJ requires an additional native mesh writer." });
                    return;
                }
                try
                {
                    var duplicated = MeshEditingOps.DuplicateInstance(example);
                    NotifyGeometryTree(example);
                    SelectedHierarchyObject = duplicated;
                }
                catch (Exception ex) { ShowMessageDialog("Cannot add geometry", new [] { ex.Message }); }
            });

            SafeRestructure = new RelayCommand<IHierarchySelectable>(async (IHierarchySelectable? sender) =>
            {
                SelectedHierarchyObject = null;
            });

            SaveSceneCommand = new RelayCommand<EditorScene>(async (EditorScene? sender) =>
            {
                string path = sender.OriginalScene.Path;

                bool hasPath = !string.IsNullOrEmpty(path);
                string extension = hasPath ? Path.GetExtension(path).TrimStart('.') : (sender.OriginalScene.CharacterData.Count>0?"ghg":"gsc");

                if (!hasPath || path.StartsWith("dat:"))
                {
                    string outputPath = await MainWindow?.OpenSaveMenu("Save GScene", extension);

                    if (outputPath == null) return;

                    sender.OriginalScene.Path = outputPath;
                }

                try {
                    GSceneConverter.Write(sender);
                } catch(Exception ex){
                    sender.OriginalScene.Path=path;
                    Console.Error.WriteLine(ex);
                    ShowMessageDialog("Scene save failed",new[]{ex.Message});
                }
            });

            RemoveSceneCommand = new RelayCommand<EditorScene>((EditorScene? sender) =>
            {
                if (sender != null)
                {
                    Scenes.Remove(sender);
                }
            });

            ExportSceneCommand = new RelayCommand<EditorScene>(async (EditorScene? sender) =>
            {
                string outputPath = await MainWindow?.OpenSaveMenu("Export glTF Scene", "glTF");

                if (outputPath == null) return;

                List<EditorGeometryObject> geometries = new();

                foreach (EditorSceneObject sceneObject in sender.Objects)
                {
                    if (sceneObject.ClipObject != null)
                    {
                        geometries.AddRange(sceneObject.ClipObject.Elements);
                    }
                    else if (sceneObject.UseLodGroups)
                    {
                        if (sceneObject.Lods[0]?.ClipObject != null)
                        {
                            geometries.AddRange(sceneObject.Lods[0].ClipObject.Elements);
                        }
                    }
                }

                glTFConverter.WriteObjectsToGltf(geometries, outputPath);
            });

            EditResourceHeaderCommand = new RelayCommand<EditorScene>(async (EditorScene? sender) =>
            {
                if (sender != null)
                {
                    ResourceHeaderViewModel headerVm = new ResourceHeaderViewModel(sender.Metadata);

                    var modal = new EditResourceHeaderWindow(headerVm);

                    await modal.ShowDialog(MainWindow);
                }
            });

            EditTexturesCommand = new RelayCommand<EditorScene>(async (EditorScene? sender) =>
            {
                if (sender != null)
                {
                    EditTexturesViewModel editTexturesVm = new EditTexturesViewModel(sender.Textures){Owner=sender};

                    var modal = new EditTexturesWindow(editTexturesVm);

                    await modal.ShowDialog(MainWindow);
                    sender.RefreshTextureNodes();
                }
            });

            SaveTexturesCommand = new RelayCommand<EditorScene>(async (EditorScene? sender) =>
            {
                try {
                    if(sender==null)return;
                    if(string.IsNullOrEmpty(sender.OriginalScene.Path)||sender.OriginalScene.Path.StartsWith("dat:")){
                        SaveSceneCommand.Execute(sender);return;
                    }
                    TexturePair629.Save(sender);
                } catch(Exception ex) {
                    Console.Error.WriteLine(ex);
                    ShowMessageDialog("Textures not saved",new[]{ex.Message,"Destination left unchanged."});
                }
            });
        }

        // Scene objects and LOD groups may share geometry. Modify instances, not native vertex buffers.
        private static void NotifyGeometryTree(EditorGeometryObject geometry)
        {
            var owner = geometry.Parent.Parent;
            owner.NotifyChildrenChanged();
            if (owner.Lods != null)
                foreach (var lod in owner.Lods)
                    if (lod?.ClipObject == geometry.Parent) lod.NotifyChildrenChanged();
        }
        private void MoveGeometry(EditorGeometryObject? geo,float x,float y,float z)=>Nudge66(geo,new(x,y,z));
        private void MoveObject(EditorSceneObject? obj,float x,float y,float z)=>Nudge66(obj,new(x,y,z));
        public void UndoV6()
        {
            try { HistoryV6.Undo(); }
            catch (Exception ex) { ShowMessageDialog("Undo failed", new[] { ex.Message }); }
        }
        public void RedoV6()
        {
            try { HistoryV6.Redo(); }
            catch (Exception ex) { ShowMessageDialog("Redo failed", new[] { ex.Message }); }
        }
        // One modal: choose a name, refuse duplicates, and only then create native scene data.
        private async Task<string?> PromptV6ObjectName(EditorScene scene,string kind)
        {
            var modal = new Avalonia.Controls.Window
            {
                Title = "New Diorama Object", Width = 410, Height = 225,
                WindowStartupLocation = Avalonia.Controls.WindowStartupLocation.CenterOwner
            };
            var input = new Avalonia.Controls.TextBox { Watermark = "Enter a unique name" };
            var error = new Avalonia.Controls.TextBlock { Text = "", Foreground = Avalonia.Media.Brushes.OrangeRed,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap };
            var okay = new Avalonia.Controls.Button { Content = "Create" };
            var cancel = new Avalonia.Controls.Button { Content = "Cancel" };
            okay.Click += (_, _) =>
            {
                string name = input.Text?.Trim() ?? "";
                if (name.Length == 0) { error.Text = "Enter a name."; return; }
                if(kind=="Lights")name="Light626_"+name;
                else if(name.StartsWith("Light626_",StringComparison.Ordinal)){error.Text="This prefix is reserved for lights.";return;}
                if (name.Length > 80) { error.Text = "Name must be 80 characters or less."; return; }
                if (EditorV6ObjectOperations.NameExists(scene, name))
                { error.Text = "That name is already being used!"; return; }
                modal.Close(name);
            };
            cancel.Click += (_, _) => modal.Close((string?)null);
            var buttons = new Avalonia.Controls.StackPanel
            { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8 };
            buttons.Children.Add(okay); buttons.Children.Add(cancel);
            var panel = new Avalonia.Controls.StackPanel { Margin = new Avalonia.Thickness(16), Spacing = 9 };
            panel.Children.Add(new Avalonia.Controls.TextBlock
            { Text = kind=="Lights"?"Name your preview light (Light626_ prefix)":"Name your object (required)" });
            panel.Children.Add(input); panel.Children.Add(error); panel.Children.Add(buttons);
            modal.Content = panel;
            return await modal.ShowDialog<string?>(MainWindow);
        }
        public void Initialize()
        {
        }

        private readonly Queue<Action> glQueue = new();

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this,
                new PropertyChangedEventArgs(propertyName));
        }

        public void EnqueueGL(Action action)
        {
            lock (glQueue)
            {
                glQueue.Enqueue(action);
            }
        }

        private void ExecuteGLQueue()
        {
            while (true)
            {
                Action action;

                lock (glQueue)
                {
                    if (glQueue.Count == 0)
                        return;

                    action = glQueue.Dequeue();
                }

                action();
            }
        }

        public void ShowMessageDialog(string title, IEnumerable<string> messages)
        {
            Dispatcher.UIThread.Post(async () =>
            {
                MessageWindow problemModal = new MessageWindow(title, (IEnumerable<string>)messages);

                await problemModal.ShowDialog(MainWindow);
            });
        }

        private void ShowSceneLoadProblems(List<string> problems)
        {
            if (problems == null || problems.Count == 0) return;

            Dispatcher.UIThread.Post(async () =>
            {
                MessageWindow problemModal = new MessageWindow("Problems when opening file!", (IEnumerable<string>)problems);

                await problemModal.ShowDialog(MainWindow);
            });
        }

        public void AddScene(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            if (ext == ".gsc" || ext == ".ghg")
            {
                try
                {
                    Scenes.Add(GSceneConverter.FromGScene(path, out List<string> problems));
                    ShowSceneLoadProblems(problems);
                }
                catch (System.Exception ex)
                {
                    System.Console.Error.WriteLine($"[Diorama] Load failed for {path}: {ex}");
                    ShowMessageDialog("Cannot open GSC/GHG", new string[] { System.IO.Path.GetFileName(path), ex.Message, "The file was skipped; Diorama remains open." });
                }
            }
        }

        public void AddScene(GScene gscene, NxgTextures nxg_textures, NxgTextures? cubemap_textures)
        {
            try
            {
                Scenes.Add(GSceneConverter.FromGScene(gscene, nxg_textures, cubemap_textures, out List<string> problems));
                ShowSceneLoadProblems(problems);
            }
            catch (System.Exception ex)
            {
                System.Console.Error.WriteLine($"[Diorama] Load failed: {ex}");
                ShowMessageDialog("Cannot open GSC/GHG", new string[] { ex.Message, "The file was skipped; Diorama remains open." });
            }
        }

        public void Render()
        {
            //ExecuteGLQueue();

            //Renderer.Render(Scenes.ToList(), Camera);
        }

        public void OnClick(int x, int y,bool ctrl=false)
        {
            ((ViewportRenderer)Renderer).Pick(x, y, (obj) =>
            {
                Dispatcher.UIThread.Invoke(() =>
                {
                    Pick66(obj,ctrl);
                });
            });
        }

        public void SetWidthHeight(int width, int height)
        {
            //EnqueueGL(() =>
            //{
            //    GL.Viewport(0, 0, width, height);
            //    //Renderer.SetFramebufferSize(width, height);
            //});

            Camera.SetProjection(width, height);
        }
    }
}
