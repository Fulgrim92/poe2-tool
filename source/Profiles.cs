using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Ember {
public partial class Overlay {
    static readonly string SettingsHome=Path.GetDirectoryName(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmberGuide","settings.json"));
    const string DefaultName="Default";
    static string ProfilePath(string label){
        if(!System.Text.RegularExpressions.Regex.IsMatch(label??"",@"\A[A-Za-z0-9 _-]{1,36}\z")||label.Trim()!=label)throw new InvalidDataException("Use letters, numbers, spaces or hyphens.");
        return Path.Combine(SettingsHome,label.Equals(DefaultName,StringComparison.OrdinalIgnoreCase)?"settings.json":"player-"+label+".json");
    }
    string player=DefaultName;
    void ChooseSaved(){
        try{
            string name=File.ReadAllText(Path.Combine(SettingsHome,"active.txt"));
            if(File.Exists(ProfilePath(name))){player=name;Prefs=ProfilePath(name);}
        }catch{}
    }
    void Profiles(){
        Section("LOCAL PROGRESS    /    "+player);
        Add(content,Txt("Keep checklists, notes, trees and meter settings separate. Select the matching profile when changing characters.",12,Dim,false,5));
        var row=Row();row.Margin=new Thickness(0,7,0,0);
        var names=new List<string>{DefaultName};
        try{names.AddRange(Directory.GetFiles(SettingsHome,"player-*.json").Select(f=>Path.GetFileNameWithoutExtension(f).Substring(7)));}catch{}
        var field=new ComboBox{IsEditable=true,ItemsSource=names,Text=player,Height=29,Width=178,VerticalContentAlignment=VerticalAlignment.Center};
        Add(row,field);Add(row,Btn("Create / switch",()=>SelectProfile(field.Text.Trim()),125),6);Add(content,row);
    }
    void SelectProfile(string name){
        if(name.Equals(player,StringComparison.OrdinalIgnoreCase))return;
        if(fetching||Inspecting){status="Wait for the current inspection or import to finish.";Render(true);return;}
        try{
            string dest=ProfilePath(name);
            var data=File.Exists(dest)?new JavaScriptSerializer().Deserialize<Progress>(File.ReadAllText(dest)):new Progress{Auto=false};
            if(!Usable(data))throw new InvalidDataException("Unreadable profile.");
            Save();
            Directory.CreateDirectory(SettingsHome);
            File.WriteAllText(Path.Combine(SettingsHome,"active.txt"),name);
            combat.Close();follow.Stop();StopDemo();
            foreach(int i in Enumerable.Range(0,10))if(p.Imports.ContainsKey(i.ToString()))Route.Set(i,p,null);
            p=data;Prefs=dest;player=name;
            p.Auto=false;p.LogConsent=false;p.LogPosition=-1;p.AuraEnabled=false;p.AuraConfigured=true;
            Combat.Restore(p,true);Route.Restore(p);
            LiveServices();
            pins.Clear();ClearOffers();Data.Clear();choices=null;Route.Reference=null;reader=new LogReader();sample="";filterStatus="";report="";logError=false;
            liveStage=-1;liveLevel=-1;prompt="";cutType="Skill";followPreview=true;preview=stage;tab=0;
            status=player+" selected. Enable log tracking and Aura when ready.";Save();Render(false);
        }catch{status="Could not switch. Use 1–36 letters, numbers, spaces, underscores or hyphens.";Render(true);}
    }
    public static void WriteProgress(string file,Progress data){
        string temp=file+".tmp-"+Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,new JavaScriptSerializer().Serialize(data));
        try{
            if(File.Exists(file))File.Replace(temp,file,File.Exists(file+".before-5.1")?null:file+".before-5.1");
            else File.Move(temp,file);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static bool Usable(Progress a){
        return a!=null&&a.RoutesChecked!=null&&a.Helpers!=null&&a.SupportsChecked!=null&&a.Notes!=null&&a.Notes.Length==10&&a.Stage>=0&&a.Stage<10&&a.Level>=1&&a.Level<=100&&a.Done!=null&&a.Cleared!=null&&a.KnownAreas!=null&&a.Visited!=null&&a.Started!=null&&a.Started.Length==7&&a.Zone!=null&&a.Reserve>=0;
    }
    void LiveServices(){
        combat=new Combat(this,p);
        follow=new Follow(this,p);
        WatchStart();
        follow.Changed=()=>{if(!PlannerOpen){status=follow.State;if(PanelShown)Render(true);}};
    }
}
}
