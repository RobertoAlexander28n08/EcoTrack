using EcoTrack.Api.Models;
using EcoTrack.Core.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EcoTrack.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<CollectionRequest> CollectionRequests => Set<CollectionRequest>();
    public DbSet<CollectionMaterialRule> CollectionMaterialRules => Set<CollectionMaterialRule>();
    public DbSet<EcoPointRule> EcoPointRules => Set<EcoPointRule>();
    public DbSet<CollectionRoute> CollectionRoutes => Set<CollectionRoute>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().Property(user => user.DisplayName).HasMaxLength(100);
        builder.Entity<CollectionRequest>().HasIndex(request => request.UserId);
        builder.Entity<CollectionRequest>().Property(request => request.Quantity).HasPrecision(8, 2);
        builder.Entity<CollectionRequest>().Property(request => request.Material).HasMaxLength(40);
        builder.Entity<CollectionRequest>().Property(request => request.Address).HasMaxLength(120);
        if (Database.IsSqlite())
        {
            builder.Entity<CollectionRequest>().Property(request => request.Latitude).HasColumnType("REAL");
            builder.Entity<CollectionRequest>().Property(request => request.Longitude).HasColumnType("REAL");
        }
        builder.Entity<CollectionRequest>().Property(request => request.Description).HasMaxLength(240);
        builder.Entity<CollectionRequest>().Property(request => request.Status).HasMaxLength(20);

        builder.Entity<CollectionMaterialRule>().HasIndex(rule => rule.Material).IsUnique();
        var materialProperty = builder.Entity<CollectionMaterialRule>().Property(rule => rule.Material)
            .HasMaxLength(40);
        if (Database.IsSqlite())
            materialProperty.UseCollation("NOCASE");
        else if (Database.IsNpgsql())
            materialProperty.HasColumnType("citext");
        builder.Entity<CollectionMaterialRule>().Property(rule => rule.MinimumQuantityKg).HasPrecision(6, 2);
        builder.Entity<CollectionMaterialRule>().Property(rule => rule.MaximumQuantityKg).HasPrecision(6, 2);
        builder.Entity<CollectionMaterialRule>().Property(rule => rule.PreparationInstructions).HasMaxLength(240);

        builder.Entity<EcoPointRule>()
            .HasOne(rule => rule.MaterialRule)
            .WithOne()
            .HasForeignKey<EcoPointRule>(rule => rule.CollectionMaterialRuleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<EcoPointRule>().HasIndex(rule => rule.CollectionMaterialRuleId).IsUnique();
        builder.Entity<EcoPointRule>().Property(rule => rule.PointsPerKg).HasPrecision(6, 2);
        builder.Entity<EcoPointRule>().Property(rule => rule.BonusThresholdKg).HasPrecision(6, 2);

        builder.Entity<CollectionRoute>()
            .HasMany(route => route.Stops)
            .WithOne()
            .HasForeignKey(stop => stop.RouteId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CollectionRoute>().Navigation(route => route.Stops)
            .HasField("_stops")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Entity<CollectionRoute>().Property(route => route.Name).HasMaxLength(100);
        builder.Entity<RouteStop>().Property(stop => stop.Name).HasMaxLength(100);
        builder.Entity<RouteStop>().Property(stop => stop.Address).HasMaxLength(160);
    }
}
