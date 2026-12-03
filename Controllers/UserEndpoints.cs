using System.Security.Principal;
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

    [HttpPost]
    private static async Task<Results<Created<UserResponse>, BadRequest<string>>>
    CreateAsync(
        UserCreate input,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var user = new User
        {
            Name = input.Name,
            Email = input.Email,
            Password = BCrypt.Net.BCrypt.HashPassword(input.Password),
            ReleaseDate = DateTime.UtcNow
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
        [FromServices] AuthContext db,
        [FromServices] IConfiguration config,
        CancellationToken cancellationToken
    )
    {
        var user = await db.Users.FirstOrDefaultAsync(
            u => u.Email == input.Email,
            cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(input.Password, user.Password))
            return TypedResults.Unauthorized();

        var token = ITokenService.GerarToken(user, config);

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
            user.ReleaseDate
        );
    }
}