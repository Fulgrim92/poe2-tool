using System;
using System.Collections.Generic;
using System.Linq;
namespace Ember {
public class PriorityTests {
    public static void Run(Action<bool,string> expect){
        var state=new Progress{Level=18,Stage=1};
        var gem=Priority.NextGem(1,18,state);
        expect(gem.Label=="Ember Fusillade","main first");
        state.Done.Add(state.Key(gem));
        expect(Priority.NextGem(1,18,state).Label=="Orb of Storms","checked link");
        var raw=new[]{"Gemcutting","Firestorm","Orb of Storms","Ember Fusillade","Controlled Destruction","Rising Tempest"};
        Func<int,int,Menu> panel=(s,l)=>Menu.Classify(raw.Select(x=>new ReadLine{Text=x}).ToList(),s,l,true,true);
        var m=panel(1,18);
        expect(Priority.Skill(m,1,18,state).Name=="Orb of Storms","skip done in OCR");
        state.Done.Clear();
        expect(Priority.Skill(m,1,18,state,new HashSet<string>{"Ember Fusillade","Orb of Storms"}).Name=="Controlled Destruction","prefer a support over known active");
        expect(Priority.Skill(panel(1,13),1,13,state).Why.Contains("Living Bomb"),"eligible secondary link");
        var early=Menu.Classify(raw.Take(4).Select(x=>new ReadLine{Text=x}).ToList(),1,13,true,true);
        expect(Priority.Skill(early,1,13,state)==null,"no eligible options");
        expect(Priority.Skill(panel(2,30),2,30,state).Name!="Firestorm","level lock");
        expect(Priority.Goal(0,false).Name=="Raw Power","starter notable");
        expect(Priority.Goal(0,true)==null,"no ascendancy");
        for(int i=0;i<10;i++){
            Site focus=Priority.Goal(i,false);
            expect(focus!=null&&Plan.All[i].Ids.Contains(focus.Id),"source node "+i);
        }
        var both=new Frame();both.Nodes["witch_sorceress_notable1"]=new Spot{Gold=true};
        both.Nodes["elemental14"]=new Spot();both.Nodes["mana_regeneration14"]=new Spot();both.Nodes["cast_speed10"]=new Spot();
        var pick=Priority.Passive(both,0);
        expect(pick!=null&&pick.Id=="cast_speed10"&&pick.Why.Contains("Practiced Signs"),"branch rank");
        expect(Priority.Passive(both,0,new Frame())==null,"unstable branch");
        both.Nodes["elemental14"].Gold=true;both.Nodes["cold2"]=new Spot();
        expect(Priority.Passive(both,0).Id=="cold2","next point");
        var isolated=new Frame();isolated.Nodes["cast_speed10"]=new Spot();
        expect(Priority.Passive(isolated,0)==null,"unconnected target");
        isolated.Nodes["spells18"]=new Spot();
        expect(Priority.Passive(isolated,0).Id=="spells18","starter");
        var pins=new Dictionary<string,string>();var visit=new ShopVisit();
        Func<string,int,int,int,Menu> offer=(title,speed,lvl,gold)=>{
            var v=Verdict.Check("Rarity: Magic\n"+title+" Boots\n--------\nRequires Level "+lvl+"\n"+speed+"% increased Movement Speed",0,10);
            var menu=new Menu{Kind="Vendor",Buying=true,Wallet=1000,Item=v,Price="Cost: "+gold+" Gold"};
            visit.Observe(new Frame{Panel=menu,Level=10},pins,0);
            return menu;
        };
        expect(offer("Minor",2,3,200).Top==null,"no weak pick");
        expect(offer("Locked",30,40,100).Top==null,"no locked pick");
        expect(offer("Good",10,8,400).IsTop,"eligible");
        expect(!offer("Worse",8,5,50).IsTop,"hold top");
        expect(!offer("Expensive",10,9,500).IsTop,"price tie high");
        expect(offer("Cheap",10,5,350).IsTop,"price tie low");
        expect(offer("Faster",15,10,700).Top.V.Item=="Faster Boots","better roll");
        expect(offer("Locked",30,40,100).Top.V.Item=="Faster Boots","ignore locked");
        expect(Offer.PriceOf("Cost: 1,250 Gold")==1250&&Offer.PriceOf(null)==int.MaxValue,"cost");
        visit=new ShopVisit();pins["Boots"]="Rarity: Normal\nWorn Boots\n--------\n10% increased Movement Speed";
        expect(offer("Same",10,9,100).Top==null,"pin no gain");
        expect(offer("Upgrade",15,9,100).Top.Delta==20,"pin gain");
        expect(Offer.Same(new byte[]{1,255,1},new byte[]{1,255,1}),"tile still visible");
        expect(!Offer.Same(new byte[75],new byte[75]),"no marker on blank");
        expect(!Offer.Same(Enumerable.Range(0,75).Select(x=>(byte)(x*3)).ToArray(),new byte[75]),"tile changed");
    }
}
}
