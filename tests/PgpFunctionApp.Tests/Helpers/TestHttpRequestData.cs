using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Security.Claims;

namespace PgpFunctionApp.Tests.Helpers;

/// <summary>Concrete test double for <see cref="HttpRequestData"/> in the Azure Functions isolated worker model.</summary>
public sealed class TestHttpRequestData : HttpRequestData
{
    private readonly FunctionContext _functionContext;
    private readonly MemoryStream _body;

    public TestHttpRequestData(FunctionContext functionContext, byte[]? body = null)
        : base(functionContext)
    {
        _functionContext = functionContext;
        _body = body is not null ? new MemoryStream(body) : new MemoryStream();
    }

    public override Stream Body => _body;
    public override HttpHeadersCollection Headers { get; } = new HttpHeadersCollection();
    public override IReadOnlyCollection<IHttpCookie> Cookies { get; } = Array.Empty<IHttpCookie>();
    public override Uri Url { get; } = new Uri("http://localhost/api/test");
    public override IEnumerable<ClaimsIdentity> Identities { get; } = Array.Empty<ClaimsIdentity>();
    public override string Method { get; } = "POST";

    /// <summary>Creates a <see cref="TestHttpResponseData"/> bound to the same function context.</summary>
    public override HttpResponseData CreateResponse() => new TestHttpResponseData(_functionContext);
}
