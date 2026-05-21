using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VolleyBall.Models
{
    public class Team
    {
        [Key]
        public int ID { get; set; }
        [Required]
        public string TeamName { get; set; } = string.Empty; // FIXED
        [Required]
        public string CaptainName { get; set; } = string.Empty; // FIXED

        // FIXED: Initialize the collection
        public ICollection<User> Players { get; set; } = new List<User>();
    }
}