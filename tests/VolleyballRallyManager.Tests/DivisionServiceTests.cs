using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using Xunit;

namespace VolleyballRallyManager.Tests;

public sealed class DivisionServiceTests
{
    [Fact]
    public async Task CreateUpdateAndDeleteAsync_ManagesUnusedDivision()
    {
        await using var context = CreateContext();
        var service = new DivisionService(context, NullLogger<DivisionService>.Instance);

        var created = await service.CreateAsync("  Senior  ", "#008000", "admin");
        Assert.Equal("Senior", created.Name);
        Assert.Equal("#008000", created.ColorHex);

        var updated = await service.UpdateAsync(created.Id, "Junior", "#ffd700", "admin");
        Assert.NotNull(updated);
        Assert.Equal("Junior", updated.Name);
        Assert.True(await service.DeleteAsync(created.Id));
        Assert.Null(await service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task DeleteAsync_RefusesDivisionReferencedByTournament()
    {
        await using var context = CreateContext();
        var division = new Division { Name = "Senior", ColorHex = "#008000" };
        context.Divisions.Add(division);
        var tournament = new Tournament { Name = "Test", TournamentDate = DateTime.Now };
        context.TournamentDivisions.Add(new TournamentDivision { TournamentId = tournament.Id, Tournament = tournament, DivisionId = division.Id, Division = division });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = new DivisionService(context, NullLogger<DivisionService>.Instance);

        Assert.False(await service.DeleteAsync(division.Id));
        Assert.NotNull(await context.Divisions.FindAsync([division.Id], TestContext.Current.CancellationToken));
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
