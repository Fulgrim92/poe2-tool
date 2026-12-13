using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;

namespace Ember {
public class IconRecord {
    public string Category,Key,Title,Id,WebUrl,Page,Subject,Extra;
    public string FileName {get{return Key+".png";}}
}
public static partial class IconLibrary {
    public static readonly List<IconRecord> Rows=new List<IconRecord>();
    static Dictionary<string,IconRecord> names=new Dictionary<string,IconRecord>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string,IconRecord> aliases=new Dictionary<string,IconRecord>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
    public static readonly Dictionary<int,string> Buttons=new Dictionary<int,string>{
        {0,"Build overview"},{3,"Passive tree"},{1,"Skill gems"},{2,"Equipment"},{5,"Campaign"},{4,"Path of Building"},
        {91,"Inspect"},{12,"Shop"},{7,"Loot filter"},{8,"Ember Aura"},{6,"Tools"},{13,"Settings"},{99,"Menu"},{90,"Collapse"}
    };
    public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmberGuide","Icons");
    public static int Revision;
    public static string Button(int id){return "Bar-"+Buttons[id].Replace(' ','-');}
    static void Add(string group,string key,string title,string id,params string[] alt){
        if(names.ContainsKey(key))return;
        if(key.IndexOfAny(Path.GetInvalidFileNameChars())>=0||key.Contains(".."))throw new InvalidDataException("Unsafe icon ID");
        var row=new IconRecord{Category=group,Key=key,Title=title,Id=id};
        Rows.Add(row);names.Add(key,row);
        foreach(string value in alt){
            if(string.IsNullOrWhiteSpace(value))continue;
            Alias(value,row);
        }
    }
    static void Alias(string value,IconRecord row){
        IconRecord exists;
        if(aliases.TryGetValue(value,out exists)&&exists!=row)aliases[value]=null;
        else aliases[value]=row;
    }
    public static void Initialize(bool test){
        Rows.Clear();names.Clear();aliases.Clear();images.Clear();
        foreach(var b in Buttons)Add("Quick bar",Button(b.Key),b.Value,"Button "+b.Key,b.Value);
        var gems=Plan.All.SelectMany(p=>p.skills).SelectMany(g=>new[]{g}.Concat(g.support_skills??new Gem[0])).GroupBy(g=>g.id).Select(g=>g.First());
        foreach(var g in gems.OrderBy(g=>g.Label)){
            string id=g.id.Split('/').Last();
            Add(id.StartsWith("Support")?"Supports":"Skills",id,g.Label,g.id,g.Label);
        }
        foreach(var name in Plan.All.SelectMany(p=>p.inventory_slots).Select(s=>s.Title).Distinct().OrderBy(x=>x))
            Add("Equipment","Item-"+name,name,name,name);
        foreach(var part in Plan.All.SelectMany(p=>p.inventory_slots).Select(Evidence.Part).Distinct().OrderBy(x=>x))
            Add("Slots","Slot-"+part,part,part,part);
        foreach(var node in Plan.All.SelectMany(p=>p.Ids).Distinct().Select(id=>Vision.ById[id]).OrderBy(n=>n.Name))
            Add("Passives","Passive-"+node.Id,node.Name,node.Id,node.Id,node.Skill.ToString(),node.Name);
        ReadReferenceTable(test);
        foreach(var row in Rows.Where(r=>r.WebUrl!=null&&r.Category!="Quick bar")){
            if(!string.IsNullOrEmpty(row.Extra))Alias(Path.GetFileNameWithoutExtension(row.Extra),row);
            Alias(Path.GetFileNameWithoutExtension(new Uri(row.WebUrl).LocalPath),row);
        }
        foreach(var slot in Rows.Where(r=>r.Category=="Slots")){
            var example=Plan.All.SelectMany(p=>p.inventory_slots).First(s=>Evidence.Part(s)==slot.Title);
            var item=Find("Item-"+example.Title);
            slot.Subject=item.Subject;slot.WebUrl=item.WebUrl;slot.Page=item.Page;slot.Extra="Slot example";
        }
        if(!test)Reload();
    }
    public static IconRecord Find(string name){
        if(string.IsNullOrEmpty(name))return null;
        IconRecord record;
        if(names.TryGetValue(name,out record))return record;
        aliases.TryGetValue(name,out record);
        return record;
    }
    public static BitmapSource Source(string name){
        IconRecord record=Find(name);BitmapSource value;
        if(record!=null&&images.TryGetValue(record.Key,out value))return value;
        if(name==Button(8)&&images.TryGetValue("SkillGemEmberFusillade",out value))return value;
        if(Online&&record!=null&&record.WebUrl!=null&&remote.TryGetValue(record.WebUrl,out value))return value;
        return null;
    }
    public static bool Direct(IconRecord record){return images.ContainsKey(record.Key);}
    public static Image Picture(BitmapSource source,double size){
        var image=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        return image;
    }
    public static void Reload(){
        images.Clear();failed.Clear();
        Revision++;if(!Directory.Exists(Folder))return;
        string[] paths;try{paths=Directory.GetFiles(Folder,"*.png");}catch{return;}
        foreach(var path in paths){
            IconRecord record;if(!names.TryGetValue(Path.GetFileNameWithoutExtension(path),out record))continue;
            try{images[record.Key]=ReadFile(path,false);}catch{}
        }
    }
    public static BitmapSource ReadFile(string file,bool screenshot){
        using(var stream=File.OpenRead(file))return Decode(stream,screenshot);
    }
    public static BitmapSource Decode(Stream stream,bool screenshot){
        if(stream.Length>(screenshot?48000000:4000000))throw new InvalidDataException("Image file is too large.");
        var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnDemand);
        if(!(decoder is PngBitmapDecoder)&&!(decoder is JpegBitmapDecoder))throw new InvalidDataException("Choose a PNG or JPEG.");
        var frame=decoder.Frames[0];int limit=screenshot?8192:512;
        if(frame.PixelWidth<8||frame.PixelHeight<8||frame.PixelWidth>limit||frame.PixelHeight>limit||(long)frame.PixelWidth*frame.PixelHeight>34000000)
            throw new InvalidDataException(screenshot?"Choose a smaller screenshot.":"Choose an icon up to 512 × 512 or use the screenshot option.");
        var converted=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
        int stride=frame.PixelWidth*4;
        byte[] bytes=new byte[frame.PixelHeight*stride];converted.CopyPixels(bytes,stride,0);
        var result=BitmapSource.Create(frame.PixelWidth,frame.PixelHeight,96,96,PixelFormats.Bgra32,null,bytes,stride);result.Freeze();return result;
    }
    public static BitmapSource Crop(BitmapSource screenshot,Int32Rect r){
        if(r.X<0||r.Y<0||r.Width<8||r.Height<8||r.Width>512||r.Height>512||r.X+r.Width>screenshot.PixelWidth||r.Y+r.Height>screenshot.PixelHeight)
            throw new InvalidDataException("Select one icon between 8 and 512 pixels per side.");
        var crop=new CroppedBitmap(screenshot,r);crop.Freeze();return crop;
    }
    public static void Assign(IconRecord record,BitmapSource input){
        if(record==null||input==null||input.PixelWidth>512||input.PixelHeight>512)throw new InvalidDataException();
        Directory.CreateDirectory(Folder);
        string dest=Path.Combine(Folder,record.FileName),temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            var output=new PngBitmapEncoder();output.Frames.Add(BitmapFrame.Create(input));
            using(var file=File.Create(temp))output.Save(file);
            if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
            images[record.Key]=input;Revision++;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static void Remove(IconRecord record){
        File.Delete(Path.Combine(Folder,record.FileName));images.Remove(record.Key);Revision++;
    }
    public static string Import(string path){
        int added=0,skipped=0;
        using(var stream=File.OpenRead(path)){
            if(stream.Length>134217728)throw new InvalidDataException("Choose a ZIP under 128 MB.");
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
                if(zip.Entries.Count>8000)throw new InvalidDataException("Too many entries.");
                var matches=new Dictionary<IconRecord,List<ZipArchiveEntry>>();
                foreach(var e in zip.Entries){
                    if(e.FullName.Contains("..")||e.FullName.StartsWith("/")||e.FullName.Contains(":")||e.FullName.StartsWith("__MACOSX/"))continue;
                    string ext=Path.GetExtension(e.Name).ToLowerInvariant();
                    if(ext!=".png"&&ext!=".jpg"&&ext!=".jpeg")continue;
                    IconRecord row=Find(Path.GetFileNameWithoutExtension(e.Name));
                    if(row==null){skipped++;continue;}
                    if(!matches.ContainsKey(row))matches[row]=new List<ZipArchiveEntry>();
                    matches[row].Add(e);
                }
                long budget=134217728;
                foreach(var match in matches){
                    var row=match.Key;
                    if(match.Value.Count!=1||File.Exists(Path.Combine(Folder,row.FileName))){skipped+=match.Value.Count;continue;}
                    var entry=match.Value[0];
                    if(entry.Length>4000000||entry.Length>budget){skipped++;continue;}
                    budget-=entry.Length;
                    try{
                        using(var source=entry.Open())using(var bytes=new MemoryStream()){
                            var buffer=new byte[16384];
                            int n;
                            while((n=source.Read(buffer,0,buffer.Length))>0){if(bytes.Length+n>entry.Length)throw new InvalidDataException();bytes.Write(buffer,0,n);}
                            bytes.Position=0;Assign(row,Decode(bytes,false));added++;
                        }
                    }catch{skipped++;}
                }
            }
        }
        return added+" added  ·  "+skipped+" skipped. Existing, ambiguous and unknown images are kept out of the import.";
    }
    public static void Export(string path){
        var lines=new List<string>{"Category\tReference\tID\tExpected filename\tStatus\tSubject\tReference page\tSource ID"};
        foreach(var row in Rows)lines.Add(string.Join("\t",row.Category,row.Title,row.Id,row.FileName,State(row),row.Subject,row.Page,row.Extra));
        File.WriteAllLines(path,lines,Encoding.UTF8);
    }
}
}
