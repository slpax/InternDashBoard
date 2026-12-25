using InternDashBoard.Api.Models;

namespace InternDashBoard.Api.Services.Attendance;

public interface IAttendanceService
{
    Task<bool> FileNoExistsAsync(string fileNo);

    Task<int> SyncFileNumbersAsync();

    Task<List<AttendanceRecord>> GetAttendanceAsync(
        string fileNo);
}