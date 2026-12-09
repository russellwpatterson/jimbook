# JimBook

A tiny social feed: write a post, then vote it "so good" or "not so good".

JimBook started in 2017 as a lunch-and-learn demo of a .NET Core 2 application
running on Linux. It now runs on .NET 11 with a SQLite database and a
plain-JavaScript front end, and needs nothing installed beyond the .NET SDK.

## Running it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```sh
dotnet run --project src/JimBook
```

Then open the URL it prints (http://localhost:5000 by default).

The database is a single file, `src/JimBook/jimbook.db`, created the first time
the app starts. Delete it to start over with no posts.

## Tests

```sh
dotnet test
```

The tests run the real app against an in-memory SQLite database.

## API

The page talks to a small JSON API, which you can also call directly.

| Route | Does | Returns |
|---|---|---|
| `GET /api/posts` | Lists every post, oldest first | `200` with an array of posts |
| `POST /api/posts` | Creates a post from `{ "text": "..." }` | `200` with the new post; `400` if the text is blank or over 500 characters |
| `POST /api/posts/{id}/sogood` | Adds a "so good" vote | `200`; `404` if there is no such post |
| `POST /api/posts/{id}/notsogood` | Adds a "not so good" vote | `200`; `404` if there is no such post |

A post looks like this:

```json
{ "id": 1, "text": "Hello, JimBook", "soGoods": 2, "notSoGoods": 0 }
```

## Layout

- `src/JimBook/Program.cs` holds the whole server: setup and the four routes.
- `src/JimBook/wwwroot/` holds the page, its stylesheet, and `js/app.js`.
- `tests/JimBook.Tests/` holds the API tests.
