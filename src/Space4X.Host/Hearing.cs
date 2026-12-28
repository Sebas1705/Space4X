using Space4X.Sim;

namespace Space4X.Host;

/// <summary>What the player hears of what happens: the name of the sound, or null for silence. Rivals are heard only when it matters to the player.</summary>
public static class Hearing
{
    /// <param name="human">The player, or -1 when somebody only watches: then the great events of all empires are heard.</param>
    /// <param name="here">Whether the player owns the system or has ships in it.</param>
    public static string? Of(WorldEvent e, int human, bool here)
    {
        bool mine = e.Empire == human && human >= 0, me = human >= 0 && (mine || e.A == human), watch = human < 0; string name = "event." + e.Kind;
        return e.Kind switch
        {
            EventKind.Surveyed or EventKind.Claimed or EventKind.Colonized or EventKind.TechDone or EventKind.Signal or EventKind.Found or EventKind.RegionAsked or EventKind.RegionWarned or EventKind.RegionAnswered or EventKind.PromiseKept or EventKind.PromiseBroken or EventKind.SeatOpen or EventKind.PersonGrew or EventKind.PersonLeft or EventKind.Quarrelled => mine ? name : null,
            EventKind.Reformed => mine || watch ? name : null,
            EventKind.Decided => !mine ? null : e.B % 2 == 0 ? name : "event.DecidedBadly",
            EventKind.WarDeclared or EventKind.TreatySigned or EventKind.TreatyBroken or EventKind.PeaceSigned or EventKind.PactSigned or EventKind.PactEnded => me || watch ? name : null,
            EventKind.Joined => me || watch || e.B == human ? name : null,
            EventKind.PactOffered or EventKind.BargainOffered or EventKind.BargainRefused => human >= 0 && e.A == human ? name : null, EventKind.BargainStruck => human >= 0 && (mine || e.A == human) ? name : null,
            EventKind.SystemCeded => watch || mine || e.B == human ? name : null, EventKind.ChairTaken => mine ? name : null,
            EventKind.MootOpened or EventKind.MotionMoved or EventKind.MotionPassed or EventKind.MotionFailed or EventKind.LawEnded or EventKind.MootClosed => name, // it binds everybody
            EventKind.Met => me ? name : null, EventKind.Battle => here ? name : null,
            EventKind.SystemTaken => mine || watch ? name : e.B == human ? "event.SystemLost" : null,
            EventKind.AnchorSet or EventKind.AnchorLost => mine || watch ? name : null, EventKind.LeaveGiven or EventKind.LeaveRefused => me || watch ? name : null,
            EventKind.LeaveAsked or EventKind.WayOpening or EventKind.CrownTaken or EventKind.CrownLost => name, // everybody is asked, and everybody has to stop it
            EventKind.WorkLost => mine || e.B == human || watch ? name : null,
            EventKind.WorkBegun or EventKind.WorkStage or EventKind.EmpireFell => name, // the whole galaxy sees the light of the Threshold, and the end of an empire
            EventKind.Victory => mine || watch ? name : "event.Defeat",
            EventKind.SwarmStirred or EventKind.SwarmWoke => name, EventKind.SwarmEnded => e.Empire < 0 ? "event.SwarmLeft" : name, EventKind.StarDark or EventKind.FlockSlain => mine || watch ? name : null,
            EventKind.GlowChanged => human >= 0 && !mine && e.A == (int)Glow.Beacon ? name : null, // a light in the dark: somebody else will fight
            EventKind.DwellerMet or EventKind.GuardianHeard or EventKind.RaidSent or EventKind.Raided or EventKind.RaidBeaten => mine ? name : null, EventKind.FolkFriend => mine || human >= 0 && e.B == human ? name : null, EventKind.RaidSold => human >= 0 && (mine || e.B == human) ? name : null, EventKind.Defied => mine ? name : null,
            EventKind.FolkJoined or EventKind.FolkTaken or EventKind.LairBroken or EventKind.GuardianBroken => mine || watch ? name : null,
            EventKind.Seceded => e.B == human || watch ? name : null,
            _ => null,
        };
    }

    /// <summary>The sound of an order that was obeyed. When it brings an event that is heard at once, such as a war, that is heard instead.</summary>
    public static string Of(CommandKind order) => "order." + order;

    /// <summary>When several things happen at once only the most important is heard. A higher number wins.</summary>
    public static int Weight(string cue) => cue switch
    {
        "event.Victory" or "event.Defeat" => 9, "event.WayOpening" or "event.CrownTaken" or "event.SwarmWoke" or "event.SwarmStirred" or "event.SwarmEnded" or "event.SwarmLeft" => 8, "event.StarDark" => 7, "event.FlockSlain" or "event.GlowChanged" => 5, "event.WarDeclared" or "event.TreatySigned" or "event.AnchorLost" or "event.WorkLost" or "event.Seceded" or "event.EmpireFell" => 8, "event.SystemLost" or "event.RegionWarned" or "event.Joined" => 7,
        "event.MootOpened" or "event.MotionPassed" or "event.MotionFailed" or "event.BargainStruck" or "event.SystemTaken" or "event.PeaceSigned" or "event.PactOffered" or "event.PactSigned" or "event.PactEnded" or "event.WorkStage" or "event.WorkBegun" or "event.LeaveAsked" or "event.CrownLost" => 6,
        "event.AnchorSet" or "event.LeaveGiven" or "event.LeaveRefused" or "event.TreatyBroken" or "event.BargainOffered" or "event.BargainRefused" or "event.MotionMoved" or "event.ChairTaken" or "event.MootClosed" or "event.SystemCeded" or "event.Found" or "event.Decided" or "event.DecidedBadly" or "event.RegionAsked" or "event.SeatOpen" or "event.PersonLeft" or "event.Quarrelled" or "event.Reformed" or "event.RegionAnswered" or "event.PromiseKept" or "event.PromiseBroken" => 5,
        "event.Met" or "event.DwellerMet" or "event.RaidSent" or "event.Raided" or "event.GuardianHeard" or "event.FolkJoined" or "event.FolkTaken" or "event.LairBroken" or "event.GuardianBroken" => 7, "event.RaidBeaten" or "event.RaidSold" or "event.Defied" or "event.FolkFriend" => 6, "event.TechDone" or "event.Colonized" or "event.Signal" => 4, "event.Claimed" or "event.Battle" => 3, "event.Surveyed" => 2, _ => 1,
    };
}
