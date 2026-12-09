using JimBook.Contexts;
using JimBook.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<JimBookContext>((services, options) =>
{
    var configured = services.GetRequiredService<IConfiguration>().GetConnectionString("JimBook")
        ?? "Data Source=jimbook.db";
    var connection = new SqliteConnectionStringBuilder(configured);

    // Keep the database file beside the app no matter where it is launched from.
    if (connection.Mode != SqliteOpenMode.Memory && !Path.IsPathRooted(connection.DataSource))
    {
        connection.DataSource = Path.Combine(builder.Environment.ContentRootPath, connection.DataSource);
    }

    options.UseSqlite(connection.ToString());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<JimBookContext>().Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

var posts = app.MapGroup("/api/posts");

posts.MapGet("/", async (JimBookContext db) =>
    await db.Posts.AsNoTracking().OrderBy(p => p.Id).ToListAsync());

posts.MapPost("/", async (CreatePostRequest request, JimBookContext db) =>
{
    var text = request.Text?.Trim() ?? "";

    if (text.Length == 0)
    {
        return InvalidText("Post text is required.");
    }

    if (text.Length > Post.MaxTextLength)
    {
        return InvalidText($"Post text must be {Post.MaxTextLength} characters or fewer.");
    }

    // Only the text comes from the client; the id and vote counts are ours.
    var post = new Post { Text = text };
    db.Posts.Add(post);
    await db.SaveChangesAsync();

    return Results.Ok(post);
});

// Votes are a single UPDATE so simultaneous clicks cannot overwrite each other.
posts.MapPost("/{id:int}/sogood", async (int id, JimBookContext db) =>
    await db.Posts.Where(p => p.Id == id)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.SoGoods, p => p.SoGoods + 1)) == 0
        ? Results.NotFound()
        : Results.Ok());

posts.MapPost("/{id:int}/notsogood", async (int id, JimBookContext db) =>
    await db.Posts.Where(p => p.Id == id)
        .ExecuteUpdateAsync(s => s.SetProperty(p => p.NotSoGoods, p => p.NotSoGoods + 1)) == 0
        ? Results.NotFound()
        : Results.Ok());

app.Run();

static IResult InvalidText(string message) =>
    Results.ValidationProblem(new Dictionary<string, string[]> { ["text"] = [message] });

internal sealed record CreatePostRequest(string? Text);

public partial class Program;
