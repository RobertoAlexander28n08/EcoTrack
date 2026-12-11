using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Core.Domain;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/eco-point-rules")]
[Authorize(Policy = Permissions.CollectionRulesManage)]
public sealed class EcoPointRulesController(AppDbContext database) : ControllerBase
{
    [HttpGet("manage")]
    public async Task<IActionResult> GetAll()
    {
        var rules = await database.EcoPointRules
            .AsNoTracking()
            .Include(rule => rule.MaterialRule)
            .OrderBy(rule => rule.MaterialRule.Material)
            .Select(rule => new EcoPointRuleResponse(
                rule.Id, rule.CollectionMaterialRuleId, rule.MaterialRule.Material,
                rule.PointsPerKg, rule.BonusThresholdKg, rule.BonusPoints, rule.IsActive))
            .ToListAsync();
        return Ok(rules);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateEcoPointRuleRequest request)
    {
        var rule = await database.EcoPointRules
            .Include(item => item.MaterialRule)
            .SingleOrDefaultAsync(item => item.Id == id);
        if (rule is null) return NotFound(new { message = "Regla de puntos ecológicos no encontrada." });

        try
        {
            rule.Update(request.PointsPerKg, request.BonusThresholdKg, request.BonusPoints, request.IsActive);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Invalid)
        {
            return BadRequest(new { message = exception.Message });
        }

        await database.SaveChangesAsync();
        return Ok(ToResponse(rule));
    }

    private static EcoPointRuleResponse ToResponse(EcoPointRule rule) =>
        new(rule.Id, rule.CollectionMaterialRuleId, rule.MaterialRule.Material,
            rule.PointsPerKg, rule.BonusThresholdKg, rule.BonusPoints, rule.IsActive);
}
