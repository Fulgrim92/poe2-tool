using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace Ember {
public partial class Overlay {
    IconEditor editor;
    void ToggleReferences(){
        try{IconLibrary.SetOnline(!IconLibrary.Online);Render(false);if(bar!=null)bar.UpdateBar();}
        catch(Exception ex){MessageBox.Show(ex.Message,"Icon preference");}
    }
    void EditIcons(){
        if(editor!=null){editor.Activate();return;}
        bool restore=!PanelShown;
        if(locked)Lock();
        WakePanel();
        try{
            editor=new IconEditor();editor.Owner=this;editor.ShowDialog();
        }finally{
            editor=null;Render(false);
            if(restore)BarOnly();
            if(bar!=null)bar.UpdateBar();
        }
    }
    sealed class IconEditor:Window {
        readonly TextBlock summary=Txt("",13,Mint,true),statusLine=Txt("",12,Gold),caption=Txt("",15,White,true),sub=Txt("",12,Dim);
        readonly ComboBox group=new ComboBox{Width=140,Height=30,VerticalContentAlignment=VerticalAlignment.Center};
        readonly CheckBox missing=new CheckBox{Content="Missing only",VerticalAlignment=VerticalAlignment.Center,Foreground=B(White)};
        readonly TextBox query=new TextBox{Height=30,Width=164,VerticalContentAlignment=VerticalAlignment.Center,Background=B(Card),Foreground=B(White),CaretBrush=B(Mint),Padding=new Thickness(5,0,4,0)};
        readonly ListBox listing=new ListBox{Background=B(Ink),BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
        readonly Border preview=Box(new Border(),"#080F17",12,5);
        BitmapSource lastShot;
        IconRecord Current {get{return listing.SelectedItem==null?null:((ListBoxItem)listing.SelectedItem).Tag as IconRecord;}}
        public IconEditor(){
            Title="Ember Guide   /   Icon reference";Width=Math.Min(883,SystemParameters.WorkArea.Width-24);Height=Math.Min(720,SystemParameters.WorkArea.Height-35);
            WindowStartupLocation=WindowStartupLocation.CenterScreen;Topmost=true;Background=B(Ink);FontFamily=new FontFamily("Segoe UI");
            var root=new DockPanel{Margin=new Thickness(20),Background=B(Ink)};
            var top=new StackPanel();
            var head=new DockPanel();Docked(head,Btn("Done",Close,80,Mint,Ink),Dock.Right);Add(head,Txt("Icon reference",23,White,true));Add(top,head);
            Add(top,Txt("Choose an entry to preview its reference. Personal images take priority. Right-click the bar to switch online icons on or off.",13,Dim,false,6));
            var buttons=Row();buttons.Margin=new Thickness(0,14,0,12);
            Add(buttons,Btn("Import ZIP",Import,108,Gold,Ink));
            Add(buttons,Btn("Export checklist",Export,132),7);
            Add(buttons,Btn("Icons folder",Folder,109),7);
            Add(buttons,Btn("Reload",()=>{IconLibrary.Reload();Refresh();},76),7);
            Add(buttons,summary,14);Add(top,buttons);
            Docked(root,top,Dock.Top);
            var bottom=Box(statusLine,Card,9,10);Docked(root,bottom,Dock.Bottom);
            statusLine.Text="Online previews use PoE2DB. Reload retries unavailable images. Quick bar images represent guide actions.";
            var right=new StackPanel{Width=271,Margin=new Thickness(14,0,0,0)};
            Add(right,caption);Add(right,sub);preview.Height=131;Add(right,preview);
            ActionRow(right,"Open source page",()=>Try(()=>{
                var r=Current;if(r==null||r.Page==null){statusLine.Text="Guide controls have no external source.";return;}
                System.Diagnostics.Process.Start(r.Page);
            }));
            ActionRow(right,"Assign PNG or JPEG",()=>Choose(false),Mint,Ink);
            ActionRow(right,"Select from screenshot",()=>Choose(true));
            ActionRow(right,"Reuse last screenshot",()=>{if(lastShot==null)statusLine.Text="Select a screenshot first.";else SelectArea();});
            ActionRow(right,"Remove assignment",Remove);
            Add(right,Txt("Only the selected region is saved. The full screenshot stays in memory until you close this window.",12,Dim,false,12));
            Add(right,Txt("ZIP imports match unique names, IDs and art filenames. Duplicates and existing assignments are skipped.",12,Dim,false,10));
            Docked(root,Scroll(right),Dock.Right);
            var left=new DockPanel();var filters=Row();filters.Margin=new Thickness(0,0,0,8);
            group.ItemsSource=new[]{"Quick bar","Skills","Supports","Equipment","Passives","Slots","All"};group.SelectedIndex=0;
            Add(filters,group);Add(filters,query,7);Add(filters,missing,10);Docked(left,filters,Dock.Top);
            missing.ToolTip="Show unlinked or unavailable entries without a local image";query.ToolTip="Search by name, artwork or exported ID";ScrollViewer.SetHorizontalScrollBarVisibility(listing,ScrollBarVisibility.Disabled);
            Add(left,listing);Add(root,left);
            Content=new ScrollViewer{Content=root,Background=B(Ink),HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
            root.MinWidth=757;
            group.SelectionChanged+=delegate{Refresh();};query.TextChanged+=delegate{Refresh();};missing.Click+=delegate{Refresh();};
            listing.SelectionChanged+=delegate{ShowSelection();};
            PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
            Refresh();
        }
        void Refresh(){
            var previous=Current;
            listing.Items.Clear();
            int filled=IconLibrary.Rows.Count(r=>r.WebUrl!=null);
            summary.Text=filled+" linked   ·   "+IconLibrary.Rows.Count(r=>IconLibrary.Direct(r))+" local   ·   "+(IconLibrary.Online?"Online":"Offline");
            string text=query.Text.Trim();
            foreach(var r in IconLibrary.Rows){
                if(group.SelectedIndex!=6&&r.Category!=(string)group.SelectedItem)continue;
                if((r.Title+" "+r.Id+" "+r.Key+" "+r.Subject+" "+r.Extra).IndexOf(text,StringComparison.OrdinalIgnoreCase)<0)continue;
                var source=IconLibrary.Source(r.Key);
                if(missing.IsChecked==true&&(source!=null||(r.WebUrl!=null&&IconLibrary.State(r)!="Unavailable")))continue;
                var row=new DockPanel{Background=B(Card),Margin=new Thickness(0,0,2,2)};
                var sample=new Border{Width=40,Height=40,Margin=new Thickness(4),Background=B("#0A111B"),CornerRadius=new CornerRadius(5)};
                if(source!=null)sample.Child=IconLibrary.Picture(source,38);
                else sample.Child=new TextBlock{Text="—",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=B(Dim)};
                Docked(row,sample,Dock.Left);
                var state=Txt(IconLibrary.State(r),11,source==null?Dim:Mint,true);
                if(source==null&&missing.IsChecked!=true)sample.Loaded+=delegate{IconLibrary.Request(r.Key,()=>{var art=IconLibrary.Source(r.Key);if(art!=null)sample.Child=IconLibrary.Picture(art,38);state.Text=IconLibrary.State(r);});};
                state.Margin=new Thickness(8,0,10,0);Docked(row,state,Dock.Right);
                var display=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0)};
                Add(display,Txt(r.Title,13.5,White,true));Add(display,Txt(r.FileName,11,Dim));
                Add(row,display);
                var item=new ListBoxItem{Content=row,Tag=r,Padding=new Thickness(2),HorizontalContentAlignment=HorizontalAlignment.Stretch};
                listing.Items.Add(item);if(r==previous)listing.SelectedItem=item;
            }
            if(listing.SelectedIndex<0&&listing.Items.Count>0)listing.SelectedIndex=0;
            if(listing.SelectedItem!=null)listing.ScrollIntoView(listing.SelectedItem);
            ShowSelection();
        }
        void ShowSelection(){
            var r=Current;var image=r==null?null:IconLibrary.Source(r.Key);
            caption.Text=r==null?"No matching entries":r.Title;
            if(r!=null&&image==null&&missing.IsChecked!=true)IconLibrary.Request(r.Key,()=>{if(Current==r)ShowSelection();});
            sub.Text=r==null?"":r.Id+(r.WebUrl==null?"":"\n"+(r.Category=="Quick bar"?"Shortcut artwork  ·  ":r.Category=="Slots"?"Slot example  ·  ":"")+r.Subject);
            if(image==null){
                var label=Txt(r==null?"":IconLibrary.State(r)=="Unavailable"?"Unavailable  ·  Check WebP support or connection":r.WebUrl==null?"Guide symbol":IconLibrary.State(r),13,Dim);label.HorizontalAlignment=HorizontalAlignment.Center;preview.Child=label;
            }else preview.Child=IconLibrary.Picture(image,104);
        }
        void Try(Action action){
            try{action();}catch(Exception e){statusLine.Text="Could not complete the change. "+e.Message;}
        }
        void Import(){
            var pick=new OpenFileDialog{Filter="Local icon pack|*.zip"};
            if(pick.ShowDialog(this)==true)Try(()=>{statusLine.Text=IconLibrary.Import(pick.FileName);Refresh();});
        }
        void Export(){
            var pick=new SaveFileDialog{Filter="Tab-separated checklist|*.tsv",FileName="EmberGuide-icons.tsv"};
            if(pick.ShowDialog(this)==true)Try(()=>{IconLibrary.Export(pick.FileName);statusLine.Text="Exported all entries with IDs, filenames and coverage.";});
        }
        void Folder(){Try(()=>{Directory.CreateDirectory(IconLibrary.Folder);System.Diagnostics.Process.Start("explorer.exe","\""+IconLibrary.Folder+"\"");});}
        void Choose(bool screenshot){
            if(Current==null)return;
            var pick=new OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg"};
            if(pick.ShowDialog(this)!=true)return;
            Try(()=>{var input=IconLibrary.ReadFile(pick.FileName,screenshot);
                if(screenshot){lastShot=input;SelectArea();}else Apply(input);
            });
        }
        void Apply(BitmapSource image){
            var record=Current;if(record==null)return;
            if(IconLibrary.Direct(record)&&MessageBox.Show(this,"Replace this assignment for "+record.Title+"?","Icon reference",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            IconLibrary.Assign(record,image);statusLine.Text="Assigned "+record.Title+"  ·  "+image.PixelWidth+" × "+image.PixelHeight+" px";Refresh();
        }
        void Remove(){
            var record=Current;if(record==null)return;
            if(!IconLibrary.Direct(record)){statusLine.Text="No direct assignment. Ember Aura can share the Ember Fusillade skill image.";return;}
            if(MessageBox.Show(this,"Remove the saved icon for "+record.Title+"? Your original input file is unchanged.","Icon reference",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            Try(()=>{IconLibrary.Remove(record);statusLine.Text="Removed "+record.Title+".";Refresh();});
        }
        void SelectArea(){
            if(Current==null)return;
            var source=lastShot;
            var dialog=new Window{Owner=this,Title="Drag around "+Current.Title,Background=B(Ink),WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=SystemParameters.WorkArea.Width*.92,Height=SystemParameters.WorkArea.Height*.88,Topmost=true};
            var panel=new DockPanel{Margin=new Thickness(10)};
            var tools=new DockPanel{Margin=new Thickness(0,0,0,10)};
            var info=Txt("Drag around the icon. Esc cancels.",14,White,true);
            Int32Rect region=Int32Rect.Empty;Point start=new Point();
            Docked(tools,Btn("Save selection",()=>{if(region.Width>=8&&region.Height>=8&&region.Width<=512&&region.Height<=512)dialog.DialogResult=true;else info.Text="Select a region between 8 and 512 px per side.";},142,Gold,Ink),Dock.Right);
            Add(tools,info);Docked(panel,tools,Dock.Top);
            var canvas=new Canvas{Width=source.PixelWidth,Height=source.PixelHeight,Background=Brushes.Black,Cursor=Cursors.Cross,ClipToBounds=true};
            Add(canvas,new Image{Source=source,Width=source.PixelWidth,Height=source.PixelHeight});
            var border=new Border{BorderBrush=B(Mint),BorderThickness=new Thickness(Math.Max(1,source.PixelWidth/1200.0)),IsHitTestVisible=false};
            Add(canvas,border);
            Action<Point> update=pt=>{
                double x=Math.Max(0,Math.Min(source.PixelWidth,pt.X)),y=Math.Max(0,Math.Min(source.PixelHeight,pt.Y));
                region=new Int32Rect((int)Math.Min(x,start.X),(int)Math.Min(y,start.Y),(int)Math.Abs(x-start.X),(int)Math.Abs(y-start.Y));
                Canvas.SetLeft(border,region.X);Canvas.SetTop(border,region.Y);border.Width=region.Width;border.Height=region.Height;
                info.Text=Current.Title+"   /   "+region.Width+" × "+region.Height+" px";
            };
            canvas.MouseLeftButtonDown+=(o,e)=>{start=e.GetPosition(canvas);canvas.CaptureMouse();update(start);};
            canvas.MouseMove+=(o,e)=>{if(canvas.IsMouseCaptured)update(e.GetPosition(canvas));};
            canvas.MouseLeftButtonUp+=(o,e)=>{if(canvas.IsMouseCaptured){update(e.GetPosition(canvas));canvas.ReleaseMouseCapture();}};
            dialog.KeyDown+=(o,e)=>{if(e.Key==Key.Escape)dialog.Close();};
            Add(panel,new Viewbox{Child=canvas,Stretch=Stretch.Uniform});dialog.Content=panel;
            if(dialog.ShowDialog()==true)Try(()=>Apply(IconLibrary.Crop(source,region)));
        }
    }
}
}
