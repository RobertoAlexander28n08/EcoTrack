using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = Permissions.CollectionRulesManage)]
public sealed class ReportsController(AppDbContext database) : ControllerBase
{
    [HttpGet("collections-by-material")]
    public async Task<IActionResult> GetCollectionsByMaterial()
    {
        var completedRequests = database.CollectionRequests
            .AsNoTracking()
            .Where(request => request.Status == "Completada");

        var report = await (
            from materialRule in database.CollectionMaterialRules.AsNoTracking()
            join pointsRule in database.EcoPointRules.AsNoTracking()
                on materialRule.Id equals pointsRule.CollectionMaterialRuleId
            join request in completedRequests
                on materialRule.Material equals request.Material into matchingRequests
            orderby materialRule.Material
            select new CollectionMaterialReportResponse(
                materialRule.Material,
                materialRule.IsActive,
                materialRule.MinimumQuantityKg,
                materialRule.MaximumQuantityKg,
                pointsRule.PointsPerKg,
                pointsRule.BonusThresholdKg,
                pointsRule.BonusPoints,
                matchingRequests.Count(),
                matchingRequests.Sum(request => (double?)request.Quantity) ?? 0d,
                matchingRequests.Sum(request => (int?)request.EcoPointsAwarded) ?? 0))
            .ToListAsync();

        return Ok(report);
    }
}
