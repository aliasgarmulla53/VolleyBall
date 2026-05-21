using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using VolleyBall.Models;
using VolleyBall.Models.ViewModels;

namespace VolleyBall.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly VolleyballContext _context;

        public AccountController(VolleyballContext context)
        {
            _context = context;
        }

        // GET: /Account/Login
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: /Account/Login
        [AllowAnonymous]
        [HttpPost]
        public IActionResult Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Query DB for exact match. Again, no hashing here because practice.
                var user = _context.Users.FirstOrDefault(u => u.Username == model.Username && u.Password == model.Password);

                if (user != null)
                {
                    // Create claims for auth session
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim(ClaimTypes.Role, user.Role)
                    };

                    var identity = new ClaimsIdentity(claims, "CookieAuth");
                    ClaimsPrincipal claimsPrincipal = new ClaimsPrincipal(identity);

                    // Sign in
                    HttpContext.SignInAsync("CookieAuth", claimsPrincipal);

                    return RedirectToAction("Success");
                }

                // If no match is found, throw the error
                ModelState.AddModelError(string.Empty, "Username or Password is incorrect.");
            }

            // Return to page with errors if invalid
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login");
        }

        // GET: /Account/Success
        [HttpGet]
        public IActionResult Success()
        {
            // FIX: Prevents browser from caching the authorized page after logout
            Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
            Response.Headers.Append("Pragma", "no-cache");
            Response.Headers.Append("Expires", "0");
            return View();
        }

        // POST: /Account/AddUser (Handled via AJAX)
        [HttpPost]
        [Authorize(Roles = "admin")] // Only admins can do this
        public IActionResult AddOrUpdateUser([FromBody] User updateData)
        {
            // Validation
            if (string.IsNullOrWhiteSpace(updateData.Username) || string.IsNullOrWhiteSpace(updateData.Role))
                return BadRequest("Name and Role are required.");

            // Basic Email format check (you requested strict formatting)
            if (!string.IsNullOrWhiteSpace(updateData.Email) && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(updateData.Email))
                return BadRequest("Invalid Email format.");

            if (updateData.ID == 0) // ADD NEW USER
            {
                if (string.IsNullOrWhiteSpace(updateData.Password)) return BadRequest("Password required for new users.");

                updateData.CreatedAt = DateTime.Now;
                _context.Users.Add(updateData);
            }
            else // UPDATE EXISTING USER
            {
                var existingUser = _context.Users.FirstOrDefault(u => u.ID == updateData.ID);
                if (existingUser == null) return NotFound("User not found.");

                existingUser.Username = updateData.Username;
                existingUser.Role = updateData.Role;
                existingUser.Email = updateData.Email;
                existingUser.Phone = updateData.Phone;
                existingUser.Position = updateData.Position;
                existingUser.TeamID = updateData.TeamID;

                // Only update password if a new one was provided
                if (!string.IsNullOrWhiteSpace(updateData.Password))
                {
                    existingUser.Password = updateData.Password;
                }
            }

            _context.SaveChanges();
            return Ok();
        }

        [HttpGet]
        public IActionResult GetAllUsers()
        {
            // Include Team data so the front-end knows the team name
            var users = _context.Users
                .Select(u => new {
                    u.ID,
                    u.Username,
                    u.Role,
                    u.CreatedAt,
                    u.Email,
                    u.Phone,
                    u.Position,
                    u.TeamID,
                    TeamName = u.Team != null ? u.Team.TeamName : "None"
                }).ToList();
            return Json(users);
        }

        [HttpGet]
        public IActionResult GetTeams()
        {
            // Modified to include players belonging to the team
            var teams = _context.Teams.Select(t => new {
                t.ID,
                t.TeamName,
                t.CaptainName,
                Players = _context.Users.Where(u => u.TeamID == t.ID).Select(u => u.Username).ToList()
            }).ToList();
            return Json(teams);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public IActionResult AddOrUpdateTeam([FromBody] Team model)
        {
            if (string.IsNullOrWhiteSpace(model.TeamName) || string.IsNullOrWhiteSpace(model.CaptainName))
                return BadRequest("Team Name and Captain are required.");

            if (model.ID == 0)
            {
                _context.Teams.Add(model);
            }
            else
            {
                var existing = _context.Teams.FirstOrDefault(t => t.ID == model.ID);
                if (existing == null) return NotFound("Team not found.");
                existing.TeamName = model.TeamName;
                existing.CaptainName = model.CaptainName;
            }
            _context.SaveChanges();
            return Ok();
        }

        [HttpDelete]
        [Authorize(Roles = "admin")]
        public IActionResult DeleteTeam(int id)
        {
            var team = _context.Teams.FirstOrDefault(t => t.ID == id);
            if (team != null)
            {
                // Unassign players before deleting to prevent foreign key constraint crashes
                var players = _context.Users.Where(u => u.TeamID == id);
                foreach (var p in players) p.TeamID = null;

                _context.Teams.Remove(team);
                _context.SaveChanges();
            }
            return Ok();
        }

        [HttpDelete]
        [Authorize(Roles = "admin")]
        public IActionResult DeleteUser(int id)
        {
            // You were calling this in JS but didn't have the backend logic for it. Fixed.
            var user = _context.Users.FirstOrDefault(u => u.ID == id);
            if (user != null)
            {
                _context.Users.Remove(user);
                _context.SaveChanges();
            }
            return Ok();
        }

        [HttpGet]
        public IActionResult GetTournament()
        {
            var state = _context.TournamentStates.FirstOrDefault();
            if (state == null) return Json(new { isGenerated = false });
            return Content(state.StateJson, "application/json");
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public IActionResult SaveTournament([FromBody] object stateJson)
        {
            var state = _context.TournamentStates.FirstOrDefault();
            if (state == null)
            {
                state = new TournamentState { StateJson = stateJson.ToString() };
                _context.TournamentStates.Add(state);
            }
            else
            {
                state.StateJson = stateJson.ToString();
            }
            _context.SaveChanges();
            return Ok();
        }

        [HttpDelete]
        [Authorize(Roles = "admin")]
        public IActionResult ResetTournament()
        {
            var state = _context.TournamentStates.FirstOrDefault();
            if (state != null)
            {
                _context.TournamentStates.Remove(state);
                _context.SaveChanges();
            }
            return Ok();
        }
    }
}