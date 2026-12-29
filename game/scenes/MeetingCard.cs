using System;
using System.Linq;
using Godot;
using Space4X.Ai;
using Space4X.Host;
using Space4X.Sim;
using static Space4X.Host.Texts;

namespace Space4X.Game;

/// <summary>The first time that two empires meet: who they are, what they say and what to expect of them.</summary>
public partial class Main
{
    private int _meeting = -1, _meetingAt;

    private void OpenMeeting(int with, int at)
    {
        if (_shown is not { Me.Alive: true } v || !v.Empires[with].Alive || v.Empires[with].Temper == Temper.None) { _host.Resume(); return; }
        ClearCard(); _meeting = with; _meetingAt = at; _findPage.Arrive(); _find.Visible = true; WriteFind(); _findPage.React(Looks.Of(with)); _audio.Say("voice." + C.Species[v.Empires[with].Species].Id, .5);
    }

    private void WriteMeeting()
    {
        var v = _shown!; var p = _findPage; int id = _meeting; var e = v.Empires[id]; if (v.Me is not { Alive: true } || !e.Alive) { CloseFind(true); return; }
        p.Begin(); p.Title(T("met.title"), Skin.Title); p.Being(C.Species[e.Species].Id, id, Size.Y >= 1000 ? 320 : Size.Y >= 760 ? 250 : 170, Feelings.Of(e.Temper)); p.Hero(Emblem(v, id), Empire(v, id), T("met.where", SystemNameOf(_meetingAt)), Looks.Of(id).Lightened(.2f), 54, 20);
        p.Text(TemperTexts.Say(e, TemperTexts.Moment.Meet, 0), Skin.Title, 17); p.Line(); p.Text(TemperTexts.Name(e.Temper), Skin.Gold, 18); p.Text(T($"temper.{e.Temper}.text")); p.Note(T($"temper.{e.Temper}.tip"));
        p.Buttons(new Act(T("met.greet"), () => CloseFind(true), On: true), new Act(T("met.talk"), () => OpenDeal(id), !Has(Duties.Diplomacy), Tip: Has(Duties.Diplomacy) ? T("locked") : T("deal.tip"), Icon: "deal"), new Act(T("met.look"), () => { CloseFind(true); Choose(_meetingAt); _map.Centre(_meetingAt); }, Icon: "enter")); p.End();
    }
}
