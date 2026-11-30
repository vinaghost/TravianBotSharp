namespace MainCore.Services
{
    public sealed class AccountSchedulerActor(AccountId accountId, RxQueue rxQueue)
    {
        public bool IsExecuting { get; set; } = false;
        public StatusEnums Status { get; set; } = StatusEnums.Offline;
        public CancellationTokenSource? CancellationTokenSource { get; set; }

        // Tasks are touched by the timer loop, the UI and rx handlers on different threads,
        // so the list is private and every access goes through this lock.
        private readonly Lock _lock = new();
        private readonly List<BaseTask> _tasks = [];

        /// <summary>Returns a copy, so callers can enumerate it while other threads add or remove tasks.</summary>
        public List<BaseTask> GetTasks()
        {
            lock (_lock)
            {
                return [.. _tasks];
            }
        }

        public void Add<T>(T task, bool first) where T : AccountTask
        {
            lock (_lock)
            {
                var existingTask = _tasks.OfType<T>().FirstOrDefault(x => x.Key == task.Key);
                if (existingTask is not null)
                {
                    if (existingTask.ExecuteAt > task.ExecuteAt)
                    {
                        _tasks.Remove(existingTask);
                    }
                    else if (first)
                    {
                        var firstTask = _tasks.OrderBy(x => x.ExecuteAt).FirstOrDefault();
                        if (firstTask is not null)
                        {
                            task.ExecuteAt = firstTask.ExecuteAt.AddHours(-1);

                            if (existingTask.ExecuteAt > task.ExecuteAt)
                            {
                                _tasks.Remove(existingTask);
                            }
                        }
                    }
                    else
                    {
                        return;
                    }
                }

                if (first)
                {
                    var firstTask = _tasks.OrderBy(x => x.ExecuteAt).FirstOrDefault();
                    if (firstTask is not null)
                    {
                        task.ExecuteAt = firstTask.ExecuteAt.AddHours(-1);
                    }
                }

                _tasks.Add(task);
            }

            if (task is VillageTask villageTask)
            {
                rxQueue.Enqueue(new VillageTaskAdded(villageTask));
            }

            rxQueue.Enqueue(new TasksModified(accountId));
        }

        public void Remove(BaseTask task)
        {
            lock (_lock)
            {
                _tasks.Remove(task);
            }

            rxQueue.Enqueue(new TasksModified(accountId));
        }

        public void Remove<T>() where T : AccountTask
        {
            lock (_lock)
            {
                var task = _tasks.OfType<T>().FirstOrDefault(x => x.AccountId == accountId);
                if (task is null) return;

                _tasks.Remove(task);
            }
        }

        public void Remove<T>(VillageId villageId) where T : VillageTask
        {
            lock (_lock)
            {
                var task = _tasks.OfType<T>().FirstOrDefault(x => x.AccountId == accountId && x.VillageId == villageId);
                if (task is null) return;

                _tasks.Remove(task);
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                if (_tasks.Count == 0) return;

                _tasks.Clear();
            }

            rxQueue.Enqueue(new TasksModified(accountId));
        }

        public void SetStatus(StatusEnums status)
        {
            Status = status;
            rxQueue.Enqueue(new StatusModified(accountId, status));
        }
    }
}