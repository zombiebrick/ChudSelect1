namespace ChudSelect.Frontend
{
    // AramItems.cs names the damage school declared in SharedBattle.cs.
    // The standalone item harness compiles without the battle, so mirror the enum here.
    public enum DamageKind : byte { Physical, Magic, True, Poison, Burn }
}
