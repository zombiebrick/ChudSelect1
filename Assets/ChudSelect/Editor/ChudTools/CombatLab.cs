using System;
using System.Linq;
using ChudSelect.Frontend;
using UnityEditor;
using UnityEngine;

namespace ChudSelect.Editor
{
    public sealed class CombatLab:EditorWindow
    {
        static readonly string[] Heroes=PartySession.Heroes.ToArray();
        static readonly string[] Actions={"Tap","Q","E","C","R","Hold + release"};
        int hero,action,hold=100;
        float range=1.6f;
        string output="";
        [MenuItem("Chud Select/Tools/Combat Sandbox")]
        static void Open()=>GetWindow<CombatLab>("Combat Sandbox");
        void OnGUI()
        {
            EditorGUILayout.LabelField("Offline practice   /   60 Hz",EditorStyles.boldLabel);
            hero=EditorGUILayout.Popup("Champion",hero,Heroes);
            action=EditorGUILayout.Popup("Input",action,Actions);
            range=EditorGUILayout.Slider("Dummy distance",range,.5f,18);
            if(action==5)hold=EditorGUILayout.IntSlider("Hold ticks",hold,1,300);
            if(GUILayout.Button("Simulate"))output=Simulate(Heroes[hero],range,action,hold,false);
            if(GUILayout.Button("Verify roster"))output=Verify();
            EditorGUILayout.HelpBox(output,MessageType.Info);
        }
        public static string Verify()=>string.Join("\n",Heroes.Select(h=>Simulate(h,1.6f,0,0,true)))+"\n"+VerifySlam();

        static string VerifySlam()
        {
            using(var party=new PartySession(true))
            {
                party.HostSolo("Workshop");party.SetMode("training");party.Pick("pickle");party.Ready(true);
                for(int i=0;i<240;i++)party.Tick(1f/60);
                using(var sim=new SharedBattle(party))
                {
                    var p=sim.Me;
                    var near=sim.Players.Single(d=>d.Id==-100);
                    near.Z=p.Z+2;
                    BattlePlayer Dummy(int id,float distance)
                    {
                        var d=new BattlePlayer {Id=id,Champion="dummy",Name="Probe",Team=near.Team,
                            X=p.X,Z=p.Z+distance,MaxHp=near.MaxHp,Hp=near.MaxHp};
                        sim.Players.Add(d);
                        return d;
                    }
                    var far=Dummy(-101,11.5f);
                    var outside=Dummy(-102,13);
                    var guarded=Dummy(-103,5);
                    guarded.Respawn=10;
                    var tower=Dummy(-4,7); // Unlocked outer structure ID.
                    tower.Structure=true;
                    int contact=-1,first=-1,last=-1;
                    for(int tick=0;tick<220;tick++)
                    {
                        sim.Step(1f/60,0,0,0,tick<105,false,false,0,12,tick==0);
                        if(p.Charges==2 && contact<0)contact=tick;
                        if(near.Hp<near.MaxHp && first<0)first=tick;
                        if(far.Hp<far.MaxHp && last<0)last=tick;
                        // Targets tick after the caster. At the end of the impact
                        // tick one of 22 air ticks has already elapsed.
                        void CheckLaunch(BattlePlayer d,int hit)
                        {
                            if(d.Airborne!=(hit>=0 && tick-hit<21) || d.Airborne && d.Y<=0)
                                throw new InvalidOperationException($"Slam launch {d.Id} tick {tick}, hit {hit}");
                        }
                        CheckLaunch(near,first);
                        CheckLaunch(far,last);
                        if(guarded.Hp<guarded.MaxHp || outside.Hp<outside.MaxHp ||
                           guarded.Airborne || outside.Airborne || tower.Airborne)
                            throw new InvalidOperationException("Slam protection or launch exclusion failed");
                    }
                    if(contact<105 || first!=contact || last!=contact+15)
                        throw new InvalidOperationException($"Slam timing · contact {contact}, near {first}, far {last}");
                    if(near.RootStacks!=2 || far.RootStacks!=2 || tower.RootStacks!=0 || guarded.RootStacks!=0 || outside.RootStacks!=0)
                        throw new InvalidOperationException("Slam must apply two marks once to each eligible target");
                    if(near.DamageSerial!=1 || far.DamageSerial!=1 || tower.DamageSerial!=1 || p.Hits!=3)
                        throw new InvalidOperationException($"Slam hit counts {near.DamageSerial}/{far.DamageSerial}/{tower.DamageSerial}");
                    return "Slam   2 m → 11.5 m in 15 ticks   22 air ticks   3 unique hits";
                }
            }
        }
        static string Simulate(string hero,float distance,int action,int hold,bool verify)
        {
            using(var party=new PartySession(true))
            {
                party.HostSolo("Workshop");party.SetMode("training");party.Pick(hero);party.Ready(true);
                for(int i=0;i<240;i++)party.Tick(1f/60);
                using(var sim=new SharedBattle(party))
                {
                    var p=sim.Me;var target=sim.Players.Single(d=>d.Id==-100);
                    if(!sim.Ready || !sim.Practice || p.Champion!=hero)throw new InvalidOperationException("Training setup "+hero);
                    target.Z=p.Z+distance;
                    int first=-1;
                    for(int i=0;i<180+(action==5?hold:0);i++)
                    {
                        bool pressed=action==0?i==0:action==5 && i<hold;
                        sim.Step(1f/60,0,0,0,pressed,false,false,i==0 && action<5?action:0,distance,i==0 && pressed);
                        if(first<0 && p.Hits>0)first=i+1;
                        if(float.IsNaN(p.Damage+p.Hp+target.Hp+p.Cd.Sum()) || p.Hp>p.MaxHp)
                            throw new InvalidOperationException("Invalid state "+hero);
                    }
                    if(verify && (first<0 || p.Damage<=0))throw new InvalidOperationException("Missing melee hit "+hero);
                    return $"{hero}   {p.Hits} hits   {p.Damage:F0} damage   first tick {first}";
                }
            }
        }
    }
}
