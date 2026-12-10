using FluentAssertions;
using NSubstitute;
using Turning.Application.Features.Auth;
using Turning.Application.Interfaces;
using Turning.Domain.Common;
using Turning.Domain.Entities;
using Xunit;

namespace Turning.Application.Tests;

public class RoleAssignmentTests
{
    [Theory]
    [InlineData(UserRoles.Participant)]
    [InlineData(UserRoles.Researcher)]
    public async Task NonAdministrator_ShouldNotAssignRoles(string actorRole)
    {
        var users = Substitute.For<IUserAccountRepository>();
        var actor = UserAccount.Create("actor@example.com", "Actor", "hash", actorRole);
        users.GetByIdAsync(actor.Id, Arg.Any<CancellationToken>()).Returns(actor);
        var service = new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        var action = () => service.AssignRoleAsync(actor.Id, Guid.NewGuid(), UserRoles.Administrator);

        (await action.Should().ThrowAsync<Turning.Application.Exceptions.ApplicationException>()).Which.Code.Should().Be("AUTH_FORBIDDEN");
        await users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        users.DidNotReceive().AddRoleAssignmentAudit(Arg.Any<RoleAssignmentAuditEntry>());
    }

    [Fact]
    public async Task Administrator_ShouldAuditTheRoleChange()
    {
        var (users, service, admin, participant) = AdminAndParticipant();
        RoleAssignmentAuditEntry? entry = null;
        users.AddRoleAssignmentAudit(Arg.Do<RoleAssignmentAuditEntry>(e => entry = e));
        var before = DateTime.UtcNow;

        await service.AssignRoleAsync(admin.Id, participant.Id, UserRoles.Researcher);

        entry.Should().NotBeNull();
        entry!.ActorUserId.Should().Be(admin.Id);
        entry.TargetUserId.Should().Be(participant.Id);
        entry.PreviousRole.Should().Be(UserRoles.Participant);
        entry.NewRole.Should().Be(UserRoles.Researcher);
        entry.OccurredAtUtc.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
        entry.OccurredAtUtc.Kind.Should().Be(DateTimeKind.Utc);
        // La entrada y el rol se guardan en la misma llamada.
        Received.InOrder(() =>
        {
            users.AddRoleAssignmentAudit(Arg.Any<RoleAssignmentAuditEntry>());
            users.SaveChangesAsync(Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Administrator_ShouldNotAudit_WhenTheRoleDoesNotChange()
    {
        var (users, service, admin, participant) = AdminAndParticipant();

        await service.AssignRoleAsync(admin.Id, participant.Id, " participant ");

        users.DidNotReceive().AddRoleAssignmentAudit(Arg.Any<RoleAssignmentAuditEntry>());
    }

    [Theory]
    [InlineData("platano", "AUTH_ROLE_UNKNOWN")]
    [InlineData(UserRoles.Participant, "AUTH_ROLE_SELF_CHANGE")]
    public async Task RejectedChanges_ShouldNotBeAudited(string role, string code)
    {
        var (users, service, admin, participant) = AdminAndParticipant();
        var target = code == "AUTH_ROLE_SELF_CHANGE" ? admin.Id : participant.Id;

        var action = () => service.AssignRoleAsync(admin.Id, target, role);

        (await action.Should().ThrowAsync<Turning.Application.Exceptions.ApplicationException>()).Which.Code.Should().Be(code);
        users.DidNotReceive().AddRoleAssignmentAudit(Arg.Any<RoleAssignmentAuditEntry>());
        await users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UnknownTarget_ShouldNotBeAudited()
    {
        var (users, service, admin, _) = AdminAndParticipant();

        var action = () => service.AssignRoleAsync(admin.Id, Guid.NewGuid(), UserRoles.Researcher);

        await action.Should().ThrowAsync<Turning.Application.Exceptions.NotFoundException>();
        users.DidNotReceive().AddRoleAssignmentAudit(Arg.Any<RoleAssignmentAuditEntry>());
    }

    private static (IUserAccountRepository Users, AuthService Service, UserAccount Admin, UserAccount Participant) AdminAndParticipant()
    {
        var users = Substitute.For<IUserAccountRepository>();
        var admin = UserAccount.Create("admin@example.com", "Admin", "hash", UserRoles.Administrator);
        var participant = UserAccount.Create("participant@example.com", "Participant", "hash", UserRoles.Participant);
        users.GetByIdAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        users.GetByIdAsync(participant.Id, Arg.Any<CancellationToken>()).Returns(participant);
        return (users, new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>()), admin, participant);
    }

    [Fact]
    public async Task Administrator_ShouldAssignACanonicalRole()
    {
        var users = Substitute.For<IUserAccountRepository>();
        var actor = UserAccount.Create("admin@example.com", "Admin", "hash", UserRoles.Administrator);
        var participant = UserAccount.Create("participant@example.com", "Participant", "hash", UserRoles.Participant);
        users.GetByIdAsync(actor.Id, Arg.Any<CancellationToken>()).Returns(actor);
        users.GetByIdAsync(participant.Id, Arg.Any<CancellationToken>()).Returns(participant);
        var service = new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        var result = await service.AssignRoleAsync(actor.Id, participant.Id, " researcher ");

        result.Role.Should().Be(UserRoles.Researcher);
        participant.Role.Should().Be(UserRoles.Researcher);
        await users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(UserRoles.Participant)]
    [InlineData(UserRoles.Researcher)]
    public async Task NonAdministrator_ShouldNotListUsers(string actorRole)
    {
        var users = Substitute.For<IUserAccountRepository>();
        var actor = UserAccount.Create("actor@example.com", "Actor", "hash", actorRole);
        users.GetByIdAsync(actor.Id, Arg.Any<CancellationToken>()).Returns(actor);
        var service = new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        var action = () => service.ListUsersAsync(actor.Id, null, 1, 20);

        (await action.Should().ThrowAsync<Turning.Application.Exceptions.ApplicationException>()).Which.Code.Should().Be("AUTH_FORBIDDEN");
        await users.DidNotReceive().SearchAsync(Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public async Task ListUsers_WithInvalidPaging_ShouldBeRejected(int page, int pageSize)
    {
        var users = Substitute.For<IUserAccountRepository>();
        var admin = UserAccount.Create("admin@example.com", "Admin", "hash", UserRoles.Administrator);
        users.GetByIdAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        var service = new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        var action = () => service.ListUsersAsync(admin.Id, null, page, pageSize);

        (await action.Should().ThrowAsync<Turning.Application.Exceptions.ApplicationException>()).Which.Code.Should().Be("AUTH_INVALID_PAGE");
    }

    [Fact]
    public async Task Administrator_ShouldListUsersWithTheirRoles()
    {
        var users = Substitute.For<IUserAccountRepository>();
        var admin = UserAccount.Create("admin@example.com", "Admin", "hash", UserRoles.Administrator);
        var participant = UserAccount.Create("ana@example.com", "Ana", "hash-secreto", UserRoles.Participant);
        users.GetByIdAsync(admin.Id, Arg.Any<CancellationToken>()).Returns(admin);
        users.SearchAsync("ana", 2, 10, Arg.Any<CancellationToken>())
            .Returns(((IReadOnlyList<UserAccount>)[participant], 11));
        var service = new AuthService(users, Substitute.For<IPasswordHasherService>(), Substitute.For<ITokenService>());

        var result = await service.ListUsersAsync(admin.Id, "ana", 2, 10);

        result.Total.Should().Be(11);
        result.Page.Should().Be(2);
        result.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { participant.Id, participant.Email, FullName = "Ana", Role = UserRoles.Participant });
    }
}
