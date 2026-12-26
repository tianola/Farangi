using StorybookFarm.Gorge;
using Xunit;

namespace StorybookFarm.Tests.Rides;

public sealed class GorgeGaitTests
{
    private static GorgeFootSurface Stone(P3 body, P3 foot) => new(foot, "stone");

    [Theory]
    [InlineData(.5f, false)]
    [InlineData(1.3f, false)]
    [InlineData(1.9f, true)]
    [InlineData(3.6f, true)]
    public void Flight_between_contacts_depends_on_speed(float speed, bool expectFlight)
    {
        var state = new GorgeGaitState();
        var events = new List<GorgeFootEvent>();
        var sawFlight = false;
        const float interval = 1f / 120f;
        for (var i = 0; i < 240; i++)
        {
            var motion = new GorgeGaitMotion("walker", new P3(0, 0, speed * (i * interval)),
                new P3(0, 0, speed * ((i + 1) * interval)), interval);
            GorgeGait.Advance(ref state, motion, Stone, events.Add);
            sawFlight |= state.InFlight;
        }

        Assert.Equal(expectFlight, sawFlight);
        Assert.True(events.Count >= 4);
        for (var i = 0; i < events.Count; i++)
        {
            Assert.Equal(i % 2 == 0 ? GorgeFootKind.Land : GorgeFootKind.Push, events[i].Kind);
            Assert.Equal(i / 2 % 2 == 0 ? GorgeFootSide.Left : GorgeFootSide.Right, events[i].Side);
        }
    }

    [Theory]
    [InlineData(1.9f, .62f, .75f)]
    [InlineData(3.6f, 1.05f, .5f)]
    public void Contact_and_release_follow_the_designed_stride(float speed, float length, float stance)
    {
        var state = new GorgeGaitState();
        var events = new List<GorgeFootEvent>();
        var beforeRelease = length * stance - .005f;
        Advance(ref state, 0f, beforeRelease, speed, events);

        Assert.Single(events);
        Assert.False(state.InFlight);
        Assert.Equal(0f, state.Anchor.z);
        Assert.Equal(beforeRelease / length, state.Phase, 4);

        Advance(ref state, beforeRelease, length - .005f, speed, events);

        Assert.True(state.InFlight);
        Assert.Equal(GorgeFootKind.Push, events[1].Kind);
        Assert.Equal(events[0].Surface.At, events[1].Surface.At);

        Advance(ref state, length - .005f, length + .005f, speed, events);

        Assert.False(state.InFlight);
        Assert.Equal(GorgeFootKind.Land, events[2].Kind);
        Assert.Equal(length, events[2].Surface.At.z, 4);
        Assert.Equal(GorgeFootSide.Right, state.Foot);
    }

    [Fact]
    public void Each_foot_keeps_its_own_surface_through_push_off()
    {
        var state = new GorgeGaitState();
        var events = new List<GorgeFootEvent>();
        GorgeFootSurface Sample(P3 body, P3 foot) => foot.x < 0f
            ? new(new P3(foot.x, .1f, foot.z), "slate", .8f, -.3f)
            : new(foot, "boards");
        var motion = new GorgeGaitMotion("walker", default, new P3(0f, 0f, 1.1f), 1.1f / 3.6f, 3f, .5f);
        GorgeGait.Advance(ref state, motion, Sample, events.Add);

        Assert.Equal(3, events.Count);
        Assert.All(events, step => Assert.Equal("walker", step.Who));
        Assert.All(events, step => Assert.Equal(3f, step.Load));
        Assert.Equal("slate", events[0].Surface.Ground);
        Assert.Equal(.1f, events[0].Surface.At.y);
        Assert.Equal(.8f, events[1].Surface.Wet);
        Assert.Equal(-.3f, events[1].Surface.Slope);
        Assert.Equal(events[0].Surface.At, events[1].Surface.At);
        Assert.Equal("boards", events[2].Surface.Ground);
        Assert.Equal(events[0].Force * .5f, events[0].Loud);
        Assert.True(events[1].Force < events[0].Force);
    }

    [Fact]
    public void Running_with_a_load_shortens_the_step_and_strengthens_contact()
    {
        var light = new GorgeGaitState();
        var loaded = new GorgeGaitState();
        var lightEvents = new List<GorgeFootEvent>();
        var loadedEvents = new List<GorgeFootEvent>();
        var end = new P3(0f, 0f, 1.1f);
        GorgeGait.Advance(ref light, new GorgeGaitMotion("light", default, end, 1.1f / 3.6f), Stone, lightEvents.Add);
        GorgeGait.Advance(ref loaded, new GorgeGaitMotion("loaded", default, end, 1.1f / 3.6f, 18f), Stone, loadedEvents.Add);

        Assert.True(loadedEvents[0].Force > lightEvents[0].Force);
        Assert.True(loadedEvents[2].Surface.At.z < lightEvents[2].Surface.At.z);
    }

    [Fact]
    public void Blocked_movement_sends_no_foot_events_and_clears_flight()
    {
        var state = new GorgeGaitState();
        var events = new List<GorgeFootEvent>();
        Advance(ref state, 0f, .7f, 3.6f, events);
        Assert.True(state.InFlight);

        var at = new P3(0f, 0f, .7f);
        var motion = new GorgeGaitMotion("walker", at, at, 1f / 30f);
        GorgeGait.Advance(ref state, motion, Stone, events.Add);
        GorgeGait.Advance(ref state, motion, Stone, events.Add);

        Assert.Equal(2, events.Count);
        Assert.False(state.Active);
        Assert.False(state.InFlight);

        Advance(ref state, .7f, .8f, 3.6f, events);
        Assert.Equal(GorgeFootKind.Land, events[2].Kind);
        Assert.Equal(GorgeFootSide.Right, events[2].Side);
    }

    [Fact]
    public void Host_and_guest_tick_rates_preserve_contact_order_and_locations()
    {
        var host = new GorgeGaitState();
        var guest = new GorgeGaitState();
        var hostEvents = new List<GorgeFootEvent>();
        var guestEvents = new List<GorgeFootEvent>();
        const float speed = 3.6f;
        for (var i = 0; i < 60; i++)
            Advance(ref host, speed * (i / 30f), speed * ((i + 1) / 30f), speed, hostEvents);
        for (var i = 0; i < 240; i++)
            Advance(ref guest, speed * (i / 120f), speed * ((i + 1) / 120f), speed, guestEvents);

        Assert.Equal(hostEvents.Select(e => (e.Kind, e.Side)), guestEvents.Select(e => (e.Kind, e.Side)));
        for (var i = 0; i < hostEvents.Count; i++)
            Assert.Equal(hostEvents[i].Surface.At.z, guestEvents[i].Surface.At.z, 4);
        Assert.Equal(host.Phase, guest.Phase, 4);
    }

    private static void Advance(ref GorgeGaitState state, float from, float to, float speed, List<GorgeFootEvent> events)
    {
        var motion = new GorgeGaitMotion("walker", new P3(0f, 0f, from), new P3(0f, 0f, to), (to - from) / speed);
        GorgeGait.Advance(ref state, motion, Stone, events.Add);
    }
}
