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
        Check(!full.Buy(8) && full.Buy(9) && !full.Owns(1),"upgrade at capacity");
        Check(!full.Sell(-1) && !full.Sell(6) && !full.Buy(0) && !full.Buy(-1) && !full.Buy(256),"bounds");
        var overlap=Start("rat",9,1,12);
        Check(overlap.Buy(21) && overlap.Owns(1) && !overlap.Owns(9) && !overlap.Owns(12),"parent first");
        foreach(string champ in new[]{"burger","rat","pickle","crab","kaiser"})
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
        Near(Start("crab",2).Deal(100,1,1),107,"magic");
        Near(Start("kaiser",3).Deal(100,4,1),108,"essence");
        Near(Start("burger",2).Deal(100,1,1),103.5f,"hybrid");
        Near(Start("pickle",3).Deal(100,1,1),102,"sword");
        Near(Start("rat",25).Deal(100,0,1,true),162,"siege");
        Near(Start("rat",26).Deal(100,0,.4f),115,"threshold");
        Near(Start("rat",26).Deal(100,0,.39f),145,"execute");
        Near(Start("rat",6).Take(106),100,"ward");
        Near(Start("rat",7).Restore(100),3,"leech");
        Near(Start("crab",3,8).Support(100),112,"support");
        Check(AramItems.All.Length<=64,"recipe mask capacity");
        var walker=Start("rat",38);
        Check(walker.Haste==12 && walker.Price(39)==-1 && walker.Price(37)==-1 && !walker.Buy(37),"one pair of boots");
        var sandals=Start("rat",37);
        Check(sandals.Haste==8 && sandals.Price(41)==750 && sandals.Buy(41) && sandals.Haste==12 && !sandals.Owns(37),"boots upgrade");
        var first=Start("rat");
        first.Gold=350;
        Check(first.QuickBuy(16) && first.Owns(1),"Daniel prefers physical");
        var caster=Start("crab");
        caster.Gold=350;
        Check(caster.QuickBuy(16) && caster.Owns(2),"Kacper prefers magic");
        var pinned=Start("rat",9);
        pinned.Gold=500;
        Check(pinned.QuickBuy(21) && !pinned.Owns(1) && !pinned.Owns(7) && pinned.Owns(9),"owned branch pruned");
        var combine=Start("rat",1,7,2,3,5,8);
        combine.Gold=550;
        Check(combine.QuickBuy(21) && combine.Owns(9) && combine.Owns(6) && combine.Gold==0,"freed slot and exact credit");
        Check(!combine.QuickBuy(-1) && !combine.QuickBuy(99) && !combine.QuickBuy(9),"quick bounds");
        foreach(string champion in new[]{"rat","burger","crab","pickle","kaiser"})
        for(int id=1;id<AramItems.All.Length;id++)
        for(int gold=0;gold<=2600;gold+=50)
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

