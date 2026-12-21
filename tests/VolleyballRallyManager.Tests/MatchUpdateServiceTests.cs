using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using VolleyballRallyManager.Lib.Workers;
using Xunit;

namespace VolleyballRallyManager.Tests;

public sealed class MatchUpdateServiceTests
{
    [Fact]
    public async Task UpdateAndDeleteMatchUpdateAsync_PersistsOnlyEditableFields()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var original = new MatchUpdate
        {
            MatchId = Guid.NewGuid(),
            Content = "Old update",
            UpdateType = UpdateType.Other,
            CreatedBy = "admin"
        };
        context.MatchUpdates.Add(original);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new MatchService(
            context,
            new TournamentChannel(new Mock<ILogger<TournamentChannel>>().Object),
            new Mock<ILogger<MatchService>>().Object);
        var replacement = new MatchUpdate
        {
            Id = original.Id,
            MatchId = original.MatchId,
            Content = "Revised update",
            UpdateType = UpdateType.MatchStarted,
            CreatedAt = DateTime.Now.AddMinutes(-1)
        };

        var updated = await service.UpdateMatchUpdateAsync(replacement);

        Assert.NotNull(updated);
        Assert.Equal("Revised update", updated.Content);
        Assert.Equal(UpdateType.MatchStarted, updated.UpdateType);
        Assert.True(await service.DeleteMatchUpdateAsync(original.Id));
        Assert.False(await service.DeleteMatchUpdateAsync(original.Id));
    }
}
