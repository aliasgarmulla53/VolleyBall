using Microsoft.EntityFrameworkCore;

namespace VolleyBall.Models
{
    public class VolleyballContext : DbContext
    {
        public VolleyballContext(DbContextOptions<VolleyballContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Team> Teams { get; set; } // ADD THIS
        public DbSet<TournamentState> TournamentStates { get; set; }
    }
}