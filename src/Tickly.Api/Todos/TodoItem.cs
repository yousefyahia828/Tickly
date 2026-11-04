using Tickly.Api.Todos.DomainEvents;

namespace Tickly.Api.Todos;

public sealed class TodoItem : Entity
{
    private TodoItem() { }

    public Guid UserId { get; private init; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public Priority Priority { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime CreatedOnUtc { get; private init; }
    public DateTime DueOnUtc { get; private set; }
    public DateTime? CompletedOnUtc { get; private set; }
    public TimeSpan DueWindow { get; private set; }

    // Scored todos are locked: no edits, no reschedule, no reopen, no delete.
    public bool IsScored { get; private init; }

    // Due-soon reminder (fires once)
    public DateTime ReminderOnUtc { get; private set; }
    public DateTime? ReminderSentOnUtc { get; private set; }

    // Overdue reminders (repeat on an interval)
    public DateTime? LastOverdueReminderOnUtc { get; private set; }
    public int OverdueReminderCount { get; private set; }

    public static TodoItem Create(
        Guid userId,
        string title,
        string? description,
        Priority priority,
        DateTime utcNow,
        DateTime dueOnUtc,
        double reminderThreshold,
        bool isScored = false)
    {
        var item = new TodoItem
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Title = title,
            Description = description,
            Priority = priority,
            CreatedOnUtc = utcNow,
            IsScored = isScored
        };
        item.Reschedule(utcNow, dueOnUtc, reminderThreshold);
        item.Raise(new TodoItemCreatedDomainEvent(item.Id));
        return item;
    }

    public void Update(string title, string? description, Priority priority)
    {
        Title = title;
        Description = description;
        Priority = priority;
    }

    public void Reschedule(
        DateTime utcNow,
        DateTime dueOnUtc,
        double reminderThreshold)
    {
        DueOnUtc = dueOnUtc;
        DueWindow = dueOnUtc - utcNow;
        ReminderOnUtc = CreatedOnUtc + DueWindow * reminderThreshold;
        ReminderSentOnUtc = null;
        ResetOverdueReminders();

        // Rescheduling a completed todo means "do this again"
        if (IsCompleted)
        {
            IsCompleted = false;
            CompletedOnUtc = null;
        }
    }

    public void Complete(DateTime utcNow)
    {
        if (!IsCompleted)
        {
            IsCompleted = true;
            CompletedOnUtc = utcNow;

            Raise(new TodoItemCompletedDomainEvent(Id));
        }
    }

    public void Reopen(
        DateTime utcNow,
        double remiderThreshold,
        DateTime? dueOnUtc = null)
    {
        if (IsCompleted)
        {
            IsCompleted = false;
            CompletedOnUtc = null;
            Reschedule(utcNow, dueOnUtc ?? utcNow + DueWindow, remiderThreshold);
            ResetOverdueReminders();
        }
    }

    public void MarkReminderSent(DateTime utcNow) => ReminderSentOnUtc = utcNow;

    public void MarkOverdueReminderSent(DateTime utcNow)
    {
        LastOverdueReminderOnUtc = utcNow;
        OverdueReminderCount++;

        Raise(new TodoItemOverdueReminderDomainEvent(Id, OverdueReminderCount));
    }

    private void ResetOverdueReminders()
    {
        LastOverdueReminderOnUtc = null;
        OverdueReminderCount = 0;
    }
}