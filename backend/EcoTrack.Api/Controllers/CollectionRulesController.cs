using EcoTrack.Api.Contracts;
using EcoTrack.Api.Data;
using EcoTrack.Core.Domain;
using EcoTrack.Core.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Controllers;

[ApiController]
[Route("api/collection-rules")]
[Authorize]
public sealed class CollectionRulesController(AppDbContext database) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.RequestsCreate)]
    public async Task<IActionResult> GetActive()
    {
        var rules = await database.CollectionMaterialRules
            .AsNoTracking()
            .Where(rule => rule.IsActive)
            .OrderBy(rule => rule.Material)
            .Select(rule => new CollectionRuleResponse(
                rule.Id, rule.Material, rule.MinimumQuantityKg, rule.MaximumQuantityKg,
                rule.PreparationInstructions, rule.IsActive))
            .ToListAsync();
        return Ok(rules);
    }

    [HttpGet("manage")]
    [Authorize(Policy = Permissions.CollectionRulesManage)]
    public async Task<IActionResult> GetAll()
    {
        var rules = await database.CollectionMaterialRules
            .AsNoTracking()
            .OrderBy(rule => rule.Material)
            .Select(rule => new CollectionRuleResponse(
                rule.Id, rule.Material, rule.MinimumQuantityKg, rule.MaximumQuantityKg,
                rule.PreparationInstructions, rule.IsActive))
            .ToListAsync();
        return Ok(rules);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.CollectionRulesManage)]
    public async Task<IActionResult> Create([FromBody] CreateCollectionRuleRequest request)
    {
        CollectionMaterialRule rule;
        try
        {
            rule = CollectionMaterialRule.Create(
                request.Material, request.MinimumQuantityKg, request.MaximumQuantityKg,
                request.PreparationInstructions);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Invalid)
        {
            return BadRequest(new { message = exception.Message });
        }

        if (await database.CollectionMaterialRules.AnyAsync(existing => existing.Material == rule.Material))
            return Conflict(new { message = "Ya existe una regla para ese material." });

        await using var transaction = await database.Database.BeginTransactionAsync();
        database.CollectionMaterialRules.Add(rule);
        await database.SaveChangesAsync();
        database.EcoPointRules.Add(EcoPointRule.Create(rule.Id, 1m, 10m, 5));
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return Created($"/api/collection-rules/manage/{rule.Id}", ToResponse(rule));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Permissions.CollectionRulesManage)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCollectionRuleRequest request)
    {
        var rule = await database.CollectionMaterialRules.FindAsync(id);
        if (rule is null) return NotFound(new { message = "Regla de recolección no encontrada." });

        CollectionMaterialRule validated;
        try
        {
            validated = CollectionMaterialRule.Create(
                request.Material, request.MinimumQuantityKg, request.MaximumQuantityKg,
                request.PreparationInstructions, request.IsActive);
        }
        catch (DomainRuleException exception) when (exception.Kind == DomainRuleErrorKind.Invalid)
        {
            return BadRequest(new { message = exception.Message });
        }

        if (await database.CollectionMaterialRules.AnyAsync(
                existing => existing.Id != id && existing.Material == validated.Material))
            return Conflict(new { message = "Ya existe una regla para ese material." });

        rule.Update(
            validated.Material, validated.MinimumQuantityKg, validated.MaximumQuantityKg,
            validated.PreparationInstructions, validated.IsActive);
        await database.SaveChangesAsync();
        return Ok(ToResponse(rule));
    }

    private static CollectionRuleResponse ToResponse(CollectionMaterialRule rule) =>
        new(rule.Id, rule.Material, rule.MinimumQuantityKg, rule.MaximumQuantityKg,
            rule.PreparationInstructions, rule.IsActive);
}
