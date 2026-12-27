using Space4X.Host;
using Space4X.Runner;
using Space4X.Sim;
using Space4X.Sound;
using Xunit;

namespace Space4X.Tests;

[Collection("Host")]
public class SoundTests
{
    [Fact] public void Every_order_event_and_species_has_a_sound_and_every_order_and_event_sound_is_used()
    {
        var ids = new HashSet<string>();
        foreach (var cue in Cues.All) Assert.True(ids.Add(cue.Id), cue.Id);
        foreach (var species in SimHost.LoadContent().Species) Assert.Contains("voice." + species.Id, ids);
        var used = new HashSet<string>();
        foreach (var kind in Enum.GetValues<CommandKind>())
        {
            string id = Hearing.Of(kind); Assert.Equal("order." + kind, id); Assert.Contains(id, ids); used.Add(id);
        }
        void Check(WorldEvent e, string expected, bool here = false)
        {
            Assert.Equal(expected, Hearing.Of(e, 0, here)); Assert.Contains(expected, ids); used.Add(expected);
        }
        foreach (var kind in Enum.GetValues<EventKind>())
        {
            WorldEvent e = kind switch
            {
                EventKind.PactOffered or EventKind.BargainOffered or EventKind.BargainRefused => new(1, kind, 1, 0, 2),
                EventKind.Seceded => new(1, kind, 1, 2, 0),
                EventKind.GlowChanged => new(1, kind, 1, (int)Glow.Beacon),
                _ => new(1, kind, 0, 2, 2),
            };
            Check(e, "event." + kind, kind == EventKind.Battle);
        }
        Check(new(1, EventKind.SystemTaken, 1, 2, 0), "event.SystemLost");
        Check(new(1, EventKind.Decided, 0, 2, 3), "event.DecidedBadly");
        Check(new(1, EventKind.SwarmEnded, -1, 2, 0), "event.SwarmLeft");
        Check(new(1, EventKind.Victory, 1, 2, 2), "event.Defeat");
        foreach (string id in ids) if (id.StartsWith("order.") || id.StartsWith("event.")) Assert.Contains(id, used);
    }

    [Fact] public void Rivals_keep_their_news_private_but_a_watcher_hears_major_events()
    {
        foreach (var kind in Enum.GetValues<EventKind>())
        {
            var rival = new WorldEvent(1, kind, 1, 2, 2);
            if (kind is EventKind.Surveyed or EventKind.Claimed or EventKind.Colonized or EventKind.TechDone or EventKind.Signal or EventKind.Found or EventKind.Decided
                or EventKind.WarDeclared or EventKind.PeaceSigned or EventKind.PactOffered or EventKind.PactSigned or EventKind.PactEnded or EventKind.Joined
                or EventKind.Battle or EventKind.Met or EventKind.SystemTaken or EventKind.WorkLost or EventKind.Seceded or EventKind.StarDark or EventKind.FlockSlain || kind.ToString().StartsWith("Region") || kind.ToString().StartsWith("Promise"))
                Assert.Null(Hearing.Of(rival, 0, false));
            string? heard = Hearing.Of(rival, -1, false);
            if (kind is EventKind.WarDeclared or EventKind.PeaceSigned or EventKind.SystemTaken or EventKind.EmpireFell or EventKind.Victory)
                Assert.Equal("event." + kind, heard);
            Assert.NotEqual("event.Defeat", heard); Assert.NotEqual("event.SystemLost", heard);
            Assert.NotEqual("event.SystemLost", Hearing.Of(new WorldEvent(1, kind, 1, 2, -1), -1, false));
        }
    }

    [Theory, InlineData(0), InlineData(3), InlineData(5), InlineData(8), InlineData(11)]
    public void Sounds_are_clean_at_the_requested_level_and_repeat_exactly(int key)
    {
        foreach (var cue in Cues.All)
        {
            var s = Cues.Make(cue, key); string wrong = Listening.Problems(s); Assert.True(wrong == "", cue.Id + wrong);
            Assert.InRange(20 * Math.Log10(s.Loud / cue.Loud), -1.5, 1.5);
            Assert.Equal(s.Bytes(), Cues.Make(cue, key).Bytes());
        }
        foreach (bool star in new[] { false, true })
        {
            var s = Cues.Still(star, key); Assert.Empty(Listening.Problems(s));
            Assert.True(Math.Abs(s.L[0] - s.L[^1]) < .01);
        }
    }

    [Fact] public void The_galaxy_determines_the_music_in_every_mood()
    {
        foreach (var mood in Enum.GetValues<Mood>())
        {
            var a = new Composer(1); var b = new Composer(1); var other = new Composer(2); bool different = false;
            for (int i = 0; i < 40; i++)
            {
                var notes = a.Compose(mood); Assert.Equal(notes, b.Compose(mood));
                different |= !notes.SequenceEqual(other.Compose(mood));
            }
            Assert.True(different);
        }
    }

    [Fact] public void Notes_fit_the_scale_and_the_phrase()
    {
        for (ulong seed = 0; seed < 60; seed++) foreach (var mood in Enum.GetValues<Mood>())
        {
            var c = new Composer(seed);
            for (int i = 0; i < 40; i++) foreach (var n in c.Compose(mood))
            {
                if (n.Stem is Stem.Bed or Stem.Tune or Stem.Wonder || n.Stem == Stem.War && (n.Voice is 'b' or 's'))
                    Assert.Contains((n.Midi - c.Key) % 12, c.Scale);
                Assert.True(n.At >= 0 && n.At < 8); Assert.True(n.At + n.Length <= Composer.Phrase + Composer.Tail);
                Assert.InRange(n.Midi, 21, 100); Assert.True(n.Gain > 0 && n.Gain <= 1.01); Assert.InRange(n.Pan, -1.01, 1.01);
            }
        }
    }

    [Fact] public void Each_line_and_the_whole_mix_have_room_below_clipping()
    {
        foreach (var mood in Enum.GetValues<Mood>())
        {
            var notes = new Composer(1).Compose(mood); var mix = new Sheet(13, Composer.Rate);
            foreach (var stem in Enum.GetValues<Stem>())
            {
                var s = Composer.Render(notes, stem);
                Assert.Equal(13d, s.Seconds); Assert.True(float.IsFinite(s.Peak) && s.Peak < 1);
                float volume = (float)Mix.Volume(mood, stem);
                for (int i = 0; i < s.L.Length; i++) { mix.L[i] += s.L[i] * volume; mix.R[i] += s.R[i] * volume; }
            }
            Assert.True(mix.Peak < 1);
        }
    }

    [Fact] public void Only_obeyed_orders_are_heard_and_a_new_game_clears_the_queue()
    {
        static void Wait(Func<bool> ready) => Assert.True(SpinWait.SpinUntil(ready, 20_000), "timed out");
        using var h = new SimHost(new Setup(1), human: 0);
        var options = h.Current.Options;
        var research = options.First(p => p.Key.Kind == CommandKind.Research && p.Value == Refusal.None).Key;
        var refused = options.First(p => p.Value != Refusal.None).Key;
        h.Submit(refused); Wait(() => !h.Refused.IsEmpty);
        Assert.Equal(refused, Assert.Single(h.Refused).Command); Assert.Empty(h.Heard);
        h.Submit(research); Wait(() => !h.Heard.IsEmpty);
        Assert.Equal("order.Research", Assert.Single(h.Heard));
        h.NewGame(new Setup(2)); Wait(() => h.Current.Seed == 2); Assert.Empty(h.Heard);
        h.AutoPause = false; h.Speed = SimHost.Speeds.Length - 1; Thread.Sleep(1000); h.Speed = 0;
        Assert.Null(h.Error); Assert.True(h.Current.Day > 0); Assert.InRange(h.Heard.Count, 0, 60);
    }
}
