namespace Diorama;
public static class Backups630
{
    public static string Folder {
        get {
            var dir=new DirectoryInfo(AppContext.BaseDirectory);
            if(dir.Name.Equals("publish",StringComparison.OrdinalIgnoreCase)&&dir.Parent!=null)dir=dir.Parent;
            return Path.Combine(dir.FullName,"backups");
        }
    }
    public static string Keep(string source){
        if(AppSettings.Settings?.AutomaticBackups==false || !File.Exists(source))return "";
        Directory.CreateDirectory(Folder);
        string dest=Path.Combine(Folder,Path.GetFileName(source)+"."+DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff")+"."+Guid.NewGuid().ToString("N")[..8]+".bak");
        File.Copy(source,dest,false);
        return dest;
    }
}
