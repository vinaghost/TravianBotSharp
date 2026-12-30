using System.Text.Json;

using MainCore.UI.Models.Input;

namespace MainCore.Infrasturecture.Extensions
{
    public static class JobExtension
    {
        internal static void EnsureNoPendingJobEdits(AppDbContext context, int villageId)
        {
            if (context.ChangeTracker.Entries<Job>().Any(x => x.Entity.VillageId == villageId && x.State != EntityState.Unchanged))
                throw new InvalidOperationException($"Cannot reorder jobs for village {villageId} while job edits are pending.");
        }

        internal static void RefreshTrackedPositions(AppDbContext context, int villageId)
        {
            var positions = context.Jobs.AsNoTracking().Where(x => x.VillageId == villageId)
                .Select(x => new { x.Id, x.Position }).ToDictionary(x => x.Id, x => x.Position);
            foreach (var entry in context.ChangeTracker.Entries<Job>().Where(x => x.Entity.VillageId == villageId).ToList())
            {
                if (!positions.TryGetValue(entry.Entity.Id, out var position)) continue;
                entry.Property(x => x.Position).CurrentValue = position;
                entry.Property(x => x.Position).OriginalValue = position;
                entry.Property(x => x.Position).IsModified = false;
            }
        }

        extension(AppDbContext context)
        {
            public void AddJob(VillageId villageId, ResourceBuildInput resourceBuildInput, bool toTop = false)
            {
                var (type, level) = resourceBuildInput.Get();
                var plan = new ResourceBuildPlan()
                {
                    Plan = type,
                    Level = level,
                };
                var job = new JobDto()
                {
                    Position = 0,
                    Type = JobTypeEnums.ResourceBuild,
                    Content = JsonSerializer.Serialize(plan),
                };

                context.AddJob(villageId, job, toTop);
            }

            public void AddJob(VillageId villageId, NormalBuildPlan plan, bool toTop = false)
            {
                var job = new JobDto()
                {
                    Position = 0,
                    Type = JobTypeEnums.NormalBuild,
                    Content = JsonSerializer.Serialize(plan),
                };

                context.AddJob(villageId, job, toTop);
            }

            private void AddJob(VillageId villageId, JobDto job, bool toTop = false)
            {
                EnsureNoPendingJobEdits(context, villageId.Value);
                using var transaction = context.Database.BeginTransaction();
                if (toTop)
                {
                    context.Jobs.Where(x => x.VillageId == villageId.Value)
                        .ExecuteUpdate(s => s.SetProperty(x => x.Position, x => x.Position + 1));
                    job.Position = 0;
                }
                else
                {
                    var maxPosition = context.Jobs.Where(x => x.VillageId == villageId.Value)
                        .Select(x => (int?)x.Position).Max();
                    job.Position = checked((maxPosition ?? -1) + 1);
                }

                context.Database.ExecuteSqlInterpolated($"INSERT INTO Jobs (VillageId, Position, Type, Content) VALUES ({villageId.Value}, {job.Position}, {(int)job.Type}, {job.Content})");
                transaction.Commit();
                if (toTop) RefreshTrackedPositions(context, villageId.Value);
            }

            public void DeleteJobById(JobId jobId)
            {
                using var transaction = context.Database.BeginTransaction();
                var target = context.Jobs.AsNoTracking().Where(x => x.Id == jobId.Value)
                    .Select(x => new { x.VillageId, x.Position }).FirstOrDefault();
                if (target is null) return;

                EnsureNoPendingJobEdits(context, target.VillageId);
                context.Jobs.Where(x => x.Id == jobId.Value).ExecuteDelete();
                context.Jobs.Where(x => x.VillageId == target.VillageId && x.Position > target.Position)
                    .ExecuteUpdate(s => s.SetProperty(x => x.Position, x => x.Position - 1));
                transaction.Commit();

                var tracked = context.ChangeTracker.Entries<Job>().FirstOrDefault(x => x.Entity.Id == jobId.Value);
                if (tracked is not null) tracked.State = EntityState.Detached;
                RefreshTrackedPositions(context, target.VillageId);
            }
        }
    }
}