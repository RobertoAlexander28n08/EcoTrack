using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Core.Domain;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize]
public sealed class RequestsController(AppDbContext database) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.RequestsRead)]
    public async Task<IActionResult> GetAll()
    {
        IQueryable<CollectionRequest> requests = database.CollectionRequests.AsNoTracking();
        if (!User.HasClaim("permission", Permissions.RequestsReadAll))
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();
            requests = requests.Where(request => request.UserId == userId);
        }

        var response = await requests.OrderByDescending(request => request.CreatedAtUtc)
            .Select(request => new CollectionRequestResponse(request.Id, request.UserId, request.Material,
                request.Quantity, request.Address, request.Latitude, request.Longitude,
            request.Description, request.Status, request.EcoPointsAwarded, request.CreatedAtUtc))
            .ToListAsync();
        return Ok(response);
    }

    [HttpGet("points/balance")]
    [Authorize(Policy = Permissions.RequestsRead)]
    public async Task<IActionResult> GetPointsBalance()
    {
        var userId = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var balance = await database.CollectionRequests
        .Where(request => request.UserId == userId && request.Status == "Completada")
        .Select(request => (int?)request.EcoPointsAwarded)
        .SumAsync() ?? 0;
        return Ok(new { balance });
    }

    [HttpPost]
    [Authorize(Policy = Permissions.RequestsCreate)]
    public async Task<IActionResult> Create([FromBody] CreateCollectionRequest request)
    {
        var userId = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var material = request.Material?.Trim() ?? "";
        var materialRule = await database.CollectionMaterialRules
            .AsNoTracking()
            .SingleOrDefaultAsync(rule => rule.Material == material && rule.IsActive);

        CollectionRequest entity;
        try
        {
            entity = CollectionRequest.Create(
                userId, materialRule?.Material ?? material, request.Quantity, request.Address, request.Description,
                request.Latitude, request.Longitude, materialRule);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Invalid)
        {
            return BadRequest(new { message = exception.Message });
        }

        database.CollectionRequests.Add(entity);
        await database.SaveChangesAsync();
        var response = new CollectionRequestResponse(entity.Id, entity.UserId, entity.Material,
            entity.Quantity, entity.Address, entity.Latitude, entity.Longitude,
            entity.Description, entity.Status, entity.EcoPointsAwarded, entity.CreatedAtUtc);
        return Created($"/api/requests/{entity.Id}", response);
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = Permissions.RequestsStatusUpdate)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateCollectionStatusRequest request)
    {
        var entity = await database.CollectionRequests.FindAsync(id);
        if (entity is null) return NotFound(new { message = "Solicitud no encontrada." });
        var awardedPoints = 0;
        if (string.Equals(request.Status?.Trim(), "Completada", StringComparison.Ordinal))
        {
            var pointsRule = await database.EcoPointRules
                .Include(rule => rule.MaterialRule)
                .SingleOrDefaultAsync(rule => rule.MaterialRule.Material == entity.Material);
            if (pointsRule is null)
                return Conflict(new { message = "No existe una regla de puntos para el material de esta solicitud." });
            awardedPoints = pointsRule.CalculatePoints(entity.Quantity);
        }

        try
        {
            entity.AdvanceTo(request.Status, awardedPoints);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Conflict)
        {
            return Conflict(new { message = exception.Message });
        }

        await database.SaveChangesAsync();
        return Ok(new CollectionRequestResponse(entity.Id, entity.UserId, entity.Material,
            entity.Quantity, entity.Address, entity.Latitude, entity.Longitude,
            entity.Description, entity.Status, entity.EcoPointsAwarded, entity.CreatedAtUtc));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.RequestsDelete)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await database.CollectionRequests.FindAsync(id);
        if (entity is null) return NotFound(new { message = "Solicitud no encontrada." });
        database.CollectionRequests.Remove(entity);
        await database.SaveChangesAsync();
        return NoContent();
    }
}
