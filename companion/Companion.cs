using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Input;

[assembly: AssemblyTitle("Ember Companion")]
[assembly: AssemblyDescription("Offline stage and passive planner for Path of Exile 2")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]

namespace EmberCompanion {
public class Atlas { public Stage[] guide {get;set;} public Dictionary<string,Node> nodes {get;set;} }
public class Node {
    public double x {get;set;} public double y {get;set;} public int r {get;set;}
    public string name {get;set;} public string stats {get;set;} public string[] links {get;set;}
}
public class Stage {
    public string title {get;set;} public string note {get;set;} public string[] steps {get;set;}
    public Gem[] skills {get;set;} public Item[] items {get;set;} public string[] bridge {get;set;}
}
public class Gem { public string name {get;set;} public int min {get;set;} public int max {get;set;} public Gem[] links {get;set;} }
public class Item { public string slot {get;set;} public string text {get;set;} public int min {get;set;} public bool unique {get;set;} }
public class Journal {
    public int Stage, Done, Bonus, Level=1;
    public List<string> Marked=new List<string>();
    public bool Pinned=true;
}
public class Guide : Window {
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static byte[] Data(string name){
        using(var file=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(var bytes=new MemoryStream()){file.CopyTo(bytes);return bytes.ToArray();}
    }
    static readonly Atlas book=json.Deserialize<Atlas>(System.Text.Encoding.UTF8.GetString(Data("guide")));
    static readonly string journal=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmberCompanion","progress.json");
    static readonly string folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","Path of Exile 2","BuildPlanner");
    static string PlanName(int i){return "Ember "+(i+1).ToString("00")+" - "+book.guide[i].title+".build";}
    readonly bool testing;
    Journal p=new Journal();
    int tab;
    bool compact,edited;
    Stage current {get{return book.guide[p.Stage];}}
    int Budget {get{return p.Level-1+p.Bonus;}}
    static int Limit(int x,int a,int b){return Math.Max(a,Math.Min(x,b));}
    static Brush Color(string s){var b=(Brush)new BrushConverter().ConvertFromString(s);b.Freeze();return b;}
    static readonly Brush bg=Color("#10161B"),surface=Color("#1B242B"),line=Color("#38444C"),gold=Color("#F4C177"),
       cream=Color("#F4EEE0"),dim=Color("#B4BFC2"),jade=Color("#83DEC5"),rust=Color("#B97941");
    static TextBlock Text(string text,double size=14,Brush color=null,bool heading=false){
        return new TextBlock{Text=text,Foreground=color??cream,FontSize=size,FontFamily=new FontFamily(heading?"Georgia":"Segoe UI"),
             TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,4)};
    }
    static Button Btn(string label,Action action,bool primary=false){
        var b=new Button{Content=label,Foreground=primary?bg:cream,Background=primary?gold:surface,
          BorderBrush=primary?gold:line,Padding=new Thickness(8,5,8,5),MinHeight=29,Margin=new Thickness(2),
          FontSize=13,FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand};
        b.Click+=delegate{action();};return b;
    }
    static Border Box(UIElement content,Brush fill=null){
        return new Border{Child=content,Background=fill??surface,CornerRadius=new CornerRadius(6),
            Margin=new Thickness(0,4,0,6),Padding=new Thickness(12,9,12,9)};
    }
    static UniformGrid Row(params UIElement[] children){
        var g=new UniformGrid{Rows=1};foreach(var c in children)g.Children.Add(c);return g;
    }
    static TextBox Entry(){
        return new TextBox{Background=surface,Foreground=cream,BorderBrush=line,Padding=new Thickness(6,3,6,3),FontSize=14,
            MaxLength=3,Margin=new Thickness(0,0,5,0),VerticalContentAlignment=VerticalAlignment.Center};
    }
    static StackPanel Field(string title,TextBox input){
        var s=new StackPanel();s.Children.Add(Text(title,11,dim));s.Children.Add(input);return s;
    }
    readonly StackPanel root=new StackPanel(),body=new StackPanel();
    readonly TextBox level=Entry(),bonus=Entry(),done=Entry();
    readonly TextBlock status=Text("",11,dim);
    readonly ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    readonly ComboBox stages=new ComboBox{FontSize=14,Padding=new Thickness(6),Margin=new Thickness(0,5,0,4),MinHeight=30};
    readonly Button[] tabs=new Button[4];
    readonly Button pin,fold,install;
    readonly UIElement settings;
    readonly TextBlock mini=Text("",13,jade);
    string asks="",unit="ex";
    double normalHeight=685;
    public Guide(bool test){
        testing=test;
        if(!test)try{if(File.Exists(journal)&&new FileInfo(journal).Length<100000)p=json.Deserialize<Journal>(File.ReadAllText(journal))??p;}catch{p=new Journal();}
        p.Stage=Limit(p.Stage,0,9);p.Level=Limit(p.Level,1,100);p.Bonus=Limit(p.Bonus,0,40);
        if(p.Marked==null)p.Marked=new List<string>();
        Title="Ember Companion";Background=bg;Width=412;MinWidth=362;MinHeight=310;Height=normalHeight;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;Topmost=p.Pinned;
        UseLayoutRounding=true;
        var panel=new DockPanel{Margin=new Thickness(14,9,14,9)};
        Content=panel;DockPanel.SetDock(root,Dock.Top);panel.Children.Add(root);
        DockPanel.SetDock(status,Dock.Bottom);panel.Children.Add(status);
        install=Btn("Add plans to PoE 2…",Install);
        DockPanel.SetDock(install,Dock.Bottom);panel.Children.Add(install);
        scroll.Content=body;panel.Children.Add(scroll);
        var header=new DockPanel();
        pin=Btn("Pin",()=>{Topmost=p.Pinned=!p.Pinned;Save();UpdateLabels();});
        fold=Btn("Compact",()=>{
            ApplyInputs();
            if(!compact)normalHeight=Height;
            compact=!compact;Height=compact?393:normalHeight;ShowPage();
        });
        DockPanel.SetDock(fold,Dock.Right);header.Children.Add(fold);
        DockPanel.SetDock(pin,Dock.Right);header.Children.Add(pin);
        header.Children.Add(Text("Ember",23,gold,true));root.Children.Add(header);
        var form=new StackPanel();
        stages.ItemsSource=book.guide.Select((g,i)=>(i+1).ToString("00")+"    "+g.title).ToArray();
        stages.SelectedIndex=p.Stage;
        stages.SelectionChanged+=delegate{if(stages.SelectedIndex>=0&&p.Stage!=stages.SelectedIndex)Change(stages.SelectedIndex);};
        form.Children.Add(stages);
        var apply=Btn("Apply",Apply,true);apply.VerticalAlignment=VerticalAlignment.Bottom;
        form.Children.Add(Row(Field("LEVEL",level),Field("BONUS PTS",bonus),Field("STEPS DONE",done),apply));
        foreach(TextBox field in new[]{level,bonus,done}){
            field.TextChanged+=delegate{edited=true;};
            field.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Apply();e.Handled=true;}};
        }
        settings=form;root.Children.Add(form);root.Children.Add(mini);
        var nav=new UniformGrid{Rows=1,Margin=new Thickness(0,6,0,5)};
        string[] labels={"Tree","Gems","Gear","Price"};
        for(int i=0;i<4;i++){int j=i;tabs[i]=Btn(labels[i],()=>{ApplyInputs();tab=j;ShowPage();});nav.Children.Add(tabs[i]);}
        root.Children.Add(nav);
        ShowPage();
    }
    void Save(){
        if(testing)return;
        try{
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(journal));
            File.WriteAllText(journal,json.Serialize(p));
        }catch{status.Text="Could not save your progress. Session only.";}
    }
    static int Read(TextBox field,int fallback,int low,int high){
        int n;return int.TryParse(field.Text,out n)?Limit(n,low,high):fallback;
    }
    void ApplyInputs(){
        if(!edited)return;
        p.Level=Read(level,p.Level,1,100);p.Bonus=Read(bonus,p.Bonus,0,40);p.Done=Read(done,p.Done,0,current.steps.Length);
        edited=false;Save();
    }
    void Apply(){ApplyInputs();ShowPage();}
    void Change(int stage){
        ApplyInputs();var before=current.steps;p.Stage=stage;int same=0;
        while(same<p.Done&&same<current.steps.Length&&before[same]==current.steps[same])same++;
        p.Done=same;Save();ShowPage();
    }
    void UpdateLabels(){
        pin.Content=p.Pinned?"Pinned ✓":"Pin";
        pin.Foreground=p.Pinned?jade:cream;
        fold.Content=compact?"Expand":"Compact";
        settings.Visibility=compact?Visibility.Collapsed:Visibility.Visible;
        install.Visibility=settings.Visibility;
        mini.Visibility=compact?Visibility.Visible:Visibility.Collapsed;
        mini.Text=current.title+"   ·   Lv "+p.Level+"   ·   "+p.Done+" confirmed";
    }
    void ShowPage(){
        p.Done=Limit(p.Done,0,current.steps.Length);UpdateLabels();
        level.Text=p.Level.ToString();bonus.Text=p.Bonus.ToString();done.Text=p.Done.ToString();edited=false;
        for(int i=0;i<4;i++){
            tabs[i].Foreground=i==tab?bg:dim;tabs[i].Background=i==tab?gold:surface;
        }
        body.Children.Clear();scroll.ScrollToTop();
        status.Text="Offline   ·   Manual progress   ·   "+current.title;
        if(tab==0)Route();else if(tab==1)Gems();else if(tab==2)Gear();else Prices();
        if(!compact){
            body.Children.Add(Box(Text(current.note,13,dim)));
            body.Children.Add(Text("Press P in PoE 2 and select the matching Ember plan. Set Steps done to your progress on this route. Review sockets, weapon sets, ascendancy and respecs separately.",12,dim));
        }
    }
    void Install(){
        if(testing)return;
        if(MessageBox.Show(this,"Add the ten .build files to:\n"+folder+"\n\nExisting files will be kept. Select the matching stage in PoE 2's Build Planner.","Add native build plans",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        int added=0,conflicts=0;
        try{
            added=WritePlans(folder,out conflicts);
            status.Text="Added "+added+" plans. "+conflicts+" different files left untouched.";
        }catch(Exception e){MessageBox.Show(this,"Plan export stopped. Existing files were kept.\n"+e.Message,"Build Planner");}
    }
    static int WritePlans(string target,out int conflicts){
        int added=0;conflicts=0;
            Directory.CreateDirectory(target);
            for(int i=0;i<10;i++){
                string file=System.IO.Path.Combine(target,PlanName(i));
                byte[] bytes=Data("plan"+(i+1));
                if(File.Exists(file)){
                    if(new FileInfo(file).Length!=bytes.Length||!File.ReadAllBytes(file).SequenceEqual(bytes))conflicts++;
                    continue;
                }
                using(var output=File.Open(file,FileMode.CreateNew,FileAccess.Write))output.Write(bytes,0,bytes.Length);
                added++;
            }
        return added;
    }
    static Canvas Map(Stage stage,int pos){
        var plot=new Canvas{Width=350,Height=164,ClipToBounds=true,Background=bg};
        var nodes=book.nodes;
        var center=nodes[stage.steps[Math.Min(stage.steps.Length-1,pos)]];
        Func<Node,double> x=n=>175+(n.x-center.x)*.29,y=n=>82+(n.y-center.y)*.29;
        var ids=stage.steps.Select((id,i)=>new{id,i}).ToDictionary(k=>k.id,k=>k.i);
        foreach(var id in stage.steps){
            var n=nodes[id];int i=ids[id];
            foreach(string k in n.links){
                if(!ids.ContainsKey(k)||ids[k]>=i)continue;
                Node t=nodes[k];
                plot.Children.Add(new Line{X1=x(n),Y1=y(n),X2=x(t),Y2=y(t),StrokeThickness=2,Stroke=i<pos?jade:i==pos?gold:line});
            }
        }
        foreach(var id in stage.steps){
            Node n=nodes[id];int i=ids[id];double cx=x(n),cy=y(n);
            if(cx< -20||cy< -20||cx>370||cy>184)continue;
            bool next=i==pos;
            int r=next?12:n.r==2?9:7;
            Action<FrameworkElement,double,double> put=(element,w,h)=>{
                element.Width=w;element.Height=h;Canvas.SetLeft(element,cx-w/2);Canvas.SetTop(element,cy-h/2);plot.Children.Add(element);
            };
            if(next)put(new Ellipse{Stroke=rust,StrokeThickness=2},34,34);
            put(new Ellipse{Fill=next?gold:i<pos?jade:surface,Stroke=next?cream:i<pos?jade:dim,StrokeThickness=1.5,ToolTip=(i+1)+" · "+n.name},2*r,2*r);
            if(i>=pos&&i<pos+3)put(new TextBlock{Text=(i-pos+1).ToString(),TextAlignment=TextAlignment.Center,FontSize=11,Foreground=next?bg:cream,IsHitTestVisible=false},16,16);
        }
        return plot;
    }
    void Advance(int delta){
        if(edited){Apply();return;}
        if(delta<0&&p.Done>0)p.Done--;
        else if(delta>0&&p.Done<Math.Min(current.steps.Length,Budget))p.Done++;
        Save();ShowPage();
    }
    void Route(){
        var steps=current.steps;int i=p.Done;bool complete=i==steps.Length,ready=!complete&&i<Budget;
        var card=new StackPanel();
        card.Children.Add(Text((complete?"ROUTE COMPLETE":ready?"NEXT PASSIVE":"PREVIEW")+"     /     "+i+" of "+steps.Length+" confirmed",12,jade));
        if(!complete){
            var next=book.nodes[steps[i]];
            card.Children.Add(Text(next.name,21,gold,true));
            card.Children.Add(Text((current.bridge.Contains(steps[i])?"Inferred path · verify in game. ":"")+(next.stats==""?"Travel node":next.stats),14));
        }
        card.Children.Add(Text(complete?"Check your next build stage.":ready?(Math.Min(Budget,steps.Length)-i)+" due on this route. Check available points.":"No points due. Check your level and bonus.",12,dim));
        body.Children.Add(Box(card));
        var back=Btn("Undo",()=>Advance(-1));back.IsEnabled=i>0;
        var confirm=Btn(complete?"Complete":"Taken ✓",()=>Advance(1),true);confirm.IsEnabled=ready;
        var up=Btn("+ Level",()=>{ApplyInputs();p.Level=Math.Min(p.Level+1,100);Save();ShowPage();});up.IsEnabled=p.Level<100;
        body.Children.Add(Row(back,confirm,up));
        if(!complete){
            if(!compact){
                body.Children.Add(new Viewbox{Child=Map(current,i),Stretch=Stretch.Uniform,MaxHeight=168,Margin=new Thickness(0,6,0,4)});
                body.Children.Add(Text("1   Next      2–3   Later      Mint   Confirmed",12,dim));
            }
            for(int j=i+1;j<Math.Min(i+3,steps.Length);j++)body.Children.Add(Text((j-i+1)+"   "+book.nodes[steps[j]].name,14));
        }else if(p.Stage<9)body.Children.Add(Btn("Next stage →",()=>stages.SelectedIndex=p.Stage+1));
    }
    void Gems(){
        body.Children.Add(Text("Mark gems as you socket them.",13,dim));
        foreach(var g in current.skills){
            var stack=new StackPanel();
            stack.Children.Add(Text(g.name,18,gold,true));
            foreach(var item in new[]{g}.Concat(g.links)){
                string key=g.name+" / "+item.name;
                int min=Math.Max(item.min,g.min);
                bool late=p.Level<min,past=p.Level>Math.Min(g.max,item.max);
                var b=new CheckBox{Content=(item==g?"Main gem":item.name)+(late?"   ·   Lv "+min:past?"   ·   Past":""),IsChecked=p.Marked.Contains(key),IsEnabled=!late&&!past,Foreground=p.Marked.Contains(key)?jade:cream,Margin=new Thickness(1,4,0,4),FontSize=14};
                b.Click+=delegate{
                    if(b.IsChecked==true){if(!p.Marked.Contains(key))p.Marked.Add(key);b.Foreground=jade;}
                    else {p.Marked.Remove(key);b.Foreground=cream;}
                    Save();
                };
                stack.Children.Add(b);
            }
            body.Children.Add(Box(stack));
        }
    }
    void Gear(){
        body.Children.Add(Text("Shop targets   ·   Check required level and rolls",13,dim));
        foreach(var item in current.items){
            var stack=new StackPanel();var lines=item.text.Split('\n');
            stack.Children.Add(Text(item.slot+(item.unique?"    ·    Unique":"")+(item.min>p.Level?"    ·    Lv "+item.min:""),12,jade));
            stack.Children.Add(Text(lines[0],18,gold,true));
            foreach(var s in lines.Skip(1))stack.Children.Add(Text(s.Trim(),13));
            body.Children.Add(Box(stack));
        }
    }
    static string Median(string values,string coin){
        var prices=new List<decimal>();
        foreach(var raw in values.Split(new[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            decimal n;
            if(!decimal.TryParse(raw.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n<=0||n>1000000000m)return "Enter positive prices only";
            prices.Add(n);
        }
        prices.Sort();int count=prices.Count;
        if(count<3)return "Need "+(3-count)+" more prices";
        decimal median=(prices[(count-1)/2]+prices[count/2])/2;
        return "≈ "+median.ToString("0.########",CultureInfo.InvariantCulture)+" "+coin+"   ·   "+count+" offers";
    }
    void Prices(){
        body.Children.Add(Text("Compare asking prices",21,gold,true));
        body.Children.Add(Text("Enter three or more comparable offers in one currency, separated by spaces. Match league, rolls and corruption.",14,dim));
        var values=Entry();values.MaxLength=500;values.Text=asks;values.Margin=new Thickness(0,7,0,8);
        var coins=new ComboBox{ItemsSource=new[]{"ex","div","chaos"},SelectedItem=unit,FontSize=14,Padding=new Thickness(6)};
        var result=Text(Median(asks,unit),20,gold,true);
        Action update=()=>{asks=values.Text;unit=(string)coins.SelectedItem;result.Text=Median(asks,unit);};
        values.TextChanged+=delegate{update();};coins.SelectionChanged+=delegate{update();};
        body.Children.Add(values);body.Children.Add(Row(coins,Btn("Clear",()=>values.Clear())));body.Children.Add(Box(result));
        body.Children.Add(Text("Median of your entries. No live market feed.",13,dim));
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    void Tests(){
        var dest=System.IO.Path.Combine(Environment.CurrentDirectory,"Companion-test-"+Guid.NewGuid().ToString("N").Substring(0,8));
        Directory.CreateDirectory(dest);
        Check(book.guide.Length==10,"stages");
        int count=0;
        for(int i=0;i<10;i++){
            stages.SelectedIndex=i;
            var ids=new HashSet<string>();
            foreach(var id in current.steps){
                Check(ids.Count==0?id=="spells18":book.nodes[id].links.Any(ids.Contains),"connection");
                Check(ids.Add(id),"unique route");count++;
            }
            for(int j=0;j<4;j++){tab=j;ShowPage();Check(body.Children.Count>2,"view");}
        }
        Check(Median("4 5 100","ex").StartsWith("≈ 5 ex")&&Median("1,2 2 3 4","div").StartsWith("≈ 2.5 div")&&Median("3 1","ex").StartsWith("Need"),"median");
        tab=0;stages.SelectedIndex=0;p.Level=1;p.Done=0;ShowPage();Advance(1);Check(p.Done==0,"level gate");
        level.Text="18";done.Text="17";Apply();stages.SelectedIndex=1;Check(p.Done==17,"stage continuity");
        bonus.Text="2";Apply();Advance(1);Check(p.Done==18,"next");Advance(-1);Check(p.Done==17,"undo");
        int conflicts;string path=System.IO.Path.Combine(dest,"plans");
        Check(WritePlans(path,out conflicts)==10&&conflicts==0,"add plans");
        for(int i=0;i<10;i++)Check(File.ReadAllBytes(System.IO.Path.Combine(path,PlanName(i))).SequenceEqual(Data("plan"+(i+1))),"plan mismatch");
        string sample=System.IO.Path.Combine(path,PlanName(0));File.WriteAllText(sample,"test user plan");
        Check(WritePlans(path,out conflicts)==0&&conflicts==1&&File.ReadAllText(sample)=="test user plan","preserve existing");
        foreach(bool reduced in new[]{false,true}){
            compact=reduced;ShowPage();var page=(FrameworkElement)Content;
            var size=new Size(396,reduced?353:645);
            page.Width=size.Width-28;page.Height=size.Height-18;
            page.Measure(size);page.Arrange(new Rect(size));page.UpdateLayout();
            Check(page.RenderSize.Width<=size.Width-28&&page.RenderSize.Height<=size.Height-18,"panel bounds");
            var draw=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
            var visual=new DrawingVisual();
            var brush=new VisualBrush(page){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(size),Stretch=Stretch.Fill,AutoLayoutContent=false};
            using(var dc=visual.RenderOpen()){dc.DrawRectangle(bg,null,new Rect(size));dc.DrawRectangle(brush,null,new Rect(size));}
            draw.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(draw));
            using(var stream=File.Create(System.IO.Path.Combine(dest,reduced?"compact.png":"full.png")))png.Save(stream);
        }
        Console.WriteLine("PASS 10 plans, "+count+" steps, 40 pages, level gate, undo, price medians, plan export and conflicts. "+dest);
    }
    [STAThread] public static int Main(string[] args){
        bool test=args.Length==1&&args[0]=="--check";
        try{
            var app=new Application();var window=new Guide(test);
            if(test){window.Tests();return 0;}
            return app.Run(window);
        }catch(Exception e){
            if(test)Console.WriteLine(e);else MessageBox.Show(e.Message,"Ember Companion");
            return 1;
        }
    }
}
}
