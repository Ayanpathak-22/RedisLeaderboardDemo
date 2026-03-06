namespace RedisLeaderboardDemo.Models
{
    public class UserScore
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int Score { get; set; }
    }
}