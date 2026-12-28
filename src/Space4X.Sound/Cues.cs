namespace Space4X.Sound;

/// <summary>
/// Every sound that the game makes when something happens. The names say what they are for: order.* for each kind of order, event.* for each kind of event,
/// voice.* for each species, ui.*, and space.* for what can be heard near a battle. All of them sing in the key of the galaxy, so they never clash with its music.
/// </summary>
public static class Cues
{
    public enum Hand { None, Glass, Metal, Horn, Choir, Pluck, Radar, Reed }
    /// <param name="Notes">Half tones above the key note, one after the other.</param>
    /// <param name="Step">Seconds from one note to the next; zero plays a chord.</param>
    /// <param name="Loud">How loud: buttons are quiet, orders answer, and a war declared is heard over everything.</param>
    public sealed record Cue(string Id, Hand Hand, int[] Notes, double Step, double Loud, double Length = .35, Action<Sheet, double>? More = null, double Room = .5);

    private const double Quiet = .035, Answer = .070, News = .100, Alarm = .150;
    private static void Thud(Sheet s, double key) => s.Drum(0, 170, 66, .4, .35);
    private static Action<Sheet, double> Drums(params double[] at) => (s, _) => { foreach (double t in at) { s.Drum(t, 190, 62, .7, .42); s.Air(t, .22, 1600, 300, 1.1, .45); } };
    private static Action<Sheet, double> Rush(double from, double to, double length, double gain = .35, double side = .2) => (s, _) => s.Air(0, length, from, to, .5, gain, length * .4, -side, side * 2);
    /// <summary>Wings of glass that beat, each stroke a little farther away.</summary>
    private static Action<Sheet, double> Wings(int strokes, double step) => (s, k) => { for (int i = 0; i < strokes; i++) { double t = i * step, far = 1 - .6 * i / strokes; s.Air(t, .16, 700, 1900, .7, .5 * far, .06, i % 2 == 0 ? -.5 : .5); s.Strike(t + .05, k * (i % 3 == 0 ? 8 : 9), .10 * far, i % 2 == 0 ? .4 : -.4, (1, 1, .3), (2.76, .5, .2)); } };
    private static Action<Sheet, double> Both(Action<Sheet, double> a, Action<Sheet, double> b) => (s, k) => { a(s, k); b(s, k); };

    public static readonly Cue[] All =
    [
        // Buttons and the map
        new("ui.click", Hand.Glass, [24], 0, Quiet * .7, .05, Room: .15), new("ui.tab", Hand.Glass, [19, 24], .035, Quiet, .06, Room: .2), new("ui.star", Hand.Pluck, [24], 0, Quiet, .1, Room: .4), new("ui.fleet", Hand.Horn, [12, 12], .07, Quiet, .06, Room: .3),
        new("ui.no", Hand.Reed, [3, 0], .10, Answer * .8, .10, Room: .2), new("ui.pause", Hand.Pluck, [19, 12], .07, Quiet * 1.2, .1), new("ui.go", Hand.Pluck, [12, 19], .07, Quiet * 1.2, .1), new("ui.faster", Hand.Pluck, [12, 19, 24], .05, Quiet * 1.2, .1), new("ui.saved", Hand.Glass, [15, 22, 27], .08, Answer * .7),
        new("ui.step", Hand.Glass, [12, 19, 24], .09, Answer * .7, .12),
        new("ui.dive", Hand.Pluck, [0], 0, Quiet * 1.4, .1, Rush(300, 2400, .9)), new("ui.rise", Hand.Pluck, [7], 0, Quiet * 1.4, .1, Rush(2400, 300, .9, side: .05)),
        // Orders: work rings like metal, science like glass, ships like horns, and words like voices
        new("order.SetGovernor", Hand.Metal, [12, 15], .09, Answer), new("order.BuildFacility", Hand.Metal, [0, 7, 12], .10, Answer, More: Thud), new("order.ClearSite", Hand.Metal, [7, 0], .12, Answer * .9, More: Thud), new("order.BuildShip", Hand.Metal, [0, 0, 10], .12, Answer, More: Thud),
        new("order.Survey", Hand.Radar, [19], 0, Answer, .3), new("order.Claim", Hand.Horn, [7, 12, 15], .11, Answer, .14), new("order.Colonize", Hand.Choir, [3, 10, 15], .13, Answer, .4, Rush(400, 1500, 1)),
        new("order.Research", Hand.Glass, [12, 19, 22], .08, Answer), new("order.Move", Hand.Horn, [7, 12], .09, Answer, .10, Rush(250, 900, .7, .2)), new("order.Split", Hand.Horn, [12, 7, 15], .07, Answer, .08), new("order.Merge", Hand.Horn, [15, 7, 12], .07, Answer, .08),
        new("order.DeclareWar", Hand.Horn, [0, 0, 3], .20, News, .3, Drums(0, .2, .4)), new("order.OfferPeace", Hand.Choir, [10, 7, 3], .20, Answer, .5), new("order.Study", Hand.Radar, [15, 22], .16, Answer, .3), new("order.Decide", Hand.Glass, [10, 15], .12, Answer),
        new("order.OfferPact", Hand.Choir, [3, 7, 10], .15, Answer, .4), new("order.LeavePact", Hand.Choir, [10, 5, 0], .15, Answer, .3), new("order.BeginWork", Hand.Choir, [0, 7, 12, 19], .16, News, .7, Thud), new("order.RaiseWork", Hand.Metal, [7, 12, 19], .14, News, .5, Thud),
        new("order.SetAnchor", Hand.Metal, [-12, 0, 7], .17, News * .8, .5, Both(Thud, Drums(.34))), new("order.GiveLeave", Hand.Choir, [7, 12, 10], .15, Answer, .4),
        new("order.AnswerRegion", Hand.Choir, [7, 10], .16, Answer, .3), new("order.RaiseBanner", Hand.Horn, [0, 7, 12, 15], .12, News, .2, Drums(0)), new("order.PlanBanner", Hand.Horn, [12, 10, 12], .08, Answer, .07), new("order.OrderBanner", Hand.Horn, [0, 12], .10, Answer, .16, Thud), new("order.DropBanner", Hand.Horn, [12, 7, 0], .12, Answer, .16),
        new("order.SetGlow", Hand.Glass, [7, 14, 19], .12, Answer, .3, Rush(300, 1100, .9, .2)),
        new("order.Appoint", Hand.Choir, [0, 7, 12], .13, Answer, .4), new("order.Dismiss", Hand.Pluck, [12, 7, 3], .16, Answer, .2), new("order.Reform", Hand.Metal, [0, 7, 5, 12], .17, News * .8, .5, Drums(0, .34)), new("order.TakeSide", Hand.Reed, [7, 12], .14, Answer * .8, .14),
        new("order.OfferBargain", Hand.Pluck, [7, 12, 10], .11, Answer, .3), new("order.AnswerBargain", Hand.Pluck, [10, 12], .10, Answer, .3), new("order.TakeBack", Hand.Pluck, [12, 7], .10, Answer * .8, .2), new("order.Propose", Hand.Choir, [0, 7, 9, 12], .15, News * .8, .5, Drums(0)), new("order.Vote", Hand.Metal, [12, 19], .10, Answer, .3, Thud),
        new("order.Approach", Hand.Choir, [5, 12, 9], .14, Answer, .35),
        // Events
        new("event.DwellerMet", Hand.Pluck, [0, 7, 9, 14, 12], .22, News, .5), new("event.GuardianHeard", Hand.Choir, [-12, -5, 0, 4], .42, News * .9, 1.1), new("event.FolkFriend", Hand.Pluck, [12, 16, 19], .12, News * .8, .4), new("event.FolkJoined", Hand.Choir, [5, 9, 12, 17, 21], .17, News, .9),
        new("event.Defied", Hand.Horn, [0, 1, 0], .22, News, .3, Drums(0, .22, .44)), new("event.FolkTaken", Hand.Horn, [5, 3, 0, -2], .24, News, .4, Drums(0, .48)), new("event.RaidSent", Hand.Reed, [0, 6, 0, 7], .13, News * .9, .1, Drums(0, .26, .39)), new("event.Raided", Hand.Metal, [10, 6, 3, -2], .13, News, .3, Drums(0, .3)), new("event.RaidBeaten", Hand.Horn, [3, 7, 12], .11, News, .2, Drums(0, .22)),
        new("event.RaidSold", Hand.Reed, [12, 11, 7, 6], .16, News * .7, .12), new("event.LairBroken", Hand.Horn, [0, 7, 12, 19], .14, News, .4, Drums(0, .28, .56)), new("event.GuardianBroken", Hand.Metal, [7, 0, -5, -12], .36, News, .9, Drums(0, 1.08)),
        new("event.BargainOffered", Hand.Pluck, [7, 12, 14], .15, News, .4), new("event.BargainStruck", Hand.Glass, [7, 12, 16, 19], .10, News, .5, Thud), new("event.BargainRefused", Hand.Pluck, [12, 8, 7], .15, Answer, .3), new("event.SystemCeded", Hand.Choir, [12, 7, 10], .18, News * .8, .5),
        new("event.MootOpened", Hand.Choir, [0, 7, 12, 14, 19], .30, News, 1.2, Drums(0, .6, 1.2)), new("event.ChairTaken", Hand.Horn, [7, 12, 14], .18, News * .8, .4), new("event.MotionMoved", Hand.Choir, [7, 9, 12], .20, News * .8, .5, Drums(0, .2)), new("event.MotionPassed", Hand.Choir, [0, 7, 12, 16], .18, News, .9, Drums(0, .54)),
        new("event.MotionFailed", Hand.Choir, [12, 9, 5], .22, News * .8, .6, Drums(0)), new("event.LawEnded", Hand.Glass, [19, 12, 7], .16, Answer, .5), new("event.MootClosed", Hand.Choir, [12, 7, 5, 0], .34, News * .8, 1),
        new("event.Reformed", Hand.Choir, [0, 5, 7, 12, 17], .24, News, .9, Drums(0, .48)), new("event.SeatOpen", Hand.Pluck, [0, 7, 12, 15], .15, News, .3), new("event.PersonGrew", Hand.Glass, [12, 17, 24], .11, Answer, .3), new("event.PersonLeft", Hand.Choir, [12, 8, 5], .26, News * .8, .6), new("event.Quarrelled", Hand.Reed, [7, 3, 8, 2], .13, News * .7, .10),
        new("event.SwarmStirred", Hand.Reed, [0, 1, -5], .42, News * .8, .7, Wings(5, .9)), new("event.SwarmWoke", Hand.Choir, [-12, -11, -5, -11], .38, Alarm, .9, Both(Drums(0, .76, 1.14), Wings(12, .35))), new("event.StarDark", Hand.Glass, [19, 15, 12, 6, 0], .22, News, .3, Both(Rush(2600, 160, 1.6), Wings(5, .3))),
        new("event.FlockSlain", Hand.Glass, [27, 22, 24, 15], .06, News, .12, Both(Drums(0, .22), Wings(3, .2))), new("event.SwarmEnded", Hand.Choir, [0, 7, 12, 16, 19], .26, News, 1.2, Rush(300, 3000, 2.2)), new("event.SwarmLeft", Hand.Choir, [12, 10, 7, 12], .34, News * .8, 1.1, Wings(9, .28)), new("event.GlowChanged", Hand.Choir, [7, 12, 19], .16, News, .6, Rush(400, 2200, 1.1, .2)),
        new("event.Surveyed", Hand.Radar, [22, 27], .14, Answer, .3), new("event.Claimed", Hand.Glass, [15, 19, 22], .09, Answer), new("event.Colonized", Hand.Choir, [3, 10, 15, 19], .14, News, .7), new("event.TechDone", Hand.Glass, [12, 15, 19, 24, 27], .085, News),
        new("event.TreatySigned", Hand.Choir, [0, 7, 12, 16, 19], .26, News, 1.2, Drums(0, .52)), new("event.TreatyBroken", Hand.Glass, [15, 14, 8, 2], .09, News, .6, Drums(0, .3)),
        new("event.WarDeclared", Hand.Horn, [0, 0, 3, 0], .34, Alarm, .45, Drums(0, .34, .68, .85, 1.02)), new("event.PeaceSigned", Hand.Choir, [3, 7, 10, 15], .22, News, 1.1), new("event.Battle", Hand.Metal, [0], 0, Answer, .2, Drums(0, .17)), new("event.SystemTaken", Hand.Horn, [7, 7, 12, 15], .13, News, .24, Drums(0, .26)),
        new("event.SystemLost", Hand.Horn, [12, 10, 3, 0], .20, News, .3, Drums(0, .6)), new("event.EmpireFell", Hand.Choir, [12, 7, 3, 0], .45, News, .9, Drums(1.35)), new("event.Victory", Hand.Horn, [0, 7, 12, 15, 19, 24], .20, Alarm, .7, Drums(0, .4, .8, 1.0)), new("event.Defeat", Hand.Choir, [12, 10, 7, 5, 0], .45, News, 1.1, Drums(0, 1.8)),
        new("event.Signal", Hand.Radar, [27, 24, 31], .21, Answer, .2), new("event.Found", Hand.Glass, [5, 12, 17, 24], .18, News, More: Rush(500, 1800, 1.4)), new("event.Decided", Hand.Glass, [22, 19, 27], .13, Answer), new("event.DecidedBadly", Hand.Glass, [10, 5, 0], .18, Answer, More: Thud),
        new("event.Met", Hand.Choir, [0, 7, 14, 19, 14], .34, News, .8), new("event.PactOffered", Hand.Choir, [7, 15], .24, News, .5), new("event.PactSigned", Hand.Choir, [3, 10, 15, 22], .16, News, .8), new("event.PactEnded", Hand.Choir, [15, 10, 5], .24, News, .5), new("event.Joined", Hand.Horn, [3, 7, 10, 10], .15, News, .22, Drums(0, .45)),
        new("event.WorkBegun", Hand.Choir, [0, 7, 14, 19], .24, News, .9), new("event.WorkStage", Hand.Choir, [0, 12, 19, 24], .20, News, .8, Thud), new("event.WorkLost", Hand.Metal, [12, 7, 3, 0], .24, Alarm, .5, Drums(0, .72)),
        new("event.AnchorSet", Hand.Metal, [-12, 0, 7, 12], .18, News * .8, .6, Drums(0, .54)), new("event.AnchorLost", Hand.Metal, [7, 1, -5, -12], .20, Alarm, .4, Both(Drums(0, .6), Rush(1800, 120, 1.4))), new("event.LeaveAsked", Hand.Choir, [0, 7, 12, 11], .30, News, .8), new("event.LeaveGiven", Hand.Glass, [7, 12, 16], .12, Answer, .4), new("event.LeaveRefused", Hand.Pluck, [12, 6, 5], .16, Answer, .3, Thud),
        new("event.WayOpening", Hand.Choir, [-12, 0, 7, 12, 19, 26], .34, Alarm, 1.4, Both(Rush(120, 3600, 3.2), Drums(0, 1.02, 1.7))), new("event.CrownTaken", Hand.Horn, [0, 5, 7, 12, 12], .24, Alarm, .7, Drums(0, .48, .72, .96)), new("event.CrownLost", Hand.Horn, [12, 7, 5, -5], .26, News, .5, Drums(0, .78)),
        new("event.RegionAsked", Hand.Pluck, [7, 10, 12], .17, News, .3), new("event.RegionWarned", Hand.Pluck, [12, 10, 12, 10], .14, Alarm * .8, .2, Drums(0, .42)), new("event.RegionAnswered", Hand.Pluck, [12, 15, 19], .13, Answer, .3), new("event.PromiseKept", Hand.Pluck, [3, 10, 15, 22], .11, News, .3), new("event.PromiseBroken", Hand.Pluck, [15, 10, 3, 0], .16, News, .3, Thud), new("event.Seceded", Hand.Horn, [10, 7, 5, 0], .28, Alarm, .4, Both(Drums(0, .84), Rush(1500, 200, 1.6))),
        // The peoples, each with a throat of its own
        new("voice.sedari", Hand.Choir, [0, 0, 7], .16, Answer, .5), new("voice.okhul", Hand.Metal, [-12, -5, -12], .19, Answer, .3, Thud), new("voice.velim", Hand.Pluck, [12, 19, 15, 22, 24], .07, Answer, .1), new("voice.tarrow", Hand.Horn, [-5, 0, 7], .21, Answer, .3),
        // Near a battle
        new("space.wing", Hand.None, [0], 0, Quiet * 1.5, .1, Wings(2, .13), .7),
        new("space.needle", Hand.None, [0], 0, Quiet * 1.3, .1, (s, k) => { s.Hold(Wave.Reed, 0, .05, k * 8, .5, .002, .12, bend: -14); s.Air(0, .12, 5200, 1500, .8, .5, .002); }, .2), new("space.arc", Hand.None, [0], 0, Quiet * 1.6, .1, (s, k) => { s.Hold(Wave.Horn, 0, .12, k * 3, .6, .004, .26, bend: -9); s.Air(0, .3, 2600, 500, .7, .5, .003); }, .3),
        new("space.skin", Hand.None, [0], 0, Quiet * 1.4, .1, (s, k) => { s.Strike(0, k * 6, .5, 0, (1, 1, .5), (1.52, .6, .4), (2.17, .5, .3)); s.Air(0, .22, 1600, 4200, .5, .4, .004); }, .6), new("space.blast", Hand.None, [0], 0, Answer * 1.1, .1, (s, _) => { s.Drum(0, 150, 52, .9, .5); s.Air(0, 1.2, 1700, 130, 1.3, 1.4, .004); s.Air(.05, .5, 3000, 300, .9, .5); }, .7),
        new("space.throw", Hand.None, [0], 0, Quiet * 1.6, .1, (s, k) => { s.Drum(0, 90, 50, .35, .8); s.Hold(Wave.Low, 0, .8, k * 2, .35, .05, .5, bend: -12); s.Air(0, .9, 500, 1600, .6, .5, .1); }, .4), new("space.land", Hand.None, [0], 0, Answer, .1, (s, _) => { s.Drum(0, 120, 44, 1.1, .5); s.Air(0, 1.6, 1100, 100, 1.4, 1.5, .004); }, .8),
    ];

    /// <summary>The key note in the middle of the keyboard: somewhere between C3 and B3.</summary>
    public static double Tonic(int key) => Sheet.Pitch(48 + key % 12);

    private static readonly (double, double, double)[] Glass = [(1, 1, 1.5), (2.76, .35, .8), (5.40, .18, .4), (2, .25, 1.1)], Metal = [(1, .9, .9), (1.58, .5, .6), (2.24, .45, .5), (2.92, .3, .35), (4.16, .22, .2), (.5, .5, 1.1)], String = [(1, 1, .9), (2, .55, .6), (3, .35, .42), (4, .2, .3), (5, .12, .2), (6, .08, .15)];

    public static Sheet Make(Cue cue, int key)
    {
        double tonic = Tonic(key), end = cue.Step * (cue.Notes.Length - 1) + cue.Length + 1.6; uint seed = 7; foreach (char c in cue.Id) seed = seed * 31 + c; var s = new Sheet(end + cue.Room, seed: seed);
        for (int i = 0; i < cue.Notes.Length; i++)
        {
            double at = i * cue.Step, f = tonic * Math.Pow(2, cue.Notes[i] / 12.0), pan = cue.Notes.Length == 1 ? 0 : -.3 + .6 * i / (cue.Notes.Length - 1), len = i == cue.Notes.Length - 1 ? cue.Length * 1.5 : cue.Length;
            switch (cue.Hand)
            {
                case Hand.Glass: s.Strike(at, f, .5, pan, Glass); break;
                case Hand.Metal: s.Strike(at, f, .5, pan, Metal); break;
                case Hand.Pluck: s.Strike(at, f, .5, pan, String); break;
                case Hand.Horn: s.Hold(Wave.Horn, at, len, f, .30, .025, .22, pan, .004); s.Hold(Wave.Horn, at, len, f * 1.004, .22, .035, .22, -pan); s.Hold(Wave.Low, at, len, f / 2, .20, .03, .22); break;
                case Hand.Choir: foreach (var (d, p) in new[] { (.996, -.5), (1.0, 0), (1.005, .5) }) s.Hold(Wave.Choir, at, len, f * d, .20, .09, .6, pan + p, .005); break;
                case Hand.Reed: s.Hold(Wave.Reed, at, len, f, .4, .008, .08); break;
                case Hand.Radar: for (int e = 0; e < 4; e++) { double g = Math.Pow(.45, e); s.Hold(Wave.Sine, at + e * .17, .05, f * 2, .5 * g, .004, .20, e % 2 == 0 ? pan - .4 : pan + .4, bend: 1); } break;
            }
        }
        cue.More?.Invoke(s, tonic); s.Room(cue.Room); s.Centre(); s.Even(); s.Close(.2); return s.Level(cue.Loud);
    }

    /// <summary>What can be heard when nothing happens: the hum of a star, or the dark between them. It has no end.</summary>
    public static Sheet Still(bool star, int key)
    {
        double f = Tonic(key) / (star ? 2 : 4); var s = new Sheet(17, 32000, star ? 5u : 9u);
        foreach (var (r, g, p) in new[] { (1.0, .5, -.4), (1.003, .5, .4), (1.5, star ? .22 : .10, 0), (2.002, star ? .16 : .05, .2) }) s.Hold(Wave.Low, -2, 19, f * r, g * .4, 1, 2, p);
        for (int i = 0; i < 6; i++) s.Air(i * 2.6 - .4 < 0 ? 0 : i * 2.6 - .4, 6, star ? 260 : 140, star ? 420 : 260, .35, star ? 1.1 : .9, 2.4, i % 2 == 0 ? -.7 : .7, i % 2 == 0 ? .9 : -.9);
        s.Room(.6); s.Centre(); s.Even(); return s.Ring(3).Level(.028);
    }
}
