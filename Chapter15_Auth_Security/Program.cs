// Chapter 15 — JWT Auth + Resource-Based Authorization
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
const string JwtKey = "super-secret-key-min-32-characters!!!";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = "myapp",
            ValidateAudience = true, ValidAudience = "myapp-users",
            ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey))
        };
    });
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly",  p => p.RequireRole("Admin"));
    o.AddPolicy("UserOrAdmin", p => p.RequireAuthenticatedUser());
});

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

// Seed data
var users = new[] { new User(Guid.NewGuid(), "alice", "alice@example.com", "Admin"),
                    new User(Guid.NewGuid(), "bob",   "bob@example.com",   "User") };

// Login
app.MapPost("/api/auth/login", (LoginRequest req) =>
{
    var user = users.FirstOrDefault(u => u.Username == req.Username);
    if (user is null || req.Password != "password")  // simplified check
        return Results.Unauthorized();
    return Results.Ok(new { Token = GenerateToken(user) });
});

// Protected — any authenticated user
app.MapGet("/api/profile", (ClaimsPrincipal principal) =>
{
    var uid  = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var role = principal.FindFirst(ClaimTypes.Role)?.Value;
    return Results.Ok(new { UserId = uid, Role = role });
}).RequireAuthorization();

// ✅ IDOR-safe endpoint: users only see their own orders
var orders = new[]
{
    new Order(Guid.NewGuid(), users[0].Id, 99.99m),
    new Order(Guid.NewGuid(), users[0].Id, 49.99m),
    new Order(Guid.NewGuid(), users[1].Id, 19.99m),
};

app.MapGet("/api/orders/{id}", (Guid id, ClaimsPrincipal p) =>
{
    var userId = Guid.Parse(p.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    var order  = orders.FirstOrDefault(o => o.Id == id && o.UserId == userId); // IDOR prevention!
    return order is null ? Results.NotFound() : Results.Ok(order);
}).RequireAuthorization();

// Admin only
app.MapGet("/api/admin/users", () => Results.Ok(users)).RequireAuthorization("AdminOnly");

app.Run();

static string GenerateToken(User user)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };
    var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("super-secret-key-min-32-characters!!!"));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken("myapp", "myapp-users", claims, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: creds);
    return new JwtSecurityTokenHandler().WriteToken(token);
}

record User(Guid Id, string Username, string Email, string Role);
record Order(Guid Id, Guid UserId, decimal Total);
record LoginRequest(string Username, string Password);
public partial class Program { }
