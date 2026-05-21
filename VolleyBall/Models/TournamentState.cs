using System.ComponentModel.DataAnnotations;

namespace VolleyBall.Models
{
    public class TournamentState
    {
        [Key]
        public int Id { get; set; }
        public string StateJson { get; set; } = string.Empty;
    }
}