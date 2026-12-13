// Default sorting layer. Only character parts belong inside the Visual SortingGroup.
// Environmental VFX and HUD are siblings of the group. See Docs/Rendering/vfx.csv.
public static class UnitVisualSorting
{
    public const int Wall = -1, Floor = 0, RoomOutline = 1, Blueprint = 3, BlueprintFill = 4, FrontZone = 6;
    public const int Stair = 10, WorldObject = 12, DoorFrame = 13, Building = 15, CoreActivation = 18;
    public const int BlockBreaking = 55, GroundShadow = 60, Dust = 62, SpawnBurst = 63, GroundBlood = 70;
    public const int Corpse = 80, Selection = 89;

    // The group and body share the same baseline. Internal offsets never move the group.
    public const int BackWeapon = 98, Body = 100, FrontWeapon = 102, LeftHand = 103, RightHand = 104;
    public const int AirborneBlood = 110, ConstructionSpark = 115, Projectile = 120;

    public const int Vision = 200, CircularPerception = 201, Perception = 202;
    public const int CommandPath = 204, Destination = 205, Hover = 206;
    public const int Placement = 210, Propagation = 220, Threat = 230;
    public const int Population = 300, ObjectProgress = 310, FacilityProgress = 312;
    public const int Health = 320, BelowLabel = 330, Status = 331;
    public const int Speech = 340, SpeechBorder = 341, SpeechText = 342, Crown = 343;
    public const int TextOutline = 350, Text = 351, Fog = 1000;
}
