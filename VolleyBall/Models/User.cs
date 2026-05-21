using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VolleyBall.Models
{
    public class User
    {
        [Key]
        public int ID { get; set; }
        public string Username { get; set; } = string.Empty; // FIXED
        public string Password { get; set; } = string.Empty; // FIXED
        public string Role { get; set; } = string.Empty; // FIXED
        public DateTime CreatedAt { get; set; }

        // New Fields
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Position { get; set; } // "setter", "spiker", "back"

        // Foreign Key to Team
        public int? TeamID { get; set; }
        [ForeignKey("TeamID")]
        public Team? Team { get; set; }
    }
}