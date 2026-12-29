using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Infrasturecture.Extensions;
using MainCore.Shared.Dtos;
using MainCore.Shared.Enums;
using MainCore.UI.ViewModels.Tabs.Villages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MainCore.Test;

public sealed class JobOrderingTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _context;
    private static readonly NormalBuildPlan Plan = new(BuildingEnums.MainBuilding, 26, 2);

    public JobOrderingTests()
    {
        _connection.Open();
        _context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        _context.Database.EnsureCreated();
        _context.Accounts.Add(new Account { Id = 1, Username = "player", Server = "server" });
        _context.Villages.AddRange(new Village { Id = 10, AccountId = 1, Name = "one" }, new Village { Id = 20, AccountId = 1, Name = "two" });
        _context.SaveChanges();
    }

    [Fact]
    public void AddDeleteAndMove_PreserveOrderingAndUnrelatedPendingChanges()
    {
        _context.AddJob(new VillageId(10), Plan);
        _context.AddJob(new VillageId(10), Plan);
        _context.AddJob(new VillageId(20), Plan);
        var jobs = _context.Jobs.Where(x => x.VillageId == 10).OrderBy(x => x.Position).ToList();
        var village = _context.Villages.Single(x => x.Id == 10);
        village.Name = "pending";

        _context.AddJob(new VillageId(10), Plan, true);
        jobs.Select(x => x.Position).ShouldBe(new[] { 1, 2 });
        _context.Entry(village).State.ShouldBe(EntityState.Modified);
        _context.Jobs.AsNoTracking().Where(x => x.VillageId == 20).Single().Position.ShouldBe(0);

        _context.DeleteJobById(new JobId(jobs[0].Id));
        _context.Entry(jobs[0]).State.ShouldBe(EntityState.Detached);
        jobs[1].Position.ShouldBe(1);
        _context.Entry(village).State.ShouldBe(EntityState.Modified);
        _context.Jobs.AsNoTracking().Where(x => x.VillageId == 10).OrderBy(x => x.Position).Select(x => x.Position).ToArray().ShouldBe(new[] { 0, 1 });

        _context.MoveJob(new JobId(jobs[1].Id), MoveEnums.Top).ShouldBe(0);
        _context.Jobs.AsNoTracking().Where(x => x.VillageId == 10).OrderBy(x => x.Position).Select(x => x.Position).ToArray().ShouldBe(new[] { 0, 1 });
    }

    [Fact]
    public void AddAtTop_InsertFailureRollsBackShift()
    {
        _context.AddJob(new VillageId(10), Plan);
        _context.Database.ExecuteSqlRaw("CREATE TRIGGER reject_job BEFORE INSERT ON Jobs BEGIN SELECT RAISE(FAIL, 'rejected'); END");
        Should.Throw<SqliteException>(() => _context.AddJob(new VillageId(10), Plan, true));
        _context.Jobs.AsNoTracking().Single().Position.ShouldBe(0);
    }

    [Fact]
    public void AddAtTop_RejectsPendingJobEditsWithoutLosingThem()
    {
        _context.AddJob(new VillageId(10), Plan);
        var job = _context.Jobs.Single();
        job.Content = "pending";
        Should.Throw<InvalidOperationException>(() => _context.AddJob(new VillageId(10), Plan, true));
        _context.Entry(job).State.ShouldBe(EntityState.Modified);
        job.Content.ShouldBe("pending");
        _context.Jobs.AsNoTracking().Single().Position.ShouldBe(0);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
