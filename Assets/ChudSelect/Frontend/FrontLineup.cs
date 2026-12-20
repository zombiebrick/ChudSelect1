using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        readonly HeroStage[] guests=new HeroStage[PartySession.Capacity-1];
        readonly PartyMember[] seats=new PartyMember[PartySession.Capacity];
        int occupied;
        void ClearGuests()
        {
            occupied=0;
            for(int i=0;i<guests.Length;i++) { guests[i]?.Dispose(); guests[i]=null; }
        }
        void UpdateGuests(float dt)
        {
            occupied=0;
            if(party.Connected && party.Me!=null)
            {
                seats[occupied++]=party.Me;
                foreach(var member in party.Members)
                    if(member.Id!=party.Me.Id) seats[occupied++]=member;
            }
            for(int i=0;i<guests.Length;i++)
            {
                if(i+1>=occupied)
                {
                    guests[i]?.Dispose();guests[i]=null;continue;
                }
                guests[i]??=new HeroStage(i+1);
                guests[i].Show(seats[i+1].Champion);
                guests[i].Tick(dt,0);
            }
        }

        void DrawLineup()
        {
            float span=Min(960,w-570);
            for(int i=occupied-1;i>=0;i--)
            {
                bool front=i==0;
                float offset=occupied==2?(front?-.17f:.17f):occupied==4?(i==0?-.128f:i==1?.128f:i==2?-.378f:.378f):
                    i==0?0:(i%2==0?1:-1)*(occupied==3?.31f:i<3?.211f:.397f);
                float size=(occupied>=4?.926f:.884f)*Min(h*.75f,span*(occupied==5?.436f:occupied==4?.50f:occupied==3?.61f:.74f));
                if(!front)size*=Abs(offset)>.35f?.84f:.92f;
                float x=cx+offset*span;
                float bottom=h-92-(front?0:Abs(offset)>.35f?116:54);
                float y=bottom-size;
                Pic(new Rect(x-size/2,y,size,size),front?stage.Image:guests[i-1].Image,Color.white);
                if(solo)continue;
                var member=seats[i];
                float width=Min(196,span/occupied-(occupied==5?17:8));
                float sy=Max(82,y+size*.09f-58);
                float left=x-width/2;
                Fill(left,sy,width,49,A(ink,.89f)); Fill(left,sy+48,width,1,member.Ready?teal:gold);
                bool kick=party.IsHost&&!front&&phase==PartyPhase.Lobby;
                Text(left+3,sy+2,width-(kick?25:6),24,member.Name,member.Name.Length>12?13:16,ivory);
                Text(left,sy+25,width,20,(member.Id==1?"HOST":front?"YOU":"GUEST")+(solo?"":member.Ready?"   /   READY":"   /   WAITING"),11,member.Ready?teal:gold);
                if(kick && Button(left+width-22,sy,22,23,"×",false,16))party.Kick(member.Id);
            }
        }
    }
}
