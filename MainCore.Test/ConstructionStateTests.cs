using System.Reflection;
using FluentResults;
using MainCore.Features.Update;
using MainCore.Features.UpgradeBuilding;
using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Infrasturecture.Extensions;
using MainCore.Shared.Dtos;
using MainCore.Shared.Enums;
using MainCore.Shared.Errors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace MainCore.Test;

public sealed class ConstructionStateTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly IDbContextFactory<AppDbContext> _factory = Substitute.For<IDbContextFactory<AppDbContext>>();

    public ConstructionStateTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _factory.CreateDbContext().Returns(_ => new AppDbContext(_options));
        using var context = new AppDbContext(_options);
        context.Database.EnsureCreated();
        context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "server" });
        context.Villages.Add(new Village { Id = 10, AccountId = 1, Name = "village" });
        context.SaveChanges();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingTimer_PreservesFutureOrReplacesExpiredCompletion(bool expired)
    {
        var previous = DateTime.Now.AddMinutes(expired ? -1 : 20);
        using (var context = new AppDbContext(_options))
        {
            context.QueueBuildings.Add(new QueueBuilding { VillageId = 10, Type = BuildingEnums.MainBuilding, Level = 3, Location = 26, CompleteTime = previous });
            context.SaveChanges();
        }
        var command = new UpdateBuildingCommand(_factory, null!, null!);
        var method = typeof(UpdateBuildingCommand).GetMethod("UpdateBuildingToDatabase", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var before = DateTime.Now;
        method.Invoke(command, [new VillageId(10), Array.Empty<BuildingDto>(), new[] { new QueueBuildingDto { Type = BuildingEnums.MainBuilding, Level = 3 } }]);
        using var verify = new AppDbContext(_options);
        var row = verify.QueueBuildings.Single();
        row.Location.ShouldBe(26);
        if (expired) row.CompleteTime.ShouldBeInRange(before.AddMinutes(5), DateTime.Now.AddMinutes(5));
        else row.CompleteTime.ShouldBe(previous);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Prerequisite_UsesEarliestQueuedLevelThatMeetsRequirement(bool sufficient)
    {
        var early = DateTime.Now.AddMinutes(1);
        var expected = early.AddMinutes(2);
        using (var context = new AppDbContext(_options))
        {
            context.Buildings.Add(new Building { VillageId = 10, Type = BuildingEnums.RallyPoint, Location = 39, Level = 1 });
            context.QueueBuildings.Add(new QueueBuilding { VillageId = 10, Type = BuildingEnums.MainBuilding, Level = 2, Location = 26, CompleteTime = early });
            if (sufficient)
            {
                context.QueueBuildings.Add(new QueueBuilding { VillageId = 10, Type = BuildingEnums.MainBuilding, Level = 3, Location = 26, CompleteTime = expected });
                context.QueueBuildings.Add(new QueueBuilding { VillageId = 10, Type = BuildingEnums.MainBuilding, Level = 4, Location = 26, CompleteTime = expected.AddMinutes(1) });
            }
            context.SaveChanges();
        }
        var task = new UpgradeBuildingTask(Substitute.For<ILogger>(), null!, null!, _factory, null!, null!, null!, null!, null!, null!);
        var method = typeof(UpgradeBuildingTask).GetMethod("CheckPrerequisite", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var result = (Result)method.Invoke(task, [new VillageId(10), new NormalBuildPlan(BuildingEnums.Barracks, 19, 1)])!;
        var error = result.Errors.OfType<UpgradeError>().Single();
        error.Type.ShouldBe(sufficient ? UpgradeErrorType.PrerequisiteInQueue : UpgradeErrorType.PrerequisiteMissing);
        if (sufficient) ((UpgradeErrorNextExecute)error).NextExecute.ShouldBe(expected);
    }

    [Fact]
    public async Task UnknownQueuedBuilding_DefersPlanningEvenWithAvailablePlusSlot()
    {
        using (var context = new AppDbContext(_options))
        {
            context.AddJob(new VillageId(10), new NormalBuildPlan(BuildingEnums.MainBuilding, 26, 3));
            context.AccountsInfo.Add(new AccountInfo { AccountId = 1, HasPlusAccount = true });
            context.QueueBuildings.Add(new QueueBuilding { VillageId = 10, Type = BuildingEnums.Unknown, Level = 2, CompleteTime = DateTime.Now.AddMinutes(1) });
            context.SaveChanges();
        }
        var command = new GetBuildPlanCommand(_factory, Substitute.For<ILogger>(), null!);
        var method = typeof(GetBuildPlanCommand).GetMethod("HandleAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var before = DateTime.Now;
        var operation = (ValueTask<Result>)method.Invoke(command, [new GetBuildPlanCommand.Command(new AccountId(1), new VillageId(10), new BuildState()), CancellationToken.None])!;
        var result = await operation;
        var error = result.Errors.OfType<UpgradeErrorNextExecute>().Single();
        error.Type.ShouldBe(UpgradeErrorType.ConstructionQueueFull);
        error.NextExecute.ShouldBeInRange(before.AddMinutes(5), DateTime.Now.AddMinutes(5));
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}
