extern alias shared;
namespace ChudSelect.Champions.Crickykaiser
{
    public static class KaiserMarkers
    {
        // Host owns row clearing, other champions' marks and the final RenderBodies/DrawMarkers calls.
        public static void Append(shared::ChudSelect.ChampionStatuses.Row row, Enemy victim)
        {
            if(victim.Health<=0)return;
            row.Add(shared::ChudSelect.ChampionStatuses.Kind.Air,(float)victim.Air,(float)victim.AirDuration);
            row.Add(shared::ChudSelect.ChampionStatuses.Kind.Slow,(float)victim.Slow,(float)victim.SlowDuration);
        }
    }
}

