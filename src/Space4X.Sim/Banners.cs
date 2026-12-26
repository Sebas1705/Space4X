namespace Space4X.Sim;

/// <summary>What the ships of a banner do without being told: stay, free what is besieged and come back, or carry the war to the enemy.</summary>
public enum Stance { Hold, Guard, Campaign }
/// <summary>Why a banner gets no new ships, if it lacks any.</summary>
public enum Muster { Ready, Building, Ore, Power, Yards }

/// <param name="Mix">Percent of the size for each kind of ship. All zero: it answers what the enemies have.</param>
public sealed record TemplateDef(string Id, int[] Mix) { public bool Answers => Mix.All(n => n == 0); }

/// <summary>A standing plan for a fleet. The yards fill it, new ships find their own way to it, and a lost fleet is built again.</summary>
public sealed class Banner : ISynced
{
    public int Id, Template, Size, Stance, Muster;
    /// <summary>The system it rests in, or -1 for the best one nearby.</summary>
    public int Base = -1;
    /// <summary>The fleet that carries it, or -1 while there is none.</summary>
    public int Fleet = -1;
    /// <summary>A system the player has sent it to, or -1.</summary>
    public int Errand = -1;
    public void Sync(Archive a) { a.Sync(ref Id); a.Sync(ref Template); a.Sync(ref Size); a.Sync(ref Stance); a.Sync(ref Muster); a.Sync(ref Base); a.Sync(ref Fleet); a.Sync(ref Errand); }
}

public sealed partial class World
{
    public const int MaxBanners = 8, MinBanner = 10, MaxBanner = 120, MaxYardQueue = 2;
    private const int MusterDays = 10, MarchDays = 5;

    public Banner? BannerOf(int empire, int id) { foreach (var b in Empires[empire].Banners) if (b.Id == id) return b; return null; }

    /// <summary>Size of the ships that a banner has: with it, on their way to it, and in the yards.</summary>
    public (int With, int Coming, int Building) Strength(int empire, Banner b)
    {
        int with = 0, coming = 0, building = 0;
        foreach (var f in Fleets) if (f.Owner == empire && f.Banner == b.Id) { if (f.Id == b.Fleet) with += FleetSize(f); else coming += FleetSize(f); }
        foreach (var c in Colonies) if (c.Owner == empire) foreach (var o in c.Queue) if (o.Ship && o.Banner == b.Id) building += Content.Ships[o.Def].Size;
        return (with, coming, building);
    }

    /// <summary>The mix a banner is building towards, in percent of its size.</summary>
    public int[] Mix(int empire, int template)
    {
        var t = Content.Templates[template]; if (!t.Answers) return t.Mix;
        int types = Content.Ships.Length; var seen = new long[types]; bool any = false; var mix = new int[types];
        foreach (var f in Fleets) if (AtWar(empire, f.Owner)) for (int s = 0; s < types; s++) { seen[s] += (long)f.Ships[s] * Content.Ships[s].Size; any |= f.Ships[s] > 0; }
        if (!any) { Array.Fill(mix, 100 / types); return mix; }
        int common = 0; for (int s = 1; s < types; s++) if (seen[s] > seen[common]) common = s;
        int counter = Math.Max(0, Array.IndexOf(Content.Prey, common)); Array.Fill(mix, 40 / Math.Max(1, types - 1)); mix[counter] = 60; return mix;
    }

    // ---- commands ------------------------------------------------------------------------------------------------------------

    private Refusal RaiseBanner(Command c, Empire e, bool dry)
    {
        if (c.B < 0 || c.B >= Content.Templates.Length || c.C is < MinBanner or > MaxBanner) return Refusal.BadTarget;
        Fleet? f = null; if (c.A >= 0) { if (OwnFleet(c.A, c.Empire, out f) is var no && no != Refusal.None) return no; if (f.Banner > 0) return Refusal.BadTarget; }
        if (e.Banners.Count >= MaxBanners) return Refusal.Full;
        if (dry) return Refusal.None;
        int id = 1; while (e.Banners.Exists(b => b.Id == id)) id++;
        var banner = new Banner { Id = id, Template = c.B, Size = c.C, Stance = (int)Stance.Guard }; if (f is not null) { f.Banner = id; banner.Fleet = f.Id; }
        e.Banners.Add(banner); return Refusal.None;
    }

    private Refusal PlanBanner(Command c, bool dry)
    {
        if (BannerOf(c.Empire, c.A) is not { } b || c.B < 0 || c.B >= Content.Templates.Length || c.C is < MinBanner or > MaxBanner) return Refusal.BadTarget;
        if (dry) return Refusal.None;
        b.Template = c.B; b.Size = c.C; return Refusal.None;
    }

    private Refusal OrderBanner(Command c, bool dry)
    {
        if (BannerOf(c.Empire, c.A) is not { } b || !Enum.IsDefined((Stance)c.B) || c.C < -1 || c.C >= Systems.Count) return Refusal.BadTarget;
        if (c.C >= 0 && Systems[c.C].Owner != c.Empire) return Refusal.NotYours;
        if (dry) return Refusal.None;
        b.Stance = c.B; b.Base = c.C; b.Errand = -1; return Refusal.None;
    }

    private Refusal DropBanner(Command c, Empire e, bool dry)
    {
        if (BannerOf(c.Empire, c.A) is not { } b) return Refusal.BadTarget;
        if (!dry) Drop(c.Empire, e, b); return Refusal.None;
    }

    /// <summary>Its ships and those in the yards stay, without a plan.</summary>
    private void Drop(int id, Empire e, Banner b)
    {
        foreach (var f in Fleets) if (f.Owner == id && f.Banner == b.Id) f.Banner = 0;
        foreach (var c in Colonies) if (c.Owner == id) foreach (var o in c.Queue) if (o.Banner == b.Id) o.Banner = 0;
        e.Banners.Remove(b);
    }

    /// <summary>What an order by hand means for a banner: a post inside the border, an errand outside.</summary>
    private void Sent(Fleet f, int system)
    {
        if (f.Banner == 0 || BannerOf(f.Owner, f.Banner) is not { } b || b.Fleet != f.Id) return;
        if (Systems[system].Owner == f.Owner) { b.Base = system; b.Errand = -1; } else b.Errand = system;
    }

    /// <summary>Before <paramref name="b"/> joins <paramref name="a"/>: one fleet carries one banner.</summary>
    private void Join(Fleet a, Fleet b)
    {
        if (b.Banner == 0) return; var e = Empires[a.Owner]; var theirs = BannerOf(a.Owner, b.Banner)!;
        if (a.Banner == 0) a.Banner = b.Banner;
        if (a.Banner == b.Banner) { if (theirs.Fleet == b.Id) theirs.Fleet = a.Id; } else if (theirs.Fleet == b.Id) Drop(a.Owner, e, theirs);
    }

    // ---- the yards -----------------------------------------------------------------------------------------------------------

    /// <summary>Orders the ships that the banners lack, first for the one that is nearest to its size: one full fleet is worth more than two halves.</summary>
    private void FillBanners(int id)
    {
        var e = Empires[id]; int types = Content.Ships.Length, colonies = 0; bool war = Array.IndexOf(e.AtWar, true) >= 0; long reserve = war ? 0 : R.MusterReserve;
        var have = new int[e.Banners.Count][]; for (int i = 0; i < have.Length; i++) have[i] = new int[types];
        int At(int banner) { for (int i = 0; i < e.Banners.Count; i++) if (e.Banners[i].Id == banner) return i; return -1; }
        foreach (var f in Fleets) if (f.Owner == id && At(f.Banner) is >= 0 and var i) for (int t = 0; t < types; t++) have[i][t] += f.Ships[t] * Content.Ships[t].Size;
        var yards = new List<int>();
        for (int c = 0; c < Colonies.Count; c++)
        {
            var colony = Colonies[c]; if (colony.Owner != id) continue; colonies++;
            foreach (var o in colony.Queue) if (o.Ship && At(o.Banner) is >= 0 and var i) have[i][o.Def] += Content.Ships[o.Def].Size;
            if (colony.Built >= 3 && colony.Queue.Count < MaxYardQueue && Systems[SystemOf(c)].SiegeBy < 0) yards.Add(c);
        }
        yards.Sort((a, b) => Colonies[a].Population != Colonies[b].Population ? Colonies[b].Population.CompareTo(Colonies[a].Population) : a.CompareTo(b));
        var mixes = e.Banners.Select(b => Mix(id, b.Template)).ToArray(); int next = 0, most = colonies / 6 + 1;
        foreach (var b in e.Banners) b.Muster = (int)Muster.Ready;
        while (true)
        {
            int who = -1, ship = -1, least = int.MaxValue;
            for (int i = 0; i < have.Length; i++)
            {
                var b = e.Banners[i]; int all = have[i].Sum(), full = all * 100 / b.Size; if (b.Muster != (int)Muster.Ready && b.Muster != (int)Muster.Building) continue;
                int best = -1, lack = int.MinValue; for (int t = 0; t < types; t++) if (all + Content.Ships[t].Size <= b.Size && b.Size * mixes[i][t] / 100 - have[i][t] is var n && n > lack) { best = t; lack = n; }
                if (best >= 0 && -full < least) { who = i; ship = best; least = -full; }
            }
            if (who < 0) break;
            var banner = e.Banners[who]; var stop = Muster.Ready;
            if (e.Income[(int)Res.Power] < R.MusterPower || e.Stock[(int)Res.Power] < 40_000) stop = Muster.Power;
            else if (e.Stock[(int)Res.Ore] < reserve + ShipCost(id, ship)) stop = Muster.Ore;
            else if (next >= yards.Count) stop = next > 0 ? Muster.Building : Muster.Yards;
            else if (next >= most) stop = Muster.Building;
            if (stop != Muster.Ready) { for (int i = 0; i < have.Length; i++) if (have[i].Sum() < e.Banners[i].Size && have[i].Sum() + Content.Ships.Min(s => s.Size) <= e.Banners[i].Size) e.Banners[i].Muster = (int)stop; break; }
            var yard = Colonies[yards[next++]]; Pay(e, ShipCost(id, ship), dry: false); Enqueue(yard, ship: true, ship); yard.Queue[^1].Banner = banner.Id;
            have[who][ship] += Content.Ships[ship].Size; banner.Muster = (int)Muster.Building;
        }
    }

    /// <summary>New ships of a banner join it when it rests where they are built; else they set out as a fleet of their own.</summary>
    private void Deliver(int owner, int system, int ship, int banner)
    {
        if (banner == 0 || BannerOf(owner, banner) is not { } b) { Launch(owner, system, ship, 1); return; }
        Fleet? f = null; foreach (var x in Fleets) if (x.Owner == owner && x.Banner == banner && x.System == system && !x.Moving && (f is null || x.Id == b.Fleet)) f = x;
        if (f is null) Fleets.Add(f = new Fleet { Id = NextFleet++, Owner = owner, Banner = banner, System = system, Supply = R.SupplyDays, Ships = new int[Content.Ships.Length], Damage = new long[Content.Ships.Length] });
        f.Ships[ship]++; if (b.Fleet < 0) b.Fleet = f.Id;
    }

    // ---- the march -----------------------------------------------------------------------------------------------------------

    /// <summary>In peace every banner rests at its post. In war those that guard act together, and so do those on campaign.</summary>
    private void March(int id)
    {
        var e = Empires[id]; bool war = Array.IndexOf(e.AtWar, true) >= 0;
        foreach (var b in e.Banners)
        {
            if (b.Base >= 0 && Systems[b.Base].Owner != id) b.Base = -1;
            Carry(id, b);
            if (b.Errand >= 0 && FindFleet(b.Fleet) is { } f && !f.Moving && !Fighting(f) && (b.Errand == f.System ? !AtWar(id, Systems[f.System].Owner) || f.Supply < 30 : f.Supply < 30 || !Go(f, b.Errand))) b.Errand = -1;
        }
        if (war) foreach (var stance in new[] { Stance.Campaign, Stance.Guard })
            if (Pool(id, stance) is { Count: > 0 }) Lead(id, () => Pool(id, stance), concentrate: false, stance == Stance.Campaign, (k, a, b) => Lent(id, k, a, b));
        if (!war) foreach (var b in e.Banners) Share(id, e, b);
        foreach (var b in e.Banners)
        {
            Carry(id, b); if (FindFleet(b.Fleet) is not { } main || (war && b.Stance != (int)Stance.Hold)) continue;
            if (!war && b.Stance != (int)Stance.Hold && b.Errand < 0 && !main.Moving)
            {
                if (b.Base >= 0) Go(main, b.Base); else if (Systems[main.System].Owner != id || Room(id, main.System, main) < FleetSize(main)) Go(main, Haven(id, main));
            }
            foreach (var f in Fleets.ToArray())
                if (f.Owner != id || f.Banner != b.Id || f == main || f.Moving || Fighting(f)) continue;
                else if (f.System != main.System) { if (!main.Moving && SupplyLimit(id, main.System) > 0) Go(f, main.System); }
                else if (!main.Moving) { Unite(main, f); Fleets.Remove(f); }
        }
    }

    /// <summary>After a war a banner may hold ships that others lent it. What it has above its size goes to the ones that lack most.</summary>
    private void Share(int id, Empire e, Banner b)
    {
        if (FindFleet(b.Fleet) is not { Moving: false } f) return; int over = FleetSize(f) - b.Size; if (over <= 0) return;
        Banner? to = null; int lack = 0; foreach (var o in e.Banners) if (o != b && o.Stance != (int)Stance.Hold && Strength(id, o) is var (with, coming, building) && o.Size - with - coming - building is var n && n > lack) { to = o; lack = n; }
        if (to is null) return; int left = Math.Min(over, lack); var part = new Fleet { Id = NextFleet, Owner = id, Banner = to.Id, System = f.System, Supply = f.Supply, Ships = new int[f.Ships.Length], Damage = new long[f.Ships.Length] };
        for (int t = f.Ships.Length - 1; t >= 0; t--) while (f.Ships[t] > 0 && Content.Ships[t].Size <= left) { f.Ships[t]--; part.Ships[t]++; left -= Content.Ships[t].Size; }
        for (int t = 0; t < f.Ships.Length; t++) if (f.Ships[t] == 0) f.Damage[t] = 0;
        if (!part.Empty) { NextFleet++; Fleets.Add(part); }
    }

    /// <summary>The largest group carries the banner when the one that did is gone.</summary>
    private void Carry(int id, Banner b)
    {
        if (FindFleet(b.Fleet) is { } now && now.Banner == b.Id) return;
        b.Fleet = -1; b.Errand = -1; int most = 0; foreach (var f in Fleets) if (f.Owner == id && f.Banner == b.Id && FleetSize(f) > most) { most = FleetSize(f); b.Fleet = f.Id; }
    }

    private List<Fleet> Pool(int id, Stance stance)
    {
        var all = new List<Fleet>(); foreach (var f in Fleets) if (f.Owner == id && f.Banner > 0 && BannerOf(id, f.Banner) is { } b && b.Stance == (int)stance && (b.Errand < 0 || b.Fleet != f.Id)) all.Add(f);
        return all;
    }

    /// <summary>An order that a banner gives itself. Banners that meet in a war lend each other ships, and the yards make up for it later.</summary>
    private void Lent(int id, CommandKind k, int a, int b)
    {
        var f = FindFleet(a)!; if (k == CommandKind.Move) { Go(f, b); return; }
        if (k == CommandKind.Merge) { var o = FindFleet(b)!; Unite(f, o); Fleets.Remove(o); return; }
        if (Apply(new Command(k, id, a, b), Empires[id], dry: false) != Refusal.None) return;
        var part = Fleets[^1]; part.Banner = f.Banner; foreach (var other in Empires[id].Banners) if (other.Stance == BannerOf(id, f.Banner)!.Stance && !Fleets.Exists(x => x.Owner == id && x.Banner == other.Id)) { part.Banner = other.Id; break; }
    }

    private bool Go(Fleet f, int system) { if (f.System == system || Route(f.Owner, f.System, system) is not { Count: > 0 } way) return false; f.DaysToNext = 0; f.Path = way; return true; }

    private void Unite(Fleet a, Fleet b)
    {
        int sizeA = FleetSize(a), sizeB = FleetSize(b); a.Supply = (a.Supply * sizeA + b.Supply * sizeB) / (sizeA + sizeB);
        for (int i = 0; i < a.Ships.Length; i++) { a.Ships[i] += b.Ships[i]; Hurt(a, i, b.Damage[i]); }
    }
}
