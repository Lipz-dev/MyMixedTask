using AuthenticationAPI.Data;
using AuthenticationAPI.DTOs.Request;
using AuthenticationAPI.DTOs.Response;
using AuthenticationAPI.Models;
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

        //group.MapGet("/", GetAllAsync);
        group.MapGet("/{id:int}", GetByIdAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:int}", UpdateAsync);
        group.MapDelete("/{id:int}", DeleteAsync);

        return endpoint;
    }

    [HttpGet("GetWorkPage/{Id}")]
    private static async Task<Results<Ok<WorkPageResponse>, NotFound<string>>>
    GetByIdAsync(
        int Id,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var workPage = await db.WorkPages.Include(u => u.Users)
            .FirstOrDefaultAsync(w => w.Id == Id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"(Work Page {Id:int} Not Found!)");
        }

        var response = Response(workPage);

        return TypedResults.Ok(response);
    }

    [HttpPost("CreateWorkPage")]
    public static async Task<Results<Created<WorkPageResponse>, BadRequest<string>>>
    CreateAsync(
        WorkPageCreate input,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken)
    {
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

        var response = Response(workPage);

        db.WorkPages.Add(workPage);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/workpages/{workPage.Id}", response);
    }

    [HttpPut("UpdateWorkPage{Id}")]
    public static async Task<Results<Ok<WorkPageResponse>, NotFound<string>, BadRequest<string>>>
    UpdateAsync(
        int Id,
        WorkPageUpdate input,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var workPage = await db.WorkPages.Include(u => u.Users).FirstOrDefaultAsync(p => p.Id == Id);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {Id} not found!");
        }

        workPage.Title = input.Title;
        workPage.Content = input.Content;

        await db.SaveChangesAsync(cancellationToken);

        var response = Response(workPage);

        return TypedResults.Ok(response);


    }

    [HttpDelete("DeleteWorkPage{id}")]
    public static async Task<Results<NoContent, NotFound<string>>>
    DeleteAsync(
        int Id,
        [FromServices] AuthContext db,
        CancellationToken cancellationToken
    )
    {
        var workPage = await db.WorkPages.Include(u => u.Users)
            .FirstOrDefaultAsync(wp => wp.Id == Id, cancellationToken);

        if (workPage is null)
        {
            return TypedResults.NotFound($"Work Page {Id} Not Found!");
        }

        foreach (var users in workPage.Users)
        {
            workPage.Users.Remove(users);
        }

        db.WorkPages.Remove(workPage);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();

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