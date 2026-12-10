using System.Security.Claims;
using AuthenticationAPI.Data;
using AuthenticationAPI.DTOs.Request;
using AuthenticationAPI.DTOs.Response;
using AuthenticationAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthenticationAPI.Controllers;

public static class PageEndpoint
{
    public static IEndpointRouteBuilder MapWorkPageEndpoints(this IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/workpages").WithTags("WorkPages");

        group.MapGet("/{id:int}", GetByIdAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", DeleteAsync);

        return endpoint;
    }

    [HttpGet("GetWorkPage/{Id}")]
    [Authorize(Policy = "RequireReaderOrEditorRole")]
    private static async Task<Results<Ok<WorkPageResponse>, NotFound<string>, UnauthorizedHttpResult, ForbidHttpResult>>
    GetByIdAsync(
        int Id,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken
    )
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = await db.WorkPages.Include(u => u.Users)
            .FirstOrDefaultAsync(w => w.Id == Id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"(Work Page {Id} Not Found!)");
        }

        // Verificar se o usuário tem acesso a este WorkPage
        var hasAccess = workPage.Users.Any(u => u.Id == userId);
        if (!hasAccess)
        {
            return TypedResults.Forbid();
        }

        var response = Response(workPage);

        return TypedResults.Ok(response);
    }

    [HttpPost("CreateWorkPage")]
    [Authorize(Policy = "RequireEditorRole")]
    public static async Task<Results<Created<WorkPageResponse>, BadRequest<string>, UnauthorizedHttpResult>>
    CreateAsync(
        WorkPageCreate input,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = new WorkPage
        {
            Title = input.Title,
            Content = input.Content,
            ReleaseDate = DateTime.UtcNow
        };

        if (workPage is null)
        {
            return TypedResults.BadRequest("Invalid Input");
        }

        var creator = await db.Users.FindAsync(userId, cancellationToken);
        if (creator is not null)
        {
            workPage.Users.Add(creator);
        }

        var response = Response(workPage);

        db.WorkPages.Add(workPage);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/workpages/{workPage.Id}", response);
    }

    [HttpPut("UpdateWorkPage{Id}")]
    [Authorize(Policy = "CanEditWorkPage")]
    public static async Task<Results<Ok<WorkPageResponse>, NotFound<string>, BadRequest<string>, UnauthorizedHttpResult, ForbidHttpResult>>
    UpdateAsync(
        int Id,
        WorkPageUpdate input,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken
    )
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = await db.WorkPages
            .Include(wp => wp.Users)
            .FirstOrDefaultAsync(p => p.Id == Id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {Id} not found!");
        }

        // Verificar se o usuário tem acesso a este WorkPage (é colaborador)
        var hasAccess = workPage.Users.Any(u => u.Id == userId);
        if (!hasAccess)
        {
            return TypedResults.Forbid();
        }

        workPage.Title = input.Title ?? workPage.Title;
        workPage.Content = input.Content ?? workPage.Content;

        await db.SaveChangesAsync(cancellationToken);

        var response = Response(workPage);

        return TypedResults.Ok(response);
    }

    [HttpDelete("DeleteWorkPage{id}")]
    [Authorize(Policy = "RequireEditorRole")]
    public static async Task<Results<NoContent, NotFound<string>, UnauthorizedHttpResult, ForbidHttpResult>>
    DeleteAsync(
        int Id,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken
    )
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = await db.WorkPages.Include(u => u.Users)
            .FirstOrDefaultAsync(wp => wp.Id == Id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {Id} Not Found!");
        }

        // Apenas o criador (ou admins) podem deletar - verificar se é owner
        var isOwner = workPage.Users.Any(u => u.Id == userId);
        if (!isOwner)
        {
            return TypedResults.Forbid();
        }

        foreach (var users in workPage.Users)
        {
            workPage.Users.Remove(users);
        }

        db.WorkPages.Remove(workPage);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();

    }

    [HttpPost("{id:int}/collaborators")]
    [Authorize(Policy = "RequireEditorRole")]
    public static async Task<Results<Ok<WorkPageResponse>, NotFound<string>, BadRequest<string>, UnauthorizedHttpResult, ForbidHttpResult>>
    AddCollaboratorAsync(
        int id,
        [FromBody] int collaboratorUserId,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken
    )
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var currentUserId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = await db.WorkPages
            .Include(wp => wp.Users)
            .FirstOrDefaultAsync(wp => wp.Id == id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {id} not found!");
        }

        // Apenas o owner pode adicionar colaboradores
        var isOwner = workPage.Users.Any(u => u.Id == currentUserId);
        if (!isOwner)
        {
            return TypedResults.Forbid();
        }

        var collaborator = await db.Users.FindAsync(collaboratorUserId, cancellationToken);
        if (collaborator is null)
        {
            return TypedResults.BadRequest("Collaborator user not found");
        }

        if (workPage.Users.Any(u => u.Id == collaboratorUserId))
        {
            return TypedResults.BadRequest("User is already a collaborator");
        }

        workPage.Users.Add(collaborator);
        await db.SaveChangesAsync(cancellationToken);

        var response = Response(workPage);
        return TypedResults.Ok(response);
    }

    [HttpDelete("{id:int}/collaborators/{collaboratorUserId:int}")]
    [Authorize(Policy = "RequireEditorRole")]
    public static async Task<Results<Ok<WorkPageResponse>, NotFound<string>, UnauthorizedHttpResult, ForbidHttpResult>>
    RemoveCollaboratorAsync(
        int id,
        int collaboratorUserId,
        [FromServices] AuthContext db,
        ClaimsPrincipal user,
        CancellationToken cancellationToken
    )
    {
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim.Value, out var currentUserId))
        {
            return TypedResults.Unauthorized();
        }

        var workPage = await db.WorkPages
            .Include(wp => wp.Users)
            .FirstOrDefaultAsync(wp => wp.Id == id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {id} not found!");
        }

        // Apenas o owner pode remover colaboradores
        var isOwner = workPage.Users.Any(u => u.Id == currentUserId);
        if (!isOwner)
        {
            return TypedResults.Forbid();
        }

        var collaborator = workPage.Users.FirstOrDefault(u => u.Id == collaboratorUserId);
        if (collaborator is null)
        {
            return TypedResults.NotFound("Collaborator not found in this WorkPage");
        }

        workPage.Users.Remove(collaborator);
        await db.SaveChangesAsync(cancellationToken);

        var response = Response(workPage);
        return TypedResults.Ok(response);
    }


    public static WorkPageResponse Response(WorkPage workPage)
    {
        return new WorkPageResponse
        (
            workPage.Title,
            workPage.Content,
            workPage.ReleaseDate,
            workPage.Users.Select(a => a.Name).ToList()
        );
    }
}