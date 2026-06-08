using Azure;
using Azure.Core;

namespace PgpFunctionApp.Tests.Helpers;

/// <summary>In-memory <see cref="AsyncPageable{T}"/> for use in unit tests.</summary>
public sealed class FakeAsyncPageable<T> : AsyncPageable<T> where T : notnull
{
    private readonly IReadOnlyList<T> _items;

    public FakeAsyncPageable(IEnumerable<T> items)
    {
        _items = items.ToList().AsReadOnly();
    }

    public override async IAsyncEnumerable<Page<T>> AsPages(
        string? continuationToken = null,
        int? pageSizeHint = null)
    {
        // Simulate async behaviour without real I/O.
        await Task.Yield();
        yield return Page<T>.FromValues(_items, continuationToken: null, response: new FakeResponse());
    }

    /// <summary>Minimal <see cref="Response"/> implementation for constructing test pages.</summary>
    private sealed class FakeResponse : Response
    {
        public override int Status => 200;
        public override string ReasonPhrase => "OK";
        public override Stream? ContentStream { get; set; }
        public override string ClientRequestId { get; set; } = string.Empty;
        public override void Dispose() { }
        protected override bool TryGetHeader(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) { value = null; return false; }
        protected override bool TryGetHeaderValues(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IEnumerable<string>? values) { values = null; return false; }
        protected override bool ContainsHeader(string name) => false;
        protected override IEnumerable<HttpHeader> EnumerateHeaders() => Enumerable.Empty<HttpHeader>();
    }
}
