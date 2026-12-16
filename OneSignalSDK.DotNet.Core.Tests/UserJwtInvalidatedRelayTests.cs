using OneSignalSDK.DotNet.Core.User;
using Xunit;

namespace OneSignalSDK.DotNet.Core.Tests;

public class UserJwtInvalidatedRelayTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly UserJwtInvalidatedRelay _relay = new UserJwtInvalidatedRelay(new object());

    // Stands in for a handler that blocks its thread until work on another thread finishes.
    private static bool BlockUntil(Task other) => other.Wait(Timeout);

    private EventHandler<UserJwtInvalidatedEventArgs> Recorder(List<string> received) =>
        (_, e) => received.Add(e.ExternalId);

    [Fact]
    public void Invalidated_InvokesEveryHandler()
    {
        var first = new List<string>();
        var second = new List<string>();
        _relay.Add(Recorder(first));
        _relay.Add(Recorder(second));

        _relay.Invalidated("alice");

        Assert.Equal(new[] { "alice" }, first);
        Assert.Equal(new[] { "alice" }, second);
    }

    [Fact]
    public void Add_ReplaysHeldIdsToALateHandler()
    {
        _relay.Invalidated("alice");
        _relay.Invalidated("bob");
        _relay.Invalidated("alice");

        var received = new List<string>();
        _relay.Add(Recorder(received));

        Assert.Equal(new[] { "alice", "bob" }, received);
    }

    [Fact]
    public void Add_KeepsReplayingAnIdUntilItIsAnswered()
    {
        _relay.Invalidated("alice");
        var first = new List<string>();
        var second = new List<string>();
        var third = new List<string>();

        _relay.Add(Recorder(first));
        _relay.Add(Recorder(second));
        _relay.Answered("alice");
        _relay.Add(Recorder(third));

        Assert.Equal(new[] { "alice" }, first);
        Assert.Equal(new[] { "alice" }, second);
        Assert.Empty(third);
    }

    [Fact]
    public void Add_SkipsAnIdAnsweredDuringReplay()
    {
        _relay.Invalidated("alice");
        _relay.Invalidated("bob");
        var received = new List<string>();

        _relay.Add(
            (_, e) =>
            {
                received.Add(e.ExternalId);
                _relay.Answered("bob");
            }
        );

        Assert.Equal(new[] { "alice" }, received);
    }

    [Fact]
    public void Remove_StopsDelivery()
    {
        var received = new List<string>();
        var handler = Recorder(received);
        _relay.Add(handler);
        _relay.Remove(handler);

        _relay.Invalidated("alice");

        Assert.Empty(received);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Invalidated_IgnoresAMissingId(string? externalId)
    {
        _relay.Invalidated(externalId);

        var received = new List<string>();
        _relay.Add(Recorder(received));

        Assert.Empty(received);
    }

    [Fact]
    public void AThrowingHandlerDoesNotStopTheOthers()
    {
        var received = new List<string>();
        _relay.Add((_, _) => throw new InvalidOperationException());
        _relay.Add(Recorder(received));

        _relay.Invalidated("alice");
        Assert.Equal(new[] { "alice" }, received);

        var late = new List<string>();
        _relay.Add((_, _) => throw new InvalidOperationException());
        _relay.Add(Recorder(late));
        Assert.Equal(new[] { "alice" }, late);
    }

    [Fact]
    public async Task Invalidated_DoesNotDeadlockWhenAHandlerWaitsOnAnotherThread()
    {
        var otherThreadFinished = false;
        _relay.Add(
            (_, e) =>
            {
                var other = Task.Run(() =>
                {
                    _relay.Answered(e.ExternalId);
                    _relay.Add((_, _) => { });
                });
                otherThreadFinished = BlockUntil(other);
            }
        );

        var invalidation = Task.Run(() => _relay.Invalidated("alice"));

        await invalidation.WaitAsync(Timeout);
        Assert.True(otherThreadFinished);
    }

    [Fact]
    public async Task Add_DoesNotDeadlockWhenAReplayedHandlerWaitsOnAnotherThread()
    {
        _relay.Invalidated("alice");
        var otherThreadFinished = false;

        var add = Task.Run(() =>
            _relay.Add(
                (_, e) =>
                {
                    var other = Task.Run(() => _relay.Answered(e.ExternalId));
                    otherThreadFinished = BlockUntil(other);
                }
            )
        );

        await add.WaitAsync(Timeout);
        Assert.True(otherThreadFinished);
    }
}
