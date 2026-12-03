namespace FellowshipSim.Core.Domain;

/// <summary>
/// One member of a fight's party: its name, role, the name of its hero record, and its Stamina and Armor. A member with
/// role <see cref="Role.Tank"/> and <see cref="DamageTaken"/> takes each enemy hit as its raw amount times the share of the
/// hit's class (<see cref="SimulationContext.DealDamageTo"/>); null takes each hit through the damage-taken formula. A tank
/// member's hero gives its effects on the other members (<see cref="TankMemberEffects.For"/>). <see cref="OwnDamageTaken"/> is
/// the share of the formula's damage a member takes for its own mitigation and healing (<see cref="DpsMemberDamageTaken"/> for
/// a DPS member of a party line); 1 for none. <see cref="PrimaryStat"/> and the ratings are the member's totals, every bonus
/// of its gear, gems and talents counted in, as its character sheet shows them; 0 for none.
/// </summary>
public sealed record PartyMemberSpec(string Name, Role Role, string Hero, double Stamina, double Armor, DamageTakenShares? DamageTaken = null,
    double OwnDamageTaken = 1.0, double Sustain = 1.0, double PrimaryStat = 0, double CritRating = 0, double HasteRating = 0,
    double ExpertiseRating = 0, double SpiritRating = 0);
