using Microsoft.EntityFrameworkCore;
using RedisLeaderboardDemo.Models;

namespace RedisLeaderboardDemo.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserScore> UserScores { get; set; }
    }
}