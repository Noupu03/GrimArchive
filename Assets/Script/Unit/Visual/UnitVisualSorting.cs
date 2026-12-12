// World sprite draw order shared by corpses and blood effects.
// Ground blood < corpses < living unit sprites (100) < airborne blood.
public static class UnitVisualSorting
{
    public const int GroundBlood = 70;
    public const int Corpse = 80;
    public const int AirborneBlood = 110;
}
