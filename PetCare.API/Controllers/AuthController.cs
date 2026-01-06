using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCare.API.Data;
using PetCare.API.DTOs;
using PetCare.API.Models;
using System.Security.Cryptography;
using System.Text;

namespace PetCare.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AuthController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost("register-user")]
        public async Task<IActionResult> RegisterUser(RegisterRequest req)
        {
            var email = req.Email.Trim().ToLower();

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return BadRequest("Email already exists.");

            var user = new User
            {
                FullName = req.FullName.Trim(),
                Email = email,
                PasswordHash = HashPassword(req.Password),
                Role = Roles.User,
                IsApproved = true
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.IsApproved
            });
        }

        [HttpPost("register-vet")]
        public async Task<IActionResult> RegisterVet(RegisterRequest req)
        {
            var email = req.Email.Trim().ToLower();

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return BadRequest("Email already exists.");

            var vet = new User
            {
                FullName = req.FullName.Trim(),
                Email = email,
                PasswordHash = HashPassword(req.Password),
                Role = Roles.Vet,
                IsApproved = false 
            };

            _db.Users.Add(vet);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                vet.Id,
                vet.FullName,
                vet.Email,
                vet.Role,
                vet.IsApproved,
                Message = "Vet account created and pending admin approval."
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            var email = req.Email.Trim().ToLower();

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                return Unauthorized("Invalid email or password.");

            if (user.PasswordHash != HashPassword(req.Password))
                return Unauthorized("Invalid email or password.");

         
            if (user.Role == Roles.Vet && !user.IsApproved)
                return Unauthorized("Your vet account is pending admin approval.");

            return Ok(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.IsApproved
            });
        }
        [HttpPut("approve-vet/{id}")]
        public async Task<IActionResult> ApproveVet(int id)
        {
            var vet = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == Roles.Vet);

            if (vet == null)
                return NotFound("Vet not found.");

            vet.IsApproved = true;
            await _db.SaveChangesAsync();

            return Ok(new
            {
                vet.Id,
                vet.FullName,
                vet.Email,
                vet.Role,
                vet.IsApproved
            });
        }
        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes);
        }
    }
}
