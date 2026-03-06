using Microsoft.EntityFrameworkCore;
using RedisLeaderboardDemo.Data;
using RedisLeaderboardDemo.Models;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// MySQL DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    ));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Connect to Redis
var redis = ConnectionMultiplexer.Connect("localhost:6379");
IDatabase db = redis.GetDatabase();

// Root
app.MapGet("/", () => "Redis + MySQL Leaderboard API Running 🚀");

// ============================
// ADD SCORE (MySQL + Redis)
// ============================
app.MapGet("/add-score/{user}/{score}", async (string user, int score, AppDbContext context) =>
{
    // Check if user exists in MySQL
    var existingUser = await context.UserScores
        .FirstOrDefaultAsync(x => x.UserName == user);

    if (existingUser == null)
    {
        existingUser = new UserScore
        {
            UserName = user,
            Score = score
        };

        context.UserScores.Add(existingUser);
    }
    else
    {
        existingUser.Score = score;
    }

    await context.SaveChangesAsync();

    // Update Redis sorted set
    db.SortedSetAdd("leaderboard", user, score);

    return Results.Ok(new
    {
        Message = "Saved in MySQL + Redis",
        User = user,
        Score = score
    });
});

// ============================
// GET TOP USERS (Redis)
// ============================
app.MapGet("/top", () =>
{
    var topUsers = db.SortedSetRangeByRankWithScores(
        "leaderboard", 0, -1, Order.Descending);

    return Results.Ok(topUsers.Select(x => new
    {
        User = x.Element.ToString(),
        Score = x.Score
    }));
});

// ============================
// CACHE-ASIDE PATTERN
// ============================
app.MapGet("/rank/{user}", async (string user, AppDbContext context) =>
{
    // 1️⃣ Check Redis first
    var rank = db.SortedSetRank("leaderboard", user, Order.Descending);

    if (rank != null)
    {
        return Results.Ok(new
        {
            Source = "Redis",
            User = user,
            Rank = rank + 1
        });
    }

    // 2️⃣ If not in Redis → Fetch from MySQL
    var userData = await context.UserScores
        .FirstOrDefaultAsync(x => x.UserName == user);

    if (userData == null)
        return Results.NotFound("User not found....");

    // 3️⃣ Store in Redis
    db.SortedSetAdd("leaderboard", userData.UserName, userData.Score);

    var newRank = db.SortedSetRank("leaderboard", user, Order.Descending);

    return Results.Ok(new
    {
        Source = "Database",
        User = user,
        Rank = newRank + 1
    });
});

app.Run();