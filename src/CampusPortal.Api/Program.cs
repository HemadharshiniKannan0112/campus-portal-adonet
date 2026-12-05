using System.Text;
using CampusPortal.Api.DataAccess;
using CampusPortal.Api.Middleware;
using CampusPortal.Api.Repositories;
using CampusPortal.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database (ADO.NET, SQL Server, no ORM) ----------
// The connection string (ConnectionStrings:CampusPortalDb in appsettings.json) is injected
// into SqlConnectionFactory through IConfiguration. Repositories form the Data Access Layer.
builder.Services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();

// ---------- Dependency injection: repositories + services ----------
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();

// ---------- JWT authentication ----------
var jwtSection = builder.Configuration.GetSection("Jwt");
builder.Services.Configure<JwtSettings>(jwtSection);
var jwt = jwtSection.Get<JwtSettings>() ?? new JwtSettings();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Jwt:Key in appsettings.json must be at least 32 characters long.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // keep short claim names: sub, role, name
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = "role",
            NameClaimType = "name"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI document at /openapi/v1.json
}

app.UseHttpsRedirection();

// The AngularJS single-page app lives in wwwroot and is served by the same site,
// so IIS Express hosts the API and the frontend together (no CORS needed).
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { name = "Campus Portal API (ADO.NET)", status = "running" }))
   .AllowAnonymous();
app.MapControllers();

// Unknown /api/... URLs return a JSON 404; every other unknown URL loads the AngularJS app
// (html5Mode routes such as /courses are handled in the browser).
app.Map("/api/{**rest}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not Found",
        detail: "This API endpoint does not exist.")).AllowAnonymous();
app.MapFallbackToFile("index.html");

app.Run();

/// <summary>Exposed for integration testing.</summary>
public partial class Program { }
