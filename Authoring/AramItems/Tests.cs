using ChudSelect.Frontend;
using System;
using System.Collections.Generic;
using System.Linq;

class Tests
{
    static int count;
    static void Check(bool ok,string label)
    {
        if(!ok) throw new Exception(label);
        count++;
    }
    static void Near(float value,float expected,string label)
    {
        Check(Math.Abs(value-expected)<.001f,label);
    }
    static IEnumerable<int> Leaves(int id)
    {
        var item=AramItems.All[id];
        if(item.Parts.Length==0) yield return id;
        foreach(int p in item.Parts)
            foreach(int leaf in Leaves(p)) yield return leaf;
    }
    static AramBuild Start(string champion,params int[] items)
    {
        var b=new AramBuild(champion){Gold=30000};
        foreach(int id in items) Check(b.Buy(id),"start "+id);
        return b;
    }

    public static void Main()
    {
        var names=new HashSet<string>();
        for(int id=1;id<AramItems.All.Length;id++)
        {
            var item=AramItems.All[id];
            Check(item.Id==id && names.Add(item.Name),"identity "+id);
            Check(item.Parts.All(p=>p>0 && p<id),"acyclic "+id);
            Check(item.Parts.Sum(p=>AramItems.All[p].Price)<item.Price,"cost "+id);
            var b=new AramBuild("crab"){Gold=item.Price-1};
            Check(!b.Buy(id) && b.Gold==item.Price-1 && b.Slots.All(s=>s==0),"atomic "+id);
            b.Gold++;
            Check(b.Buy(id) && b.Gold==0 && b.Owns(id),"buy "+id);
            b.Gold=9999;
            Check(!b.Buy(id) && b.Price(id)==-1 && b.Gold==9999,"duplicate "+id);
            Check(b.Sell(0) && b.Gold==9999+item.Price*7/10 && !b.Sell(0),"sell "+id);
            if(item.Parts.Length==0) continue;
            foreach(var parts in new[]{item.Parts,Leaves(id).ToArray()})
            {
                var craft=Start("crab",parts);
                Check(craft.Price(id)==item.Price-parts.Sum(p=>AramItems.All[p].Price),"quote "+id);
                Check(craft.Buy(id) && craft.Gold==30000-item.Price && craft.Slots.Count(s=>s!=0)==1,"recipe "+id);
            }
        }
        var full=Start("rat",1,2,3,4,5,6);
        Check(!full.Buy(8) && full.Buy(21) && !full.Owns(1) && !full.Owns(6),"upgrade at capacity");
        Check(!full.Sell(-1) && !full.Sell(6) && !full.Buy(0) && !full.Buy(-1) && !full.Buy(256),"bounds");
        var pair=Start("rat",10,14,1);
        Check(pair.Price(17)==3400-1900 && pair.Buy(17) && pair.Owns(1) && !pair.Owns(10) && !pair.Owns(14),"both parts consumed");
        foreach(string champ in new[]{"burger","rat","pickle","crab","kaiser","zombiebrick"})
        {
            var b=Start(champ,5);
            Check(b.Cost(0)==0 && b.Cost(5)==0,"autos");
            if(champ=="kaiser") Check(b.Cost(1)==0,"leap");
            if(champ!="crab")
                Check(b.MaxMana==0 && Enumerable.Range(1,4).All(i=>b.Cost(i)==0),"manaless");
            else
            {
                Check(b.Spend(4) && b.Mana==b.MaxMana-b.Cost(4),"cost");
                b.Mana=4;
                Check(!b.Spend(3) && b.Mana==4,"insufficient");
                b.Tick(1);
                Check(b.Mana>4,"regen");
                b.Tick(5000);
                Check(b.Mana==b.MaxMana && b.Sell(0) && b.Mana==b.MaxMana,"cap");
            }
        }
        Near(Start("rat",1).Deal(100,5,1),106,"physical");
        Near(Start("crab",2).Deal(100,1,1),106,"magic");
        Near(Start("kaiser",2).Deal(100,4,1),106,"essence");
        Near(Start("burger",2).Deal(100,1,1),103,"hybrid");
        Near(Start("burger",21).Deal(100,1,1),115.5f,"hybrid ability");
        Near(Start("pickle",2).Deal(100,1,1),101.5f,"sword");
        Near(Start("rat",20).Deal(100,0,1,true),139,"siege");
        Near(Start("rat",23).Deal(100,0,.4f),119,"threshold");
        Near(Start("rat",23).Deal(100,0,.39f),141,"execute");
        Near(Start("rat",22).Deal(100,0,.8f),150,"opener");
        Near(Start("rat",4).Take(106),100,"ward");
        Near(Start("rat",9).Restore(100),5,"leech");
        Near(Start("rat",18,9).Restore(100),17,"leech stacks");
        Near(Start("rat",18,25,9).Restore(100),25,"leech cap");
        Near(Start("crab",2,8).Support(100),111,"support");
        Check(AramItems.All.Length<=64,"recipe mask capacity");
        var walker=Start("rat",59);
        Check(walker.Haste==12 && walker.Price(60)==-1 && walker.Price(57)==-1 && !walker.Buy(57),"one pair of boots");
        var sandals=Start("rat",57);
        Check(sandals.Haste==8 && sandals.Price(58)==800 && sandals.Buy(58) && sandals.Haste==12 && !sandals.Owns(57),"boots upgrade");
        var first=Start("rat");
        first.Gold=350;
        Check(first.QuickBuy(21) && first.Owns(1),"Daniel prefers attack damage");
        var caster=Start("crab");
        caster.Gold=350;
        Check(caster.QuickBuy(21) && caster.Owns(6),"Kacper prefers basic attacks over attack damage");
        var pinned=Start("rat",14);
        pinned.Gold=500;
        Check(!pinned.QuickBuy(17) && pinned.Owns(14) && pinned.Gold==500,"owned part kept when nothing is affordable");
        var combine=Start("rat",1,6,2,3,5,8);
        combine.Gold=3333-650;
        Check(combine.QuickBuy(21) && combine.Owns(21) && !combine.Owns(1) && !combine.Owns(6) && combine.Gold==0,"freed slots and exact credit");
        Check(!combine.QuickBuy(-1) && !combine.QuickBuy(99) && !combine.QuickBuy(21),"quick bounds");
        for(int id=1;id<AramItems.All.Length;id++)
        {
            int role=AramItems.Class(id);
            var item=AramItems.All[id];
            Check(role==0?item.Parts.Length==0 && !item.Boots:role==5?item.Boots:item.Parts.Length==2 && item.Parts.All(p=>AramItems.Class(p)==0),"class "+id);
        }
        for(int role=1;role<5;role++)
            Check(Enumerable.Range(1,AramItems.All.Length-1).Count(i=>AramItems.Class(i)==role)==10,"ten items per class "+role);
        foreach(string champion in new[]{"rat","burger","crab","pickle","kaiser","zombiebrick"})
        for(int id=1;id<AramItems.All.Length;id++)
        for(int gold=0;gold<=3700;gold+=50)
        {
            var buyer=new AramBuild(champion){Gold=gold};
            var plan=buyer.QuickPlan(id);
            Check(buyer.Gold==gold && buyer.Slots.All(s=>s==0),"preview is pure");
            Check(buyer.QuickBuy(id)==(plan.Count!=0),"preview matches purchase");
            var items=buyer.Slots.Where(s=>s>0).ToArray();
            Check(gold-buyer.Gold==plan.Cost && buyer.Gold>=0 && items.Length==plan.Count,"budget and slots");
            Check(items.All(i=>plan.Includes(i)) && items.SelectMany(i=>Leaves(i)).Distinct().Count()==items.Sum(i=>Leaves(i).Count()),"no overlapping purchases");
            Check(buyer.Owns(id)==(gold>=AramItems.All[id].Price),"finish first");
            if(!buyer.Owns(id))Check(buyer.Price(id)==AramItems.All[id].Price-plan.Cost,"full credit for partial buy");
        }
        Console.WriteLine($"{count} checks passed for {names.Count} items. Longest description {AramItems.All.Max(i=>i.Description.Length)} characters.");
    }
}

