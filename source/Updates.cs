using System;
using System.IO;
using System.Text;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using Microsoft.Win32;

[assembly: AssemblyTitle("Ember Guide")]
[assembly: AssemblyDescription("Ember Guide • Stormweaver level route")]
[assembly: AssemblyProduct("Ember Guide")]
[assembly: AssemblyVersion("6.2.1.0")]
[assembly: AssemblyFileVersion("6.2.1.0")]
[assembly: AssemblyInformationalVersion("6.2.1")]

namespace Ember {
internal class ReleaseInfo {
    public string version {get;set;}
    public string sha256 {get;set;}
    public int bytes {get;set;}
    public const string Repo="https://github.com/Fulgrim92/poe2-tool";
    public const string Root="https://raw.githubusercontent.com/Fulgrim92/poe2-tool/main/";
    public static readonly Version Current=typeof(ReleaseInfo).Assembly.GetName().Version;
    public static string Label {get{return Current.ToString(3);}}
    public bool Newer(){return new Version(version)>new Version(Label);}
    public string Filename(){return "EmberGuide-"+version+".exe";}
    public static ReleaseInfo Parse(string text){
        var info=new JavaScriptSerializer{MaxJsonLength=16384}.Deserialize<ReleaseInfo>(text);
        if(info==null||!Regex.IsMatch(info.version??"",@"\A(?:0|[1-9][0-9]{0,3})\.(?:0|[1-9][0-9]{0,3})\.(?:0|[1-9][0-9]{0,3})\z")||
           !Regex.IsMatch(info.sha256??"",@"\A[0-9A-Fa-f]{64}\z")||info.bytes<65536||info.bytes>32000000)throw new InvalidDataException("Invalid update record.");
        return info;
    }
    static byte[] Fetch(string resource,int limit){
        var request=(HttpWebRequest)WebRequest.Create(Root+resource);
        request.UserAgent="EmberGuide/"+Label;request.Timeout=15000;request.ReadWriteTimeout=15000;
        request.AllowAutoRedirect=false;request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        using(var response=(HttpWebResponse)request.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException("Unexpected response.");
            using(var src=response.GetResponseStream())using(var buf=new MemoryStream()){
                var chunk=new byte[32768];int n;
                while((n=src.Read(chunk,0,chunk.Length))>0){
                    if(buf.Length+n>limit)throw new InvalidDataException("Download too large.");
                    buf.Write(chunk,0,n);
                }
                return buf.ToArray();
            }
        }
    }
    public static ReleaseInfo Lookup(){return Parse(Encoding.UTF8.GetString(Fetch("update.json",16384)));}
    public static string Digest(byte[] data){
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
    }
    public void Store(string path,byte[] data){
        if(!string.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)||File.Exists(path))throw new IOException("Choose a new .exe filename.");
        if(data.Length!=bytes||!Digest(data).Equals(sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("File verification failed.");
        string tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),"EmberGuide-"+Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(data,0,data.Length);
            var name=AssemblyName.GetAssemblyName(tmp);
            if(name.Name!="EmberGuide"||name.Version.ToString(3)!=version)throw new InvalidDataException("Version mismatch.");
            // Preserve a downloaded file's Internet zone on Windows volumes with ADS support.
            try{File.WriteAllText(tmp+":Zone.Identifier","[ZoneTransfer]\r\nZoneId=3\r\n",Encoding.ASCII);}catch(IOException){}catch(NotSupportedException){}
            File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public void Download(string path){
        if(!Newer())throw new InvalidOperationException();
        Store(path,Fetch("dist/"+Filename(),bytes));
    }
}
public partial class Overlay {
    ReleaseInfo update;
    bool updating;
    string updateNote="";
    void CheckFromBar(){
        if(PlannerOpen){returnToBar=false;TogglePlanner();}
        WakePanel();if(locked)Lock();Go(3);Activate();CheckUpdate();
    }
    void UpdateControls(Panel parent){
        ActionRow(parent,updating?"Checking GitHub…":update!=null?"Download verified update   ·   "+update.version:"Check for updates    /    "+ReleaseInfo.Label,CheckUpdate,Soft,Mint);
        if(updateNote!="")Add(parent,Txt(updateNote,12,Gold,false,5));
        if(updateNote!="")ActionRow(parent,"Open project on GitHub   ↗",()=>Visit(ReleaseInfo.Repo));
    }
    async void CheckUpdate(){
        if(testing||updating||Silent)return;
        var found=update;
        string path=null;
        if(found!=null){
            var pick=new SaveFileDialog{Title="Save Ember Guide "+found.version+" alongside your current version",FileName=found.Filename(),Filter="Ember Guide|*.exe",AddExtension=true,OverwritePrompt=true};
            if(pick.ShowDialog(this)!=true)return;
            path=pick.FileName;
            if(File.Exists(path)){updateNote="Choose a new filename. Existing copies stay intact.";Render(true);return;}
        }
        updating=true;updateNote=found==null?"Looking up the latest version…":"Downloading and checking the file…";Render(true);
        try{
            if(found==null){
                var info=await Task.Run(()=>ReleaseInfo.Lookup());
                update=info.Newer()?info:null;
                updateNote=update==null?"Up to date. Running "+ReleaseInfo.Label+".":"Version "+info.version+" is available. Save it as a new EXE.";
            }else{
                await Task.Run(()=>found.Download(path));
                updateNote="Verified "+found.version+". Exit the old guide, then run "+path;update=null;
            }
        }catch(Exception e){update=null;updateNote="Update unavailable. "+(e is InvalidDataException?e.Message:"Check GitHub and try again.")+" Your current EXE is unchanged.";}
        finally{updating=false;if(PanelShown&&tab==3&&!PlannerOpen)Render(true);}
    }
}
}
