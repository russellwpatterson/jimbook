using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace JimBook.Tests;

public sealed class PostsApiTests : IDisposable
{
    private readonly JimBookFactory _factory = new();
    private readonly HttpClient _client;

    public PostsApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    private sealed record PostDto(int Id, string Text, int SoGoods, int NotSoGoods);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<PostDto> CreateAsync(object body)
    {
        var response = await _client.PostAsJsonAsync("/api/posts", body, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PostDto>(Ct))!;
    }

    private async Task<PostDto[]> ListAsync() =>
        (await _client.GetFromJsonAsync<PostDto[]>("/api/posts", Ct))!;

    [Fact]
    public async Task List_ReturnsEmptyArray_WhenNoPosts()
    {
        var response = await _client.GetAsync("/api/posts", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("[]", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Create_ReturnsPost_WithIdAndZeroCounts()
    {
        var post = await CreateAsync(new { text = "hello" });

        Assert.True(post.Id > 0);
        Assert.Equal("hello", post.Text);
        Assert.Equal(0, post.SoGoods);
        Assert.Equal(0, post.NotSoGoods);
    }

    [Fact]
    public async Task Create_ReturnsCamelCaseJson()
    {
        var response = await _client.PostAsJsonAsync("/api/posts", new { text = "hello" }, Ct);
        var json = await response.Content.ReadAsStringAsync(Ct);

        Assert.Contains("\"soGoods\":0", json);
        Assert.Contains("\"notSoGoods\":0", json);
    }

    [Fact]
    public async Task Create_TrimsText()
    {
        var post = await CreateAsync(new { text = "  hi  " });

        Assert.Equal("hi", post.Text);
    }

    [Fact]
    public async Task Create_IgnoresClientSuppliedCounts()
    {
        var post = await CreateAsync(new { id = 42, text = "x", soGoods = 99, notSoGoods = 99 });

        Assert.NotEqual(42, post.Id);
        Assert.Equal(0, post.SoGoods);
        Assert.Equal(0, post.NotSoGoods);
    }

    [Fact]
    public async Task Create_PreservesHtmlVerbatim()
    {
        await CreateAsync(new { text = "<b>hi</b>" });

        Assert.Equal("<b>hi</b>", Assert.Single(await ListAsync()).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_Rejects_Blank(string text)
    {
        var response = await _client.PostAsJsonAsync("/api/posts", new { text }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync());
    }

    [Fact]
    public async Task Create_Rejects_MissingText()
    {
        var response = await _client.PostAsJsonAsync("/api/posts", new { }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_Rejects_MalformedJson()
    {
        var body = new StringContent("not json", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/posts", body, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_Accepts500Chars_Rejects501()
    {
        var atLimit = await _client.PostAsJsonAsync("/api/posts", new { text = new string('a', 500) }, Ct);
        var overLimit = await _client.PostAsJsonAsync("/api/posts", new { text = new string('a', 501) }, Ct);

        Assert.Equal(HttpStatusCode.OK, atLimit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, overLimit.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsPostsInIdOrder()
    {
        await CreateAsync(new { text = "a" });
        await CreateAsync(new { text = "b" });

        Assert.Equal(["a", "b"], (await ListAsync()).Select(p => p.Text));
    }

    [Fact]
    public async Task SoGood_IncrementsOnlySoGoods()
    {
        var post = await CreateAsync(new { text = "vote on me" });

        for (var i = 0; i < 2; i++)
        {
            var response = await _client.PostAsync($"/api/posts/{post.Id}/sogood", null, Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var stored = Assert.Single(await ListAsync());
        Assert.Equal(2, stored.SoGoods);
        Assert.Equal(0, stored.NotSoGoods);
    }

    [Fact]
    public async Task NotSoGood_IncrementsOnlyNotSoGoods()
    {
        var post = await CreateAsync(new { text = "vote on me" });

        for (var i = 0; i < 2; i++)
        {
            var response = await _client.PostAsync($"/api/posts/{post.Id}/notsogood", null, Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var stored = Assert.Single(await ListAsync());
        Assert.Equal(0, stored.SoGoods);
        Assert.Equal(2, stored.NotSoGoods);
    }

    [Fact]
    public async Task Vote_AffectsOnlyTheTargetPost()
    {
        var first = await CreateAsync(new { text = "first" });
        await CreateAsync(new { text = "second" });

        await _client.PostAsync($"/api/posts/{first.Id}/sogood", null, Ct);

        Assert.Equal([1, 0], (await ListAsync()).Select(p => p.SoGoods));
    }

    [Theory]
    [InlineData("sogood")]
    [InlineData("notsogood")]
    public async Task Vote_ReturnsNotFound_ForMissingPost(string vote)
    {
        var response = await _client.PostAsync($"/api/posts/999/{vote}", null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
