namespace MainCore.Services
{
    public sealed class AccountSchedulerActor(AccountId accountId, RxQueue rxQueue)
    {
        // Tasks, status and the running execution are touched by the timer loop, the UI and rx handlers
        // on different threads, so they are private and every access goes through this lock.
        private readonly Lock _lock = new();

        private readonly List<BaseTask> _tasks = [];
        private StatusEnums _status = StatusEnums.Offline;
        private bool _isExecuting = false;
        private CancellationTokenSource? _cancellationTokenSource;

        public bool IsExecuting
        {
            get
            {
                lock (_lock)
                {
                    return _isExecuting;
                }
            }
        }

        public StatusEnums Status
        {
            get
            {
                lock (_lock)
                {
                    return _status;
                }
            }
        }

        /// <summary>
        /// Marks the task as running if the account is still online and nothing else is running.
        /// Returns null when execution must not start (for example a pause was requested meanwhile).
        /// </summary>
        public CancellationTokenSource? BeginExecution(BaseTask task)
        {
            CancellationTokenSource cts;
            lock (_lock)
            {
                if (_status != StatusEnums.Online || _isExecuting) return null;

                cts = new CancellationTokenSource();
                _cancellationTokenSource = cts;
                _isExecuting = true;
                task.Stage = StageEnums.Executing;
            }

            rxQueue.Enqueue(new TasksModified(accountId));
            return cts;
        }

        public void EndExecution(BaseTask task, CancellationTokenSource cts)
        {
            lock (_lock)
            {
                task.Stage = StageEnums.Waiting;
                _isExecuting = false;
                _cancellationTokenSource = null;
            }

            cts.Dispose();
            rxQueue.Enqueue(new TasksModified(accountId));
        }

        /// <summary>
        /// Stops new executions from starting (an online account becomes Pausing) and cancels the running one.
        /// </summary>
        public void RequestStop()
        {
            CancellationTokenSource? cts;
            var pausing = false;
            lock (_lock)
            {
                if (_status == StatusEnums.Online)
                {
                    _status = StatusEnums.Pausing;
                    pausing = true;
                }
                cts = _cancellationTokenSource;
            }

            if (pausing) rxQueue.Enqueue(new StatusModified(accountId, StatusEnums.Pausing));

            try
            {
                cts?.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // the execution finished at the same time, nothing left to cancel
            }
        }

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
                            var now = DateTime.Now;
                            if (firstTask.ExecuteAt < now)
                            {
                                task.ExecuteAt = firstTask.ExecuteAt.AddHours(-1);
                            }
                            else
                            {
                                task.ExecuteAt = now;
                            }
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
                        var now = DateTime.Now;
                        if (firstTask.ExecuteAt < now)
                        {
                            task.ExecuteAt = firstTask.ExecuteAt.AddHours(-1);
                        }
                        else
                        {
                            task.ExecuteAt = now;
                        }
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

        public void Remove(VillageId villageId)
        {
            lock (_lock)
            {
                _tasks.RemoveAll(x => x is VillageTask vt && vt.VillageId == villageId);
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

            rxQueue.Enqueue(new TasksModified(accountId));
        }

        public void Remove<T>(VillageId villageId) where T : VillageTask
        {
            lock (_lock)
            {
                var task = _tasks.OfType<T>().FirstOrDefault(x => x.AccountId == accountId && x.VillageId == villageId);
                if (task is null) return;

                _tasks.Remove(task);
            }

            rxQueue.Enqueue(new TasksModified(accountId));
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
            lock (_lock)
            {
                _status = status;
            }

            rxQueue.Enqueue(new StatusModified(accountId, status));
        }
    }
}