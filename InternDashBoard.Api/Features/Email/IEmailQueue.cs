namespace InternDashBoard.Api.Features.Email;

public interface IEmailQueue
{
    System.Threading.Tasks.Task QueueTaskAssignedAsync(
        int taskId,
        int assignedUserId,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task QueueAnnouncementAsync(
        int announcementId,
        CancellationToken cancellationToken = default);
}