using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Turning.Application.Features.Auth;
using Turning.Application.Interfaces;
using Turning.Domain.Common;
using Turning.Domain.Entities;
using Turning.Infrastructure.Persistence;
using Turning.Infrastructure.Repositories;
using Xunit;

namespace Turning.Infrastructure.Tests;

/// <summary>
/// Pruebas contra SQL Server LocalDB de la auditoría de cambios de rol.
/// </summary>
public class RoleAssignmentAuditPersistenceTests : IDisposable
{
    private readonly DbContextOptions<TurningDbContext> _options;
    private readonly TurningDbContext _dbContext;

    public RoleAssignmentAuditPersistenceTests()
    {
        var connectionString =
            $"Server=(localdb)\\MSSQLLocalDB;Database=TurningTests_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";
        _options = new DbContextOptionsBuilder<TurningDbContext>().UseSqlServer(connectionString).Options;
        _dbContext = new TurningDbContext(_options);
        _dbContext.Database.EnsureCreated();
    }

    [Fact]
    public async Task AssignRole_ShouldPersistTheRoleAndItsAuditEntryTogether()
    {
        var admin = UserAccount.Create("admin@example.com", "Admin", "hash", UserRoles.Administrator);
        var participant = UserAccount.Create("ana@example.com", "Ana", "hash", UserRoles.Participant);
        _dbContext.UserAccounts.AddRange(admin, participant);
        await _dbContext.SaveChangesAsync();
        var service = new AuthService(new UserAccountRepository(_dbContext),
            Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        await service.AssignRoleAsync(admin.Id, participant.Id, UserRoles.Researcher);

        await using var reader = new TurningDbContext(_options);
        (await reader.UserAccounts.SingleAsync(u => u.Id == participant.Id)).Role.Should().Be(UserRoles.Researcher);
        var entry = await reader.RoleAssignmentAuditEntries.SingleAsync();
        entry.ActorUserId.Should().Be(admin.Id);
        entry.TargetUserId.Should().Be(participant.Id);
        entry.PreviousRole.Should().Be(UserRoles.Participant);
        entry.NewRole.Should().Be(UserRoles.Researcher);
    }

    public void Dispose()
    {
        _dbContext.Database.EnsureDeleted();
        _dbContext.Dispose();
    }
}
