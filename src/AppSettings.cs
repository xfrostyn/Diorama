using Avalonia.Controls.Documents;
using Diorama.Core.IO;
using Diorama.Editor;
using Diorama.Editor.Attributes;
using OpenTK.Graphics.ES11;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Diorama
{
    public class AppSettings : EditableItem
    {
        public const string AppName = "Diorama";
        public const string BuildVersion = "v1.2.0 · Editor v6.41";

        public static string AppString => $"{AppName} {BuildVersion}";

        public static AppSettings Settings;

        public static void Initialize() => Settings = Load();

        public string DatLocation = null;

        private static readonly string settingsFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Diorama", "settings.txt");
        private static string LegacyFile => Path.Combine(AppContext.BaseDirectory,"settings.txt");

        internal static void RememberBuilder(string root)
        {
            root = root.Trim().Trim('"');
            if (root.Length != 0) {
                if (!Directory.Exists(root)) throw new IOException("Choose an existing Builder folder.");
                root = Path.GetFullPath(root);
            }
            // Browsing must not commit unrelated pending controls from Settings.
            var saved = Load(false);
            saved.Builder626 = root;
            saved.WriteSettings();
            Settings.Builder626 = root;
        }

        private bool isArchive = true;

        [DisplayLabel("Archive Files")]
        public bool UsingArchives { get => isArchive; set { Set(ref isArchive, value); OnPropertyChanged(nameof(UsingExtracted)); } }

        [DisplayLabel("Extracted Files")]
        public bool UsingExtracted { get => !isArchive; set { Set(ref isArchive, !value); OnPropertyChanged(nameof(UsingArchives)); } }

        public bool AutomaticBackups {get;set;}=true;
        public string Builder626 {get;set;}="";
        public string Background626 {get;set;}="#333366";
        public string BackgroundImage635 {get;set;}="";
        public string Shared626 {get;set;}="";
        [DisplayLabel("Location")]
        [FSFolder]
        public string ProviderPath { get; set; }

        public static bool ShouldWriteROTV = true;

        public static string BuildDate => Assembly
            .GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "BuildDate")
            ?.Value;

        public static string BuildType => Assembly
            .GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "PublishType")
            ?.Value;

        private void InitializeFileProvider()
        {
            if (string.IsNullOrEmpty(ProviderPath))
                return;

            if (!Path.Exists(ProviderPath))
            {
                throw new Exception("Location in settings points to an invalid directory - Cannot setup File Provider!");
                return;
            }

            if (UsingArchives)
            {
                FileProvider.InitializeArchives(ProviderPath);
            }
            else
            {
                FileProvider.InitializeExtracted(ProviderPath);
            }
        }

        public void Save()
        {
            var old=Load(false);
            if (old.ProviderPath!=ProviderPath || old.UsingArchives!=UsingArchives)
                InitializeFileProvider();
            WriteSettings();
        }

        private void WriteSettings()
        {
            var lines = typeof(AppSettings).GetProperties(BindingFlags.Public|BindingFlags.Instance)
                .Where(prop=>prop.CanRead && prop.CanWrite)
                .Select(prop=>$"{prop.Name}={prop.GetValue(this)}");
            Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
            string temp=settingsFile+"."+Guid.NewGuid()+".tmp";
            try {
                File.WriteAllLines(temp,lines);
                File.Move(temp,settingsFile,true);
            } finally { if(File.Exists(temp)) File.Delete(temp); }
        }

        public static AppSettings Load() => Load(true);
        private static AppSettings Load(bool initialise)
        {
            var settings = new AppSettings();
            var source = File.Exists(settingsFile) ? settingsFile : LegacyFile;
            if (!File.Exists(source)) return settings;

            bool inSection = false;
            string section = string.Empty;

            foreach (var line in File.ReadAllLines(source))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    inSection = true;
                    section = line[1..^1];
                    continue;
                }

                if (!inSection)
                {
                    var parts = line.Split('=', 2);
                    if (parts.Length != 2) continue;

                    var prop = typeof(AppSettings).GetProperty(parts[0]);
                    if (prop?.CanWrite == true)
                    {
                        try
                        {
                            var value = TypeDescriptor
                                .GetConverter(prop.PropertyType)
                                .ConvertFromString(parts[1]);
                            prop.SetValue(settings, value);
                        }
                        catch { }
                    }
                }
            }

            if(!initialise)return settings;
            if(source!=settingsFile){
                try{settings.WriteSettings();}
                catch(Exception ex){Console.WriteLine("Could not migrate settings: "+ex.Message);}
            }

            try
            {
                settings.InitializeFileProvider();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to initialise File Provider: {ex.Message}");
            }

            return settings;
        }

    }
}
