using AuthenticationAPI.Data;
using AuthenticationAPI.DTOs.Request;
using AuthenticationAPI.Models;
using AuthenticationAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationAPI.Controllers;

public static class AuthEndpoint
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/auth").WithTags("Auth");
        group.MapPost("/refresh", RefreshAsync);

        return endpoint;
    }

    public static async Task<IResult> RefreshAsync(
    RefreshTokenDTO input,
    [FromServices] AuthContext db,
    [FromServices] IConfiguration config,
    CancellationToken cancellationToken)
    {
        var tokenHash = TokenService.HashRefreshToken(input.Token);

        var storedToken = await db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt =>
                rt.TokenHash == tokenHash, cancellationToken
            );

        if (storedToken is null)
            return Results.Unauthorized();

        if (storedToken.RevokedAt != null ||
            storedToken.ExpiresAt <= DateTime.UtcNow)
        {
            return Results.Unauthorized();
        }

        // Invalida o token anterior
        storedToken.RevokedAt = DateTime.UtcNow;

        // Gera novos tokens
        var newAccessToken =
            TokenService.GenerateAccessToken(storedToken.User, config);

        var newRefreshToken =
            TokenService.GenerateRefreshToken();

        var newRefreshTokenEntity = new RefreshToken
        {
            TokenHash = TokenService.HashRefreshToken(newRefreshToken),
            UserId = storedToken.UserId,
            ExpiresAt = DateTime.UtcNow.AddHours(12)
        };

        db.RefreshTokens.Add(newRefreshTokenEntity);

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken
        });
    }

}