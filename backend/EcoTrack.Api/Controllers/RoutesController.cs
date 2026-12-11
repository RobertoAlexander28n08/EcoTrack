using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Core.Domain;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/routes")]
[Authorize]
public sealed class RoutesController(AppDbContext database) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.RoutesRead)]
    public async Task<IActionResult> GetAll()
    {
        var routes = await database.CollectionRoutes.Include(route => route.Stops)
            .AsNoTracking().OrderBy(route => route.Name).ToListAsync();
        return Ok(routes.Select(ToResponse));
    }

    [HttpPost("{routeId:guid}/start")]
    [Authorize(Policy = Permissions.RoutesManage)]
    public async Task<IActionResult> Start(Guid routeId)
    {
        var route = await database.CollectionRoutes.Include(item => item.Stops)
            .FirstOrDefaultAsync(item => item.Id == routeId);
        if (route is null) return NotFound(new { message = "Ruta no encontrada." });
        try
        {
            route.Start(DateTime.UtcNow);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Conflict)
        {
            return Conflict(new { message = exception.Message });
        }
        await database.SaveChangesAsync();
        return Ok(ToResponse(route));
    }

    [HttpPost("{routeId:guid}/stops/{stopId:guid}/complete")]
    [Authorize(Policy = Permissions.RoutesManage)]
    public async Task<IActionResult> CompleteStop(Guid routeId, Guid stopId)
    {
        var route = await database.CollectionRoutes.Include(item => item.Stops)
            .FirstOrDefaultAsync(item => item.Id == routeId);
        if (route is null) return NotFound(new { message = "Ruta no encontrada." });
        try
        {
            route.CompleteStop(stopId, DateTime.UtcNow);
        }
        catch (DomainRuleException exception)
        {
            return exception.Kind switch
            {
                DomainRuleErrorKind.NotFound => NotFound(new { message = exception.Message }),
                DomainRuleErrorKind.Conflict => Conflict(new { message = exception.Message }),
                _ => BadRequest(new { message = exception.Message })
            };
        }
        await database.SaveChangesAsync();
        return Ok(ToResponse(route));
    }

    [HttpPost("{routeId:guid}/finish")]
    [Authorize(Policy = Permissions.RoutesManage)]
    public async Task<IActionResult> Finish(Guid routeId)
    {
        var route = await database.CollectionRoutes.Include(item => item.Stops)
            .FirstOrDefaultAsync(item => item.Id == routeId);
        if (route is null) return NotFound(new { message = "Ruta no encontrada." });
        try
        {
            route.Finish(DateTime.UtcNow);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Conflict)
        {
            return Conflict(new { message = exception.Message });
        }
        await database.SaveChangesAsync();
        return Ok(ToResponse(route));
    }

    private static CollectionRouteResponse ToResponse(CollectionRoute route) => new(
        route.Id,
        route.Name,
        route.StartedAtUtc is not null,
        route.FinishedAtUtc is not null,
        route.Stops.OrderBy(stop => stop.Name)
            .Select(stop => new RouteStopResponse(stop.Id, stop.Name, stop.Address, stop.CompletedAtUtc is not null))
            .ToArray());
}
