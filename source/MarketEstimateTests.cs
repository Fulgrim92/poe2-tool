using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ember {
internal static class MarketEstimateTests {
    public static void Run(string dir,string boots,Action<bool,string> expect){
        var now=DateTime.UtcNow;
        var cur=Economy.Parse("{\"core\":{\"primary\":\"exalted\",\"items\":[{\"id\":\"divine\",\"name\":\"Divine Orb\"}]},\"lines\":[{\"id\":\"divine\",\"primaryValue\":15.5}]}",now);
        string raw="Item Class: Stackable Currency\nRarity: Currency\nDivine Orb\n--------\nStack Size: 3/10";
        var plan=Overlay.PricePlan(raw,1,18);
        expect(Estimate.Category(plan,raw)=="Currency"&&Economy.Unit(cur)=="ex","currency category and unit");
        var quote=Economy.Match(cur,Economy.Unit(cur),plan,raw,now.AddMinutes(2));
        expect(quote.Value=="≈ 46.5 ex"&&quote.Source.Contains("2 min")&&quote.Reason.Contains("15.5 ex"),"currency stack total");
        expect(Economy.Match(cur,"ex",new TradePlan{BaseType="Exalted Orb"},"",now).Value=="≈ 0.0645 div","primary unit inverse");
        expect(Economy.Match(cur,"ex",new TradePlan{BaseType="Chaos Orb"},"",now)==null&&Economy.Match(cur,"",plan,raw,now)==null,"no invented rate");
        var data=Economy.Parse("{\"core\":{\"primary\":{\"id\":\"divine\"}},\"lines\":[{\"id\":11,\"name\":\"Example\",\"primaryValue\":2.5,\"listingCount\":3},{\"id\":12,\"name\":\"Example\",\"primaryValue\":4,\"listingCount\":8},{\"id\":13,\"name\":\"Example\",\"primaryValue\":1,\"listingCount\":2,\"corrupted\":true}]}",now);
        var item=new TradePlan{Name="Example",Slot="Staff"};
        expect(Estimate.Category(item,"")=="UniqueWeapons"&&Economy.Unit(data)=="div","unique price category");
        var unique=Economy.Match(data,"div",item,"",now);
        expect(unique.Value=="≈ 2.5 – 4 div"&&unique.Reason.Contains("11 listings"),"variant range and listings");
        expect(Economy.Match(data,"div",item,"Corrupted",now).Value=="≈ 1 div","separate corrupted listings");
        expect(Economy.Url("Test League","Currency").EndsWith("?league=Test%20League&type=Currency"),"league escaped");
        bool bad=false;try{Economy.Url("Test","../../other");}catch(InvalidDataException){bad=true;}
        expect(bad,"category allowlist");
        var gear=Overlay.PricePlan(boots,1,18);
        var offers=new[]{4,5,20}.Select(n=>Quote.Read(boots+"\nNote: ~price "+n+" exalted",1,18)).ToList();
        offers.Add(Quote.Read(boots+"\nNote: ~price 1 divine",1,18));
        offers.Add(Quote.Read(boots.Replace("10%","5%")+"\nNote: ~price 1 exalted",1,18));
        offers.Add(Quote.Read(boots+"\nCorrupted\nNote: ~price 3 exalted",1,18));
        var local=Estimate.Local(gear,boots,offers,1,18);
        expect(local.Value=="≈ 5 ex"&&local.Reason.Contains("3 similar")&&Estimate.Category(gear,boots)==null,"matching roll median, separate units");
        offers.Clear();
        expect(Estimate.Local(gear,boots,offers,1,18).Value=="No comparable prices","no ungrounded rare price");
        var card=Overlay.PriceView("Example league","Divine Orb",quote,"",()=>{},()=>{});
        card.Measure(new Size(380,500));card.Arrange(new Rect(card.DesiredSize));card.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(card.DesiredSize.Width*2),(int)Math.Ceiling(card.DesiredSize.Height*2),192,192,PixelFormats.Pbgra32);
        bitmap.Render(card);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(Path.Combine(dir,"Price-example.png")))png.Save(stream);
    }
}
}
