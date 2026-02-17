// Chapter 30 — Security at Scale: Zero Trust, IDOR prevention, Rate Limiting, Audit
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

const string JWT_KEY = "super-secret-key-min-32-characters!!!";
const string ISSUER  = "myapp";
const string AUDIENCE = "myapp-users";

var builder = WebApplication.CreateBuilder(args);

// ── Authentication (JWT) ───────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,           ValidIssuer = ISSUER,
            ValidateAudience = true,         ValidAudience = AUDIENCE,
            ValidateLifetime = true,         ClockSkew = TimeSpan.FromMinutes(1),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JWT_KEY)),
            RequireExpirationTime = true
        };
    });

// ── Authorization ──────────────────────────────────────────
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly",  p => p.RequireRole("Admin"));
    o.AddPolicy("UserOrAdmin", p => p.RequireAuthenticatedUser());
});

// ── Rate Limiting ──────────────────────────────────────────
builder.Services.AddRateLimiter(o =>
{
    // Login: 5 attempts / minute / IP
    o.AddFixedWindowLimiter("login", opt =>
    { opt.Window = TimeSpan.FromMinutes(1); opt.PermitLimit = 5; });
    // Password reset: 3 / hour / email
    o.AddFixedWindowLimiter("pwd-reset", opt =>
    { opt.Window = TimeSpan.FromHours(1); opt.PermitLimit = 3; });
    // API: 100 / minute / user
    o.AddSlidingWindowLimiter("api", opt =>
    { opt.Window = TimeSpan.FromMinutes(1); opt.PermitLimit = 100; opt.SegmentsPerWindow = 4; });
    o.OnRejected = async (ctx, _) =>
    {
        ctx.HttpContext.Response.StatusCode = 429;
        await ctx.HttpContext.Response.WriteAsJsonAsync(new { error = "rate_limit_exceeded" });
    };
});

// ── CORS ──────────────────────────────────────────────────
builder.Services.AddCors(o => o.AddPolicy("Frontend", p =>
    p.WithOrigins("https://myapp.com")
     .WithMethods("GET","POST","PUT","DELETE")
     .WithHeaders("Content-Type","Authorization")
     .AllowCredentials()));

builder.Services.AddScoped<IAuditService, AuditService>();

var app = builder.Build();

// ── Middleware Pipeline ────────────────────────────────────
app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Security headers
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    ctx.Response.Headers.Append("X-Frame-Options", "DENY");
    ctx.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    ctx.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
    ctx.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

// ── Seed Data ─────────────────────────────────────────────
var users = new List<AppUser>
{
    new(Guid.NewGuid(), "alice", "alice@example.com", "Admin"),
    new(Guid.NewGuid(), "bob",   "bob@example.com",   "User"),
};
var orders = new List<AppOrder>
{
    new(Guid.NewGuid(), users[0].Id, 249.99m, "Paid"),
    new(Guid.NewGuid(), users[0].Id,  99.99m, "Draft"),
    new(Guid.NewGuid(), users[1].Id,  49.99m, "Paid"),
};

// ── Auth Endpoint ──────────────────────────────────────────
app.MapPost("/api/auth/login", (LoginRequest req) =>
{
    var user = users.FirstOrDefault(u => u.Username == req.Username);
    if (user is null || req.Password != "password") return Results.Unauthorized();
    return Results.Ok(new { Token = GenerateToken(user) });
}).RequireRateLimiting("login");

// ── ✅ SECURE: IDOR-safe order endpoint ──────────────────
app.MapGet("/api/orders/{id:guid}", async (
    Guid id, ClaimsPrincipal principal, IAuditService audit) =>
{
    var userId = Guid.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    var isAdmin = principal.IsInRole("Admin");

    // Resource-based auth: users see only their orders; admins see all
    var order = orders.FirstOrDefault(o =>
        o.Id == id && (isAdmin || o.UserId == userId));

    if (order is null) return Results.NotFound();

    await audit.LogAsync("ViewOrder", $"Order:{id}", userId);
    return Results.Ok(order);
}).RequireAuthorization().RequireRateLimiting("api");

// ── Admin: all orders ──────────────────────────────────────
app.MapGet("/api/admin/orders", async (ClaimsPrincipal principal, IAuditService audit) =>
{
    var userId = Guid.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    await audit.LogAsync("AdminListOrders", "All", userId);
    return Results.Ok(orders);
}).RequireAuthorization("AdminOnly");

// ── Admin: change role (audited) ───────────────────────────
app.MapPost("/api/admin/users/{id:guid}/role", async (
    Guid id, RoleChangeRequest req, ClaimsPrincipal principal, IAuditService audit) =>
{
    var user = users.FirstOrDefault(u => u.Id == id);
    if (user is null) return Results.NotFound();
    var adminId = Guid.Parse(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    await audit.LogAsync("RoleChanged", $"User:{id} {user.Role}→{req.NewRole}", adminId);
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");

app.Run();

// ── Token generation ───────────────────────────────────────
static string GenerateToken(AppUser user)
{
    var claims = new[] {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username),
        new Claim(ClaimTypes.Role, user.Role),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };
    var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JWT_KEY));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(ISSUER, AUDIENCE, claims, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: creds);
    return new JwtSecurityTokenHandler().WriteToken(token);
}

// ── Records ────────────────────────────────────────────────
record AppUser(Guid Id, string Username, string Email, string Role);
record AppOrder(Guid Id, Guid UserId, decimal Total, string Status);
record LoginRequest(string Username, string Password);
record RoleChangeRequest(string NewRole);

// ── Audit Service ──────────────────────────────────────────
public interface IAuditService { Task LogAsync(string action, string resource, Guid actorId); }
public class AuditService : IAuditService
{
    private static readonly List<AuditEntry> _log = new();
    public Task LogAsync(string action, string resource, Guid actorId)
    {
        var entry = new AuditEntry(Guid.NewGuid(), action, resource, actorId, DateTime.UtcNow);
        _log.Add(entry);
        Console.WriteLine($"[AUDIT] {entry.Timestamp:HH:mm:ss} | {entry.Action,-20} | {entry.Resource,-30} | Actor:{entry.ActorId}");
        return Task.CompletedTask;
    }
    public static IReadOnlyList<AuditEntry> GetAll() => _log;
}
public record AuditEntry(Guid Id, string Action, string Resource, Guid ActorId, DateTime Timestamp);
public partial class Program { }
