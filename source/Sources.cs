using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Ember {
public partial class Overlay {
    Follow follow;
    List<Route> choices;
    bool fetching;
    void LiveOptions(){
        var block=new StackPanel();
        Add(block,Txt("LIVE TREE   /   "+Plan.Stages[stage].ToUpperInvariant(),10,Mint,true));
        Add(block,Txt(follow==null?"Ctrl + Alt + I   /   Inspect once":follow.State,16,White,true,4));
        Add(block,Txt("Press P, then Ctrl + Alt + I. Hold the view still. Rings mark one snapshot for 5 seconds. Inspect again after moving.",12.5,Dim,false,5));
        Route chosen;
        if(p.Imports.TryGetValue(stage.ToString(),out chosen))Add(block,Txt(chosen.Name+"   /   "+chosen.Ids.Length+" mapped",12,Gold,true,6));
        var buttons=Row();buttons.Margin=new Thickness(0,9,0,0);
        Add(buttons,Btn("Guide",()=>ShowPage(3),78,Soft));
        Add(buttons,Btn("PoB + MultiTool",()=>Go(6),143,Gold,Ink),6);
        Add(buttons,Btn("Mini",()=>{mini=true;Render(false);},59),6);
        Add(block,buttons);Add(content,Box(block,"#19313A",11,4));
        var names=plan.Ids.Except(stage>0?Plan.All[stage-1].Ids:new string[0]).Select(k=>Vision.ById[k]).Where(t=>t.Rank>1).Select(t=>t.Name);
        if(names.Any())CardText("New notable targets",string.Join("   ·   ",names),Mint);
    }
    void Sources(){
        Section("PASSIVE SOURCE   /   "+Plan.Stages[stage].ToUpperInvariant());
        Route chosen;
        bool custom=p.Imports.TryGetValue(stage.ToString(),out chosen);
        Add(content,Txt(custom?chosen.Name:"Caliath  •  "+Plan.Stages[stage],15,Mint,true,6));
        Add(content,Txt("Choose a tree to replace only this stage’s live markers. Skills, vendor advice and native files keep the original build.",12,Dim,false,5));
        if(custom)Add(content,Box(Btn("Restore original targets",()=>ApplyRoute(null)),Ink,0));
        var r=Row();r.Margin=new Thickness(0,10,0,0);
        Add(r,Btn(fetching?"Loading…":"Load linked PoB",Fetch,147,Gold,Ink));Add(r,Btn("Paste PoB code",()=>{try{Decode(Clipboard.GetText());}catch{Failed();}},149),6);Add(content,r);
        Add(content,Box(Btn("Open .build or PoB .xml",OpenBuild),Ink,0));
        if(choices!=null){
            Section("PICK A TREE FOR THIS STAGE");
            foreach(var route in choices){
                var item=new StackPanel();
                Add(item,Txt(route.Name,13,White,true));
                Add(item,Txt(route.Ids.Length+" mapped  •  "+route.Unknown+" outside included area",12,route.Unknown>0?Gold:Dim,false,3));
                if(route.Ids.Length>=2)Add(item,Box(Btn("Use for "+Plan.Stages[stage],()=>ApplyRoute(route),0,Soft,Mint),Card,0,6));
                Add(content,Box(item));
            }
        }
        Section("MULTITOOL");
        Add(content,Txt("Select the installed MultiTool.exe to open it alongside the guide. Import the original stage file in its Passive Tree tab, or open its exported .build above.",12,Dim,false,5));
        var mt=Row();mt.Margin=new Thickness(0,7,0,0);
        Add(mt,Btn(File.Exists(p.MultiTool)?"Open MultiTool":"Choose MultiTool.exe",LaunchMT,147));
        Add(mt,Btn("Show original file",Reveal,149),6);Add(content,mt);
        Add(content,Box(Btn("Return to live tree",()=>Go(1)),Ink,0));
    }
    void Reveal(){
        try{
            string folder=Path.Combine(SettingsHome,"Embedded plans",ReleaseInfo.Label);
            Directory.CreateDirectory(folder);
            string f=Path.Combine(folder,Plan.Title(stage)+".build");
            if(!File.Exists(f))using(var stream=new StreamWriter(new FileStream(f,FileMode.CreateNew,FileAccess.Write),new System.Text.UTF8Encoding(false)))stream.Write(Plan.Data[stage]);
            if(File.ReadAllText(f)!=Plan.Data[stage])throw new IOException();
            Process.Start("explorer.exe","/select,\""+f+"\"");
        }catch{status="Could not export the embedded plan. Check folder permissions.";Render(true);}
    }
    void LaunchMT(){
        try{
            string path=p.MultiTool;
            if(!File.Exists(path)){
                var picker=new OpenFileDialog{FileName="MultiTool.exe",Filter="Installed MultiTool|MultiTool.exe"};
                if(picker.ShowDialog()!=true)return;
                path=picker.FileName;
            }
            if(!string.Equals(Path.GetFileName(path),"MultiTool.exe",StringComparison.OrdinalIgnoreCase))throw new Exception();
            Process.Start(new ProcessStartInfo(path){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=true});
            p.MultiTool=path;Save();status="MultiTool opened.";Render(true);
        }catch{p.MultiTool="";status="Select the installed MultiTool.exe, not its setup file.";Render(true);}
    }
    void ApplyRoute(Route route){
        if(follow!=null)follow.Reset();
        p.RoutesChecked.Remove(stage.ToString());p.RoutesChecked.Remove((stage+1).ToString());Route.Set(stage,p,route);Save();Go(1);
    }
    void OpenBuild(){
        var picker=new OpenFileDialog{Filter="Passive plan or PoB XML|*.build;*.xml"};
        if(picker.ShowDialog()!=true)return;
        try{if(new FileInfo(picker.FileName).Length>8000000)throw new IOException();Decode(File.ReadAllText(picker.FileName));}catch{Failed();}
    }
    async void Fetch(){
        if(fetching)return;
        fetching=true;status="";choices=null;Render(false);
        try{
            string s=await Task.Run(()=>Route.Download());
            fetching=false;Decode(s);
        }catch{fetching=false;Failed();}
    }
    void Decode(string s){
        choices=Route.Decode(s);
        if(choices.Count==0)throw new InvalidDataException();
        status="";Render(false);
    }
    void Failed(){choices=null;status="No readable tree. Use Copy on pobb.in, then Paste PoB code, or open a .build file.";Render(false);}
}
}
