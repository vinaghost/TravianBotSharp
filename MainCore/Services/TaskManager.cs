using System.Collections.Concurrent;

namespace MainCore.Services;

[RegisterSingleton]
public sealed class TaskManager(RxQueue rxQueue)
{
    private readonly ConcurrentDictionary<AccountId, AccountSchedulerActor> _actors = [];

    public BaseTask? GetCurrentTask(AccountId accountId)
    {
        var tasks = GetTaskList(accountId);
        return tasks.Find(x => x.Stage == StageEnums.Executing);
    }

    public async Task StopCurrentTask(AccountId accountId)
    {
        var actor = GetActor(accountId);
        actor.RequestStop();

        // Execute always resets the executing flag, even when the task throws, so this loop ends
        while (actor.IsExecuting)
        {
            await Task.Delay(100);
        }
        SetStatus(accountId, StatusEnums.Paused);
    }

    public void Add<T>(T task, bool first = false) where T : AccountTask
    {
        var actor = GetActor(task.AccountId);
        actor.Add(task, first);
    }

    public bool IsExist<T>(AccountId accountId) where T : BaseTask
    {
        return GetTaskList(accountId)
            .OfType<T>()
            .Any(x => x.Key == $"{accountId}");
    }

    public bool IsExist<T>(AccountId accountId, VillageId villageId) where T : BaseTask
    {
        return GetTaskList(accountId)
            .OfType<T>()
            .Any(x => x.Key == $"{accountId}-{villageId}");
    }

    public void Remove(AccountId accountId, BaseTask task)
    {
        var actor = GetActor(accountId);
        actor.Remove(task);
    }

    public void Remove(AccountId accountId, VillageId villageId)
    {
        var actor = GetActor(accountId);
        actor.Remove(villageId);
    }

    public void Remove<T>(AccountId accountId) where T : AccountTask
    {
        var actor = GetActor(accountId);
        actor.Remove<T>();
    }

    public void Remove<T>(AccountId accountId, VillageId villageId) where T : VillageTask
    {
        var actor = GetActor(accountId);
        actor.Remove<T>(villageId);
    }

    public void Clear(AccountId accountId)
    {
        var actor = GetActor(accountId);
        actor.Clear();
    }

    /// <summary>Returns a snapshot of the tasks, modifying it does not affect the scheduler.</summary>
    public List<BaseTask> GetTaskList(AccountId accountId)
    {
        var actor = GetActor(accountId);
        return actor.GetTasks();
    }

    public StatusEnums GetStatus(AccountId accountId)
    {
        var actor = GetActor(accountId);
        return actor.Status;
    }

    public void SetStatus(AccountId accountId, StatusEnums status)
    {
        var actor = GetActor(accountId);
        actor.SetStatus(status);
    }

    public AccountSchedulerActor GetActor(AccountId accountId)
    {
        return _actors.GetOrAdd(accountId, static (id, state) => new AccountSchedulerActor(id, state), rxQueue);
    }
}