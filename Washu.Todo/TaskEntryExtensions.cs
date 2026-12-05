namespace Washu.Todo;

using Tasks;

public readonly record struct NotCompleted;
public readonly record struct Overdue(TimeSpan TimeOverdue);
public readonly record struct NotCompletedInTime(TimeSpan LateFor);
public readonly record struct Completed;

public union TaskCompletionState(NotCompleted, Overdue, NotCompletedInTime, Completed);
public static class TaskEntryExtensions
{
    extension(TaskEntry entry)
    {
        public TaskCompletionState DetermineCompletionState(DateTimeOffset now)
        {
            var completed = entry is { IsCompleted: true, DateCompleted: not null };
            var notCompleteInTime = completed && entry.DateCompleted > entry.GoalDate;
            var overdue = !completed && now > entry.GoalDate;
    
            if (overdue) return new Overdue(now - entry.GoalDate);
            if (!completed) return new NotCompleted();
            return notCompleteInTime
                ? new NotCompletedInTime(entry.DateCompleted!.Value - entry.GoalDate)
                : new Completed();
        }
    }
}