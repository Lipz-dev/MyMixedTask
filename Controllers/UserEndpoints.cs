using AuthenticationAPI.Data;
using AuthenticationAPI.DTOs.Request;
using AuthenticationAPI.DTOs.Response;
using AuthenticationAPI.Models;
using AuthenticationAPI.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;


namespace AuthenticationAPI.Controllers;

public static class UserEndpoint
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/users").WithTags("Users");

        group.MapGet("/", GetAllAsync);
        group.MapGet("/{id:int}", GetByidAsync);
        group.MapGet("/forgot-password/{email:string}", ForgotPasswordAsync);
        group.MapPost("/", CreateAsync);
        group.MapPost("/login", LoginAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", DeleteAsync);


        return endpoint;
    }


    [HttpGet]
    private static async Task<Results<Ok<List<UserResponse>>, NotFound<string>>>
    GetAllAsync(
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var users = await db.Users.Include(p => p.WorkPage).ToListAsync(cancellationToken);

        if (users.Count <= 0)
        {
            return TypedResults.NotFound("Users list is empty");
        }

        var response = users.Select(a => Response(a)).ToList();

        return TypedResults.Ok(response);
    }


    [HttpGet]
    private static async Task<Results<Ok<UserResponse>, NotFound<string>>>
    GetByidAsync(
        int Id,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var user = await db.Users.Include(p => p.WorkPage).FirstOrDefaultAsync(u => u.Id == Id, cancellationToken);

        if (user is null)
        {
            return TypedResults.NotFound($"User {Id} not found!");
        }
        var response = Response(user);

        return TypedResults.Ok(response);
    }

    [HttpGet("ForgotPassword/{email}")]
    private static async Task<Results<Ok<string>, NotFound<string>>>
    ForgotPasswordAsync(
        string email,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null)
        {
            return TypedResults.NotFound($"User with email {email} not found!");
        }

        // Implement your password recovery logic here (e.g., send an email with a reset link)

        return TypedResults.Ok($"Password recovery instructions sent to {email}");
    }

    [HttpPost("CreateUser")]
    private static async Task<Results<Created<UserResponse>, BadRequest<string>>>
    CreateAsync(
        UserCreate input,
        [FromServices] VerifyRequest verifyRequest,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var alreadyExists = await verifyRequest.AlreadyExistsByIdAsync(input.Email, cancellationToken);

        if (!alreadyExists)
        {
            return TypedResults.BadRequest("Email already exists, try again");
        }

        var alreadyExistsName = await verifyRequest.AlreadyExistsByIdAsync(input.Name, cancellationToken);

        if (!alreadyExistsName)
        {
            return TypedResults.BadRequest("Name already exists, try again");
        }

        var user = new User
        {
            Name = input.Name,
            Email = input.Email,
            Password = BCrypt.Net.BCrypt.HashPassword(input.Password),
            CreateAt = DateTime.UtcNow,
            RefreshToken = new RefreshToken
            {
                TokenHash = TokenService.HashRefreshToken(TokenService.GenerateRefreshToken()),
                ExpiresAt = DateTime.UtcNow.AddHours(12)
            }
        };

        if (user is null)
        {
            return TypedResults.BadRequest("input invalid, try again");
        }

        var response = Response(user);
        await db.Users.AddAsync(user, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/users/{user.Id:int}", response);
    }

    [HttpPost("login")]
    private static async Task<Results<Ok<TokenResponse>, UnauthorizedHttpResult>>
    LoginAsync(
        UserLoginRequest input,
        [FromServices] VerifyRequest verifyRequest,
        [FromServices] AuthContext db,
        [FromServices] IConfiguration config,
        CancellationToken cancellationToken
    )
    {
        var user = await db.Users.FirstOrDefaultAsync(
            u => u.Email == input.Email,
            cancellationToken);

        var userExists = await verifyRequest.UserExistsAsync(input.Email, input.Password, cancellationToken);

        if (!userExists)
        {
            return TypedResults.Unauthorized();
        }

        if (user is null || !BCrypt.Net.BCrypt.Verify(input.Password, user.Password))
            return TypedResults.Unauthorized();

        var token = TokenService.GenerateAccessToken(user, config);

        var refreshToken = TokenService.GenerateRefreshToken();

        await db.RefreshTokens.AddAsync(new RefreshToken
        {
            TokenHash = TokenService.HashRefreshToken(refreshToken),
            UserId = user.Id,
            ExpiresAt = DateTime.UtcNow.AddHours(12)
        }, cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new TokenResponse(token));
    }

    [HttpPut]
    private static async Task<Results<Ok<UserResponse>, BadRequest<string>, NotFound<string>>>
    UpdateAsync(
        int Id,
        UserUpdate input,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.Include(p => p.WorkPage)
        .FirstOrDefaultAsync(u => u.Id == Id, cancellationToken);

        if (user is null)
        {
            return TypedResults.NotFound($"User {Id} not found!");
        }

        user.Name = input.Name;

        await db.SaveChangesAsync(cancellationToken);
        var response = Response(user);

        return TypedResults.Ok(response);

    }

    [HttpDelete]
    private static async Task<Results<NoContent, NotFound<string>, BadRequest<string>>> DeleteAsync(
        int Id,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var user = await db.Users.Include(p => p.WorkPage).FirstOrDefaultAsync(u => u.Id == Id, cancellationToken);
        if (user is null)
        {
            return TypedResults.NotFound($"User {Id} Not Found!");
        }

        var workPage = user.WorkPage;

        if (workPage is not null)
        {
            workPage.Users.Remove(user);
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static UserResponse Response(User user)
    {
        return new UserResponse(
            user.Id,
            user.Name,
            user.Email,
            user.CreateAt,
            user.RefreshToken?.TokenHash ?? string.Empty
        );
    }
}