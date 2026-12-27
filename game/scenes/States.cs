using System.Linq;
using Godot;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

public static class States
{
    /// <summary>The seat from which each state rules.</summary>
    public static string Model(State s) => s switch { State.Helm => "helm_seat", State.Round => "round_seat", State.Ledger => "ledger_seat", _ => "watch_seat" };
}

/// <summary>How the empire is ruled, at the top of the page of its people.</summary>
public partial class Main
{
    private bool _reform; private int _reformTo = -1;

    private void RulePart(Page p, Snapshot v, EmpireView me)
    {
        var r = me.Rule; var gold = new Color("ffd27a"); p.Title(T("state.how")); p.Model(States.Model(r.State), 170, me.Id); p.Text(StateTexts.Name(r.State), gold, 19); p.Note(T($"state.{r.State}.text"));
        p.Text(StateTexts.Rule(C, r.State)); p.Note(StateTexts.Also(C, r.State)); p.Text(StateTexts.Now(C, me), r.Change > 0 ? Warm : r.Peace == 0 ? Bad : Good);
        if (r.Wait > 0) { _reform = false; if (r.Change == 0) p.Note(T("state.wait", (r.Wait + SimHost.Year - 1) / SimHost.Year)); p.Line(); return; }
        p.Buttons(new Act(T(_reform ? "state.keep" : "state.change"), () => { _reform = !_reform; _reformTo = -1; WriteTexts(); }, On: _reform, Icon: "Advisors"));
        if (_reform)
        {
            var creed = _reformTo < 0 ? "" : T("creed." + C.States[_reformTo].Creed);
            foreach (var s in C.States.Where(s => s.Id != r.State))
            {
                int to = (int)s.Id; bool on = _reformTo == to; p.Line(); p.Model(States.Model(s.Id), 120, me.Id); p.Text(StateTexts.Name(s.Id), gold, 17); p.Text(StateTexts.Rule(C, s.Id)); p.Note(StateTexts.Also(C, s.Id));
                if (on) { p.Text(T("state.price", C.Rules.StateChange / SimHost.Year, C.Rules.StateUnrest, C.Rules.StateDays / SimHost.Year, creed), Warm); p.Buttons(Try(T("state.sure"), CommandKind.Reform, to) with { On = true, Do = () => { _reform = false; _reformTo = -1; Order(CommandKind.Reform, to); } }); }
                else p.Buttons(Try(T("state.take"), CommandKind.Reform, to) with { Do = () => { _reformTo = to; WriteTexts(); } });
            }
        }
        p.Line();
    }
}
