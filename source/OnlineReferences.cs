using System;
using System.IO;
using System.Collections.Generic;
using System.Net;
using System.Net.Cache;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Windows.Threading;
using Win=Windows.Graphics.Imaging;

namespace Ember {
public static partial class IconLibrary {
    static readonly Dictionary<string,BitmapSource> remote=new Dictionary<string,BitmapSource>();
    static readonly Dictionary<string,List<Action>> pending=new Dictionary<string,List<Action>>();
    static readonly HashSet<string> failed=new HashSet<string>();
    static readonly SemaphoreSlim slots=new SemaphoreSlim(3);
    static int generation;
    static Func<string,BitmapSource> read=Fetch;
    public static bool Online {get;private set;}
    static string OfflinePath {get{return Path.Combine(Folder,"offline");}}
    public static void SetOnline(bool value){
        Directory.CreateDirectory(Folder);
        if(value)File.Delete(OfflinePath);else File.WriteAllText(OfflinePath,"Offline");
        Online=value;generation++;remote.Clear();pending.Clear();failed.Clear();Revision++;
    }
    static void ReadReferenceTable(bool test){
        if(!test&&ServicePointManager.SecurityProtocol!=SecurityProtocolType.SystemDefault)ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Online=!test&&!File.Exists(OfflinePath);
        using(var reader=new StreamReader(typeof(IconLibrary).Assembly.GetManifestResourceStream("referenceIcons"))){
            string line;
            while((line=reader.ReadLine())!=null){
                var fields=line.Split('\t');
                IconRecord row;
                if(fields.Length<4||!names.TryGetValue(fields[0],out row))continue;
                if(!fields[2].StartsWith("https://cdn.poe2db.tw/image/",StringComparison.Ordinal)
                    ||!fields[2].EndsWith(".webp",StringComparison.OrdinalIgnoreCase)
                    ||!(fields[3].StartsWith("https://poe2db.tw/us/",StringComparison.Ordinal)
                    ||fields[3].StartsWith("https://github.com/PathOfBuildingCommunity/PathOfBuilding-PoE2/",StringComparison.Ordinal)))continue;
                row.WebUrl=fields[2];row.Page=fields[3];row.Subject=fields[1];row.Extra=fields.Length>4?fields[4]:"";
            }
        }
    }
    public static string State(IconRecord r){
        if(Direct(r))return "Assigned";
        if(r.Key==Button(8)&&images.ContainsKey("SkillGemEmberFusillade"))return "Shared";
        if(r.WebUrl==null)return "Guide";
        if(!Online)return "Offline";
        if(remote.ContainsKey(r.WebUrl))return "Online";
        if(failed.Contains(r.WebUrl))return "Unavailable";
        return pending.ContainsKey(r.WebUrl)?"Loading":"Linked";
    }
    public static string Origin(string key){
        var r=Find(key);
        if(r==null)return "Guide symbol";
        var state=State(r);
        if(state=="Online")return (r.Category=="Quick bar"?"Shortcut artwork  ·  ":r.Category=="Slots"?"Slot example  ·  ":"")+r.Subject+"  ·  PoE2DB";
        return state=="Assigned"||state=="Shared"?"Personal image":"Guide symbol";
    }
    // Only the UI thread touches the table and cache. Shared artwork needs one fetch.
    public static void Request(string key,Action ready){
        if(!Online)return;
        var row=Find(key);
        if(row==null||row.WebUrl==null||Source(key)!=null||failed.Contains(row.WebUrl))return;
        List<Action> callbacks;
        bool start=!pending.TryGetValue(row.WebUrl,out callbacks);
        if(start)pending.Add(row.WebUrl,callbacks=new List<Action>());
        if(ready!=null&&!callbacks.Contains(ready)&&callbacks.Count<256)callbacks.Add(ready);
        if(!start)return;
        var ui=Dispatcher.CurrentDispatcher;
        string url=row.WebUrl;
        int original=generation;
        Task.Run(async delegate{
            await slots.WaitAsync().ConfigureAwait(false);
            BitmapSource art=null;
            try{
                if(Volatile.Read(ref generation)!=original)return;
                art=read(url);
            }catch(Exception){ /* Keep the fallback visible. Reload clears failures. */ }
            finally{slots.Release();}
            if(ui.HasShutdownStarted)return;
            await ui.InvokeAsync(new Action(delegate{
                if(generation!=original)return;
                pending.Remove(url);
                if(art==null)failed.Add(url);
                else {remote[url]=art;}
                foreach(var done in callbacks)done();
            }),DispatcherPriority.Background);
        });
    }
    static BitmapSource Fetch(string url){
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.CachePolicy=new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
        req.AllowAutoRedirect=false;req.Timeout=6000;req.ReadWriteTimeout=6000;
        req.UserAgent="EmberGuide/5.5 (PoE 2 reference viewer)";
        using(var response=(HttpWebResponse)req.GetResponse()){
            if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>2000000)throw new InvalidDataException();
            using(var input=response.GetResponseStream())using(var bytes=new MemoryStream()){
                var buffer=new byte[16384];int n;
                while((n=input.Read(buffer,0,buffer.Length))>0){
                    if(bytes.Length+n>2000000)throw new InvalidDataException();
                    bytes.Write(buffer,0,n);
                }
                var head=bytes.GetBuffer();
                if(bytes.Length<20||BitConverter.ToUInt32(head,0)!=0x46464952||BitConverter.ToUInt32(head,8)!=0x50424557)throw new InvalidDataException();
                bytes.Position=0;return DecodeWeb(bytes);
            }
        }
    }
    public static BitmapSource DecodeWeb(Stream bytes){
        using(var random=bytes.AsRandomAccessStream()){
            var decoder=Win.BitmapDecoder.CreateAsync(random).AsTask().GetAwaiter().GetResult();
            int w=(int)decoder.PixelWidth,h=(int)decoder.PixelHeight;
            if(w<1||h<1||w>1024||h>1024)throw new InvalidDataException();
            var pixels=decoder.GetPixelDataAsync(Win.BitmapPixelFormat.Bgra8,Win.BitmapAlphaMode.Straight,
                new Win.BitmapTransform(),Win.ExifOrientationMode.IgnoreExifOrientation,Win.ColorManagementMode.DoNotColorManage)
                .AsTask().GetAwaiter().GetResult().DetachPixelData();
            var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
            image.Freeze();return image;
        }
    }
}
}
