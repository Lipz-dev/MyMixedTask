/// <summary>
/// !falta verificação
/// 
/// </summary>




using System.Security.Claims;
using System.Text;
using AuthenticationAPI.Controllers;
using AuthenticationAPI.Data;
using AuthenticationAPI.Models;
using AuthenticationAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddValidation();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<AuthContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>() ?? new JwtSettings();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
        };
    });

builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("RequireEditorRole", policy =>
            policy.RequireRole("Editor"));

        options.AddPolicy("RequireReaderOrEditorRole", policy =>
            policy.RequireRole("Reader", "Editor"));

        options.AddPolicy("CanEditWorkPage", policy =>
            policy.RequireAssertion(context =>
            {
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = context.User.FindFirst(ClaimTypes.Role)?.Value;
                return !string.IsNullOrEmpty(userId) && userRole == "Editor";
            }));
    });
builder.Services.AddScoped<VerifyRequest, VerifyRequest>();
builder.Services.AddScoped<TokenService, TokenService>();

var app = builder.Build();




if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapWorkPageEndpoints();
app.MapUserEndpoints();
app.MapAuthEndpoints();

app.MigrationDb();

app.Run();

