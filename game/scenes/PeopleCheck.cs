using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;

namespace Space4X.Game;

/// <summary>The people on the screen: an empty chair, three who want it, the table, a quarrel and a farewell.</summary>
public partial class Main
{
    private async Task Peopled()
    {
        bool Reads(Node where, string text) => All<Label>(where).Any(l => l.IsVisibleInTree() && l.Text == text); var size = GetWindow().Size; var sizes = new[] { new Vector2I(1024, 600), new Vector2I(1600, 900), new Vector2I(2560, 1440) };
        async Task Everywhere(string name, Func<bool> tells)
        {
            foreach (var s in sizes) foreach (string language in Texts.Languages)
            {
                GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); await Frames(8); var card = _find.GetGlobalRect(); Expect(GetViewportRect().Grow(1).Encloses(card), $"the card {name} fits {s.X}x{s.Y} in {language}: {card.Size}"); Expect(tells(), "and says what it must");
                foreach (var b in All<Button>(_find).Where(b => b.IsVisibleInTree())) Expect(card.Grow(1).Encloses(b.GetGlobalRect()), $"\"{b.Text}\" is inside"); await Frames(30); await Picture($"{name}-{s.X}-{language}");
            }
            GetWindow().Size = size; await Frames(6);
        }

        // The first chair: the game stops, shows three people, and one of them sits down
        _host.AutoPause = true; StartGame(new Setup(15), true); await Until(() => Now.Human == 0 && Now.Day < 60, "a game"); _host.Delegate(Duties.All & ~(Duties.People | Duties.Diplomacy), true); await Until(() => (Now.Duties & Duties.People) == 0, "people are ours");
        SetTab(Tab.Advisors); await Frames(4); Expect(Reads(_page, Texts.Get("seat.opens", C.Seats[0].Opens / 360 + 1)), "the page says when the first chair opens"); await Picture("nobody");
        await Until(() => { if (_find.Visible) { if (_seat == 0) return true; CloseFind(false); } _alert.Visible = false; if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 3; return false; }, "the first chair opens and the game tells it", 30); await Frames(4); Expect(_host.Speed == 0 && Now.Me!.Council.Hopefuls.Length == 3, "it waits, with three people");
        Expect(All<Showcase>(_findPage).Count(s => s.IsVisibleInTree()) == 3, "each has a living portrait"); bool guided = _guide; _guide = true; await Everywhere("three", () => All<Label>(_findPage).Any(l => l.IsVisibleInTree() && l.Text == Texts.Get("seat.advised", PersonTexts.Name(Now.Me!.Council.Hopefuls[Now.Me.Council.Advised[0]]))) && Reads(_findPage, Texts.Get("seat.choose", PersonTexts.Office(0))) && Now.Me!.Council.Hopefuls.All(h => Reads(_findPage, PersonTexts.Name(h))) && All<Button>(_findPage).Count(b => b.IsVisibleInTree() && b.Text == Texts.Get("seat.take") && !b.Disabled) == 3);
        _guide = guided; await Push(_findPage, Texts.Get("find.later")); Expect(!_find.Visible, "it can wait"); _host.Speed = 0; await Frames(4); WriteTexts(); await Push(_warnings, Texts.Get("warn.seat", PersonTexts.Office(0))); Expect(_find.Visible && _seat == 0, "a button over the map brings it back");
        var second = Now.Me!.Council.Hopefuls[1]; await Push(_findPage, Texts.Get("seat.take"), 1); await Until(() => Now.Me!.Council.People.Length == 1, "somebody sits down"); Expect(Now.Me!.Council.People[0].Face == second.Face && !_find.Visible, "the one that was chosen"); _host.Speed = 0;

        // A full table: every kind of person, old and young, happy and not
        await Stage(w => { var e = w.Empires[0]; if (e.Vacant.Length == 0) e.Vacant = new int[C.Seats.Length]; e.Hopefuls.Clear(); Array.Clear(e.Vacant); e.People.Clear(); for (int s = 0; s < 5; s++) e.People.Add(new Person { Species = s % 4, Face = 1234 * (s + 3), Seat = s, Talent = s % C.Seats[s].Talents.Length, Fault = s == 2 ? 0 : -1, Creed = s % 4, Skill = 1 + s, Trust = 10 + s * 20, Born = w.Day - (30 + s * 9) * 360, Until = w.Day + (s == 4 ? 300 : 9000), Since = w.Day - 1000 }); });
        CloseFind(false); SetTab(Tab.Advisors);
        foreach (var s in sizes) foreach (string language in Texts.Languages) { GetWindow().Size = s; Texts.Language = language; await Frames(4); WriteTexts(); _scroll.ScrollVertical = 0; await Frames(30); Expect(All<PersonRow>(_page).Count(p => p.IsVisibleInTree()) == 5 && All<Control>(_page).Where(c => c.IsVisibleInTree()).All(c => c.GetGlobalRect().End.X <= GetViewportRect().End.X + 1), $"five people on the page, {s.X} in {language}"); await Picture($"table-{s.X}-{language}"); _scroll.ScrollVertical = 9999; await Frames(20); await Picture($"table-{s.X}-{language}-2"); }
        GetWindow().Size = size; _scroll.ScrollVertical = 0; await Frames(6); Expect(Reads(_page, Texts.Get("person.angry")) && Reads(_page, Texts.Get("person.old")), "the page says who is about to go"); Expect(_warnings.GetChildren().OfType<Button>().Any(b => b.Text == Texts.Get("warn.person", PersonTexts.Name(Sitting(0)!))), "and a button over the map too");
        await Push(_page, "✓ " + Texts.Get("duty.Colonies")); await Until(() => (Now.Duties & Duties.Colonies) == 0, "each works without asking, or not"); await Push(_page, Texts.Get("duty.Colonies"));

        // Two of them quarrel
        await Stage(w => { var e = w.Empires[0]; e.People[0].Trust = e.People[1].Trust = 50; e.Quarrel.A = 0; e.Quarrel.B = 1; e.Quarrel.Until = w.Day + 200; }); WriteTexts(); await Push(_warnings, Texts.Get("warn.quarrel")); Expect(_find.Visible && _quarrel && All<Showcase>(_findPage).Count(s => s.IsVisibleInTree()) == 2, "a quarrel shows the two");
        await Everywhere("quarrel", () => Reads(_findPage, PersonTexts.Matter(Sitting(0)!, Sitting(1)!)) && All<Button>(_findPage).Any(b => b.IsVisibleInTree() && b.Text == Texts.Get("quarrel.neither")));
        int boons = Now.Me!.Boons.Length; await Push(_findPage, Texts.Get("quarrel.side", PersonTexts.Name(Sitting(1)!))); await Until(() => Now.Me!.Council.A < 0, "one press ends it"); Expect(Sitting(1)!.Trust == 50 + C.Rules.QuarrelWon && Sitting(0)!.Trust == 50 - C.Rules.QuarrelLost && Now.Me!.Boons.Length == boons + 1, "one is grateful, the other is not, and the empire gains something"); _host.Speed = 0;

        // Somebody leaves: by order, and in anger while the game runs
        var gone = Sitting(3)!; await Push(_page, Texts.Get("person.dismiss"), 3); await Until(() => Sitting(3) is null, "somebody can be sent away"); await Stage(w => w.Empires[0].People.First(p => p.Seat == 0).Trust = 0); _host.Alerts.Clear(); _host.Speed = 1;
        await Until(() => { if (_find.Visible) { if (_seat == 0) return true; CloseFind(false); } _alert.Visible = false; if (_host.Speed == 0 && _host.Alerts.IsEmpty) _host.Speed = 1; return false; }, "who has lost all trust gets up and the chair is open again", 20); await Frames(6); Expect(All<Label>(_findPage).Any(l => l.IsVisibleInTree() && l.Text.Contains(Texts.Get("left.Anger", "").Trim())), "and the card tells it"); await Frames(30); await Picture("anger"); CloseFind(false); _host.Speed = 0;

        // Handed over, nobody asks
        _host.Delegate(Duties.People, true); await Until(() => (Now.Duties & Duties.People) != 0, "all of it can be handed over"); _host.Alerts.Clear(); _host.Speed = 3; int day = Now.Day; await Until(() => { _alert.Visible = false; GoOn(3); if (_host.Speed == 0) _host.Speed = 3; return Now.Day > day + 400 && !(_find.Visible && _dweller >= 0); }, "a year later"); Expect(!_find.Visible && _seat < 0 && Enumerable.Range(0, 5).All(s => C.Seats[s].Opens > Now.Day || Sitting(s) is not null), $"every open chair was filled without a question: {Now.Me!.Council.People.Length}, {string.Join(" ", Now.Me!.Council.Waits)}, {_find.Visible}, {_seat}"); _host.Speed = 0; Texts.Language = "es"; _host.AutoPause = false; _host.Delegate(Duties.All, true);
    }
}
