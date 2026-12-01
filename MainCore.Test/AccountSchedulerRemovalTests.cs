using System.Collections.Concurrent;

using MainCore.Infrasturecture;
using MainCore.Infrasturecture.Entities;
using MainCore.Services;
using MainCore.Shared.Notifications;
using MainCore.Shared.Tasks;

using Microsoft.EntityFrameworkCore;

namespace MainCore.Test;

public class AccountSchedulerRemovalTests
{
    private sealed class AccountWork(AccountId accountId) : AccountTask(accountId);

    private sealed class VillageWork(AccountId accountId, VillageId villageId) : VillageTask(accountId, villageId);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RemoveByType_NotifiesOnlyForSuccessfulRemoval(bool villageTask)
    {
        var accountId = new AccountId(1);
        var villageId = new VillageId(10);
        var otherVillageId = new VillageId(11);
        var queue = new RxQueue(Substitute.For<IDbContextFactory<AppDbContext>>());
        var manager = new TaskManager(queue);
        var received = new ConcurrentQueue<AccountId>();
        var afterAdds = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var afterRemovals = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.RegisterHandler<TasksModified>(notification =>
        {
            if (notification.AccountId == new AccountId(2)) afterAdds.TrySetResult();
            else if (notification.AccountId == new AccountId(3)) afterRemovals.TrySetResult();
            else received.Enqueue(notification.AccountId);
        });

        if (villageTask)
        {
            manager.Add(new VillageWork(accountId, villageId));
            manager.Add(new VillageWork(accountId, otherVillageId));
        }
        else
        {
            manager.Add(new AccountWork(accountId));
        }
        queue.Enqueue(new TasksModified(new AccountId(2)));
        await afterAdds.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        received.Clear();

        if (villageTask)
        {
            manager.Remove<VillageWork>(accountId, villageId);
            manager.Remove<VillageWork>(accountId, villageId);
            var remaining = manager.GetTaskList(accountId).OfType<VillageWork>().ToArray();
            remaining.Length.ShouldBe(1);
            remaining[0].VillageId.ShouldBe(otherVillageId);
        }
        else
        {
            manager.Remove<AccountWork>(accountId);
            manager.Remove<AccountWork>(accountId);
            manager.GetTaskList(accountId).ShouldBeEmpty();
        }

        queue.Enqueue(new TasksModified(new AccountId(3)));
        await afterRemovals.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        received.ToArray().ShouldBe(new[] { accountId });
    }
}