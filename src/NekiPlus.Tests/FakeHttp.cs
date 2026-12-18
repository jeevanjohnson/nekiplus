using System.Net;
using System.Text;

namespace NekiPlus.Tests;

public sealed class FakeHttp : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> routes = new();

    public void Json(string url, string json)
    {
        routes[url] = () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    public void Bytes(string url, byte[] bytes)
    {
        routes[url] = () => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(bytes),
        };
    }

    public void Fails(string url)
    {
        routes[url] = () => new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        string url = request.RequestUri!.ToString();
        HttpResponseMessage response = routes.TryGetValue(url, out Func<HttpResponseMessage>? make)
            ? make()
            : new HttpResponseMessage(HttpStatusCode.NotFound);
        return Task.FromResult(response);
    }
}
