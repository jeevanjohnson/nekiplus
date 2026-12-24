using System.IO.Pipes;
using NekiPlus.Runtime.Rendering.Remote;
using Xunit;

namespace NekiPlus.Tests.Rendering.Remote;

public sealed class RemotePipeTests
{
    private const int WaitMs = 5000;

    private readonly string name = "nekiplus-test-" + Guid.NewGuid();

    [Fact]
    public async Task A_second_visitor_is_answered_after_the_first_left()
    {
        RemotePipe pipe = new RemotePipe(name, () => { });

        Assert.Equal("ok one", await Ask(pipe, "one"));
        Assert.Equal("ok two", await Ask(pipe, "two"));
    }

    private async Task<string?> Ask(RemotePipe pipe, string line)
    {
        using NamedPipeClientStream visitor = new NamedPipeClientStream(".", name);
        await visitor.ConnectAsync(WaitMs);
        StreamWriter questions = new StreamWriter(visitor) { AutoFlush = true };
        await questions.WriteLineAsync(line);

        RemoteRequest? request = null;
        Assert.True(SpinWait.SpinUntil(() => pipe.TryTake(out request), WaitMs));
        request!.Reply("ok " + request.Line);
        return await new StreamReader(visitor).ReadLineAsync();
    }
}
