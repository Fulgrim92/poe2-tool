using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
namespace Ember {
public partial class Overlay {
    const string Sky="#8CCBFF",Rose="#FF9D95",Violet="#C5AEFF",Slate="#181715";
    static string Hue(string name){
        if(name.Contains("Frost")||name.Contains("Cold"))return "#7CE1FF";
        if(name.Contains("Spark")||name.Contains("Orb")||name.Contains("Lightning")||name.Contains("Storm")||name.Contains("Tempest"))return Sky;
        if(name.Contains("Fire")||name.Contains("Ember")||name.Contains("Living Bomb")||name.Contains("Flame"))return "#FFA469";
        if(name.Contains("Spirits")||name.Contains("Remnant")||name.Contains("Convalescence"))return Mint;
        return Violet;
    }
    static string ShapeFor(string name){
        switch(name){
            case "Weapon":return "M5,28 L19,10 18,5 25,2 30,7 27,14 22,14 8,30Z M21,9 L24,5 27,8 24,11Z";
            case "Offhand":return "M16,2 L28,7 26,20 16,30 6,20 4,7Z M16,6 L9,10 11,19 16,24 21,19 23,10Z M16,10 L19,15 16,20 13,15Z";
            case "Gloves":return "M10,28 L9,22 3,14 Q2,10 6,12 L10,15 8,5 Q9,1 12,5 L14,11 14,3 Q16,0 18,3 L18,11 20,4 Q23,2 24,6 L22,13 25,8 Q28,7 28,10 L25,21 21,29Z";
            case "Helm":return "M4,24 L5,12 Q16,-5 27,12 L28,24 19,29 20,19 25,16 25,13 16,17 7,13 7,16 12,19 13,29Z M16,6 L19,10 16,14 13,10Z";
            case "Body":return "M2,11 L8,4 12,4 16,10 20,4 24,4 30,11 26,15 23,13 22,22 25,27 16,30 7,27 10,22 9,13 6,15Z M12,14 L16,24 20,14 16,18Z";
            case "Belt":return "M2,10 L10,11 11,8 21,8 22,11 30,10 30,22 22,21 21,24 11,24 10,21 2,22Z M13,11 L13,21 19,21 19,11Z";
            case "Boots":return "M10,3 L24,3 22,18 29,24 28,29 7,29 6,24 11,19Z M12,8 L21,8 21,11 12,11Z M13,14 L20,14 20,17 13,17Z";
            case "Ring":return "M11,8 L8,5 12,2 20,2 24,5 21,8 C34,14 27,30 16,30 C5,30 -2,14 11,8Z M16,11 C5,11 5,26 16,26 C27,26 27,11 16,11Z";
            case "Flask":return "M10,3 H22 V7 H20 V13 C37,28 20,30 16,30 C12,30 -5,28 12,13 V7 H10Z M14,7 V14 L9,20 23,20 18,14 V7Z";
            case "Charm":case "Amulet":return "M2,3 L5,3 16,13 27,3 30,3 20,14 25,21 16,30 7,21 12,14Z M16,17 L12,21 16,25 20,21Z";
            case "Spark":case "Lightning Bolt":case "Archmage":case "Blink":return "M17,1 L5,18 14,18 10,31 28,12 19,12 25,1Z";
            case "Frost Bomb":return "M16,1 L19,9 28,6 23,14 31,16 23,19 28,26 19,23 16,31 13,23 4,26 9,19 1,16 9,14 4,6 13,9Z M16,10 L11,16 16,22 21,16Z";
            case "Orb of Storms":case "Mana Tempest":case "Elemental Storm":return "M3,13 Q12,-5 26,9 Q10,4 3,20Z M29,19 Q20,37 6,23 Q22,28 29,12Z M16,9 L22,16 16,23 10,16Z";
            case "Ember Fusillade":return "M2,21 L10,5 8,22 5,25Z M10,25 L22,1 18,25 14,30Z M21,22 L30,8 27,24 23,26Z";
            case "Firestorm":return "M3,20 L12,6 9,21 6,23Z M11,23 L23,1 18,23 15,26Z M22,19 L30,7 27,19 24,22Z M2,27 Q16,31 30,25 Q18,35 2,27Z";
            case "Flame Wall":case "Living Bomb":case "Raging Spirits":return "M16,1 Q30,16 25,24 C20,35 3,29 5,17 L11,8 11,17 Q17,11 16,1Z M17,16 Q9,26 16,27 Q22,26 17,16Z";
            default:return "M16,1 L28,11 24,24 16,31 8,24 4,11Z M16,5 L8,12 16,25 24,12Z M16,9 L21,13 16,19 11,13Z";
        }
    }
    internal new static Border Icon(string name,double size,string color=null,string reference=null){
        string hue=color??Hue(name);
        var path=new Path{Data=ShapeData(ShapeFor(name)),Stretch=Stretch.Uniform,Fill=new LinearGradientBrush(B("#FFF4DF").Color,B(hue).Color,70),Width=size*.57,Height=size*.57};
        var frame=Box(path,Ink,0,0);frame.Width=frame.Height=size;
        frame.Background=new RadialGradientBrush(B("#6A"+hue.Substring(1)).Color,B("#191612").Color);
        frame.BorderBrush=B("#AA"+hue.Substring(1));frame.BorderThickness=new Thickness(1);
        frame.CornerRadius=new CornerRadius(size*.21);
        string key=reference??name;
        if(name.StartsWith("Bar-")||name.StartsWith("Passive-")){var mapped=IconLibrary.Find(key);if(mapped!=null)name=mapped.Title;}
        frame.ToolTip=name+"   ·   Guide symbol";
        Action show=()=>{
            var image=IconLibrary.Source(key)??IconLibrary.Source(name);
            if(image==null)return;
            frame.Background=B("#0F0D0B");frame.Child=IconLibrary.Picture(image,size-2);
            frame.ToolTip=name+"   ·   "+IconLibrary.Origin(IconLibrary.Source(key)!=null?key:name);
        };
        show();IconLibrary.Request(key,show);
        return frame;
    }
    static Border Chip(string label,string color){
        var b=Box(Txt(label,10.5,color,true),Ink,0,0);
        b.Padding=new Thickness(8,4,8,4);b.VerticalAlignment=VerticalAlignment.Center;b.HorizontalAlignment=HorizontalAlignment.Left;
        return b;
    }
    static Border Tile(UIElement child,string accent=null,int pad=13,int gap=8){
        var b=Box(child,accent==Gold?"#32271D":Card,pad,gap);
        b.BorderBrush=B(accent??Line);b.BorderThickness=new Thickness(1);
        return b;
    }
    static void Press(Border b,Action action){
        var normal=b.BorderBrush;b.Cursor=System.Windows.Input.Cursors.Hand;
        b.MouseEnter+=delegate{b.BorderBrush=B(Mint);};b.MouseLeave+=delegate{b.BorderBrush=normal;};
        b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;action();};
    }
    static DockPanel Leader(FrameworkElement symbol,string title,string sub,string color=White,double size=15){
        var row=new DockPanel();symbol.Margin=new Thickness(0,0,11,0);Docked(row,symbol,Dock.Left);
        var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Add(info,Txt(title,size,color,true));
        if(!string.IsNullOrEmpty(sub))Add(info,Txt(sub,12.5,Dim,false,3));
        Add(row,info);return row;
    }
}
}
