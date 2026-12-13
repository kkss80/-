using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BowlingClub.Api.Data;
using BowlingClub.Api.Dtos;
using BowlingClub.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace BowlingClub.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    [HttpPost("register")]
    public IActionResult Register(RegisterRequest request)
    {
        string login = request.Login.Trim().ToLower();

        if (login.Length < 3)
        {
            return BadRequest(new { error = "Логин должен быть не короче 3 символов" });
        }
        if (request.Password.Length < 6)
        {
            return BadRequest(new { error = "Пароль должен быть не короче 6 символов" });
        }
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { error = "Введите имя" });
        }
        if (_db.Users.Any(u => u.Login == login))
        {
            return Conflict(new { error = "Такой логин уже занят" });
        }

        var user = new User
        {
            Login = login,
            Name = request.Name.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.Client
        };
        _db.Users.Add(user);
        _db.SaveChanges();

        return Ok(CreateResponse(user));
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        string login = request.Login.Trim().ToLower();
        var user = _db.Users.FirstOrDefault(u => u.Login == login);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { error = "Неверный логин или пароль" });
        }

        return Ok(CreateResponse(user));
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _db.Users.Find(userId);

        if (user == null)
        {
            return Unauthorized();
        }

        return Ok(new { user.Id, user.Login, user.Name, Role = user.Role.ToString() });
    }

        [Authorize]
    [HttpPut("me")]
    public IActionResult UpdateMe(UpdateProfileRequest request)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = _db.Users.Find(userId);

        if (user == null)
        {
            return Unauthorized();
        }

        bool changeName = !string.IsNullOrWhiteSpace(request.Name);
        bool changePassword = !string.IsNullOrEmpty(request.NewPassword);

        if (!changeName && !changePassword)
        {
            return BadRequest(new { error = "Нечего менять" });
        }

        if (changePassword)
        {
            // при неверном пароле отвечаем 400, а не 401, иначе фронтенд решит,
            // что токен устарел, и выйдет из аккаунта
            if (string.IsNullOrEmpty(request.CurrentPassword)
                || !BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            {
                return BadRequest(new { error = "Текущий пароль указан неверно" });
            }
            if (request.NewPassword.Length < 6)
            {
                return BadRequest(new { error = "Новый пароль должен быть не короче 6 символов" });
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        }

        if (changeName)
        {
            user.Name = request.Name.Trim();
        }

        _db.SaveChanges();

        return Ok(new { user.Id, user.Login, user.Name, Role = user.Role.ToString() });
    }

    // тестовый метод, чтобы проверить роли; позже можно удалить
    [Authorize(Roles = "Admin")]
    [HttpGet("admin-check")]
    public IActionResult AdminCheck()
    {
        return Ok(new { message = "Вы администратор" });
    }

    private AuthResponse CreateResponse(User user)
    {
        return new AuthResponse
        {
            Token = CreateToken(user),
            Name = user.Name,
            Role = user.Role.ToString()
        };
    }

    private string CreateToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}