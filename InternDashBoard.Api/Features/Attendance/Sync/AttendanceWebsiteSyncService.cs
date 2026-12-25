using InternDashBoard.Api.Data;
using InternDashBoard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace InternDashBoard.Api.Features.Attendance.Sync;

// This service has one responsibility:
// convert external website events into daily
// attendance records and save them to SQL Server.
public sealed class AttendanceWebsiteSyncService
    : IAttendanceWebsiteSyncService
{
    private readonly InternDashBoardContext _context;
    private readonly IAttendanceWebsiteClient _websiteClient;
    private readonly ILogger<
        AttendanceWebsiteSyncService> _logger;

    public AttendanceWebsiteSyncService(
        InternDashBoardContext context,
        IAttendanceWebsiteClient websiteClient,
        ILogger<AttendanceWebsiteSyncService> logger)
    {
        _context = context;
        _websiteClient = websiteClient;
        _logger = logger;
    }

    public async Task<AttendanceWebsiteSyncResult>
        SyncRegisteredInternsAsync(
            CancellationToken cancellationToken = default)
    {
        // Download and parse the external website.
        var sourceEvents =
            await _websiteClient.GetEventsAsync(
                cancellationToken);

        // Load only active dashboard accounts that
        // have a File Number.
        var registeredUsers = await _context.Users
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                user.FileNo != null &&
                user.FileNo != "")
            .Select(user => new RegisteredUser(
                user.UserId,
                user.FileNo!))
            .ToListAsync(cancellationToken);

        // A File Number connects the external record
        // to the private internal UserId.
        var usersByFileNo = registeredUsers
            .GroupBy(
                user => user.FileNo,
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        // One intern can have one Online and one OnSite
        // record on the same date.
        var dailyRecords =
            new Dictionary<
                (int UserId, DateOnly Date, bool IsOnline),
                DailyRecord>();

        var registeredEventCount = 0;

        foreach (var sourceEvent in sourceEvents)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            // Ignore attendance for people who are not
            // registered in our dashboard.
            if (!usersByFileNo.TryGetValue(
                    sourceEvent.FileNo,
                    out var registeredUser))
            {
                continue;
            }

            registeredEventCount++;

            var isOnline =
                IsOnline(sourceEvent.RawStatus);

            var key = (
                registeredUser.UserId,
                sourceEvent.Date,
                isOnline);

            if (!dailyRecords.TryGetValue(
                    key,
                    out var dailyRecord))
            {
                dailyRecord = new DailyRecord(
                    registeredUser.UserId,
                    registeredUser.FileNo,
                    sourceEvent.Date,
                    isOnline);

                dailyRecords.Add(
                    key,
                    dailyRecord);
            }

            var isCheckIn =
                IsCheckIn(sourceEvent.RawStatus);

            var isCheckOut =
                IsCheckOut(sourceEvent.RawStatus);

            // Some website records only say
            // "outside working hours."
            //
            // If there is no explicit direction:
            // - before noon is treated as check-in
            // - noon or later is treated as checkout
            if (!isCheckIn && !isCheckOut)
            {
                if (sourceEvent.Time.Hour < 12)
                {
                    isCheckIn = true;
                }
                else
                {
                    isCheckOut = true;
                }
            }

            if (isCheckIn)
            {
                dailyRecord.CheckIns.Add(
                    sourceEvent.Time);
            }

            if (isCheckOut)
            {
                dailyRecord.CheckOuts.Add(
                    sourceEvent.Time);
            }

            if (IsLate(sourceEvent.RawStatus))
            {
                dailyRecord.IsLate = true;
            }
        }

        // Nothing belonging to a registered user
        // was found.
        if (dailyRecords.Count == 0)
        {
            var emptyResult =
                new AttendanceWebsiteSyncResult(
                    SourceEvents:
                        sourceEvents.Count,

                    RegisteredInternEvents:
                        registeredEventCount,

                    DailyRecords:
                        0,

                    InsertedRows:
                        0,

                    UpdatedRows:
                        0,

                    IgnoredUnregisteredRows:
                        sourceEvents.Count -
                        registeredEventCount,

                    SyncedAt:
                        DateTime.UtcNow);

            _logger.LogInformation(
                "Attendance synchronization found no " +
                "events for registered users.");

            return emptyResult;
        }

        var userIds = dailyRecords.Keys
            .Select(key => key.UserId)
            .Distinct()
            .ToList();

        var firstDate = dailyRecords.Keys
            .Min(key => key.Date);

        var lastDate = dailyRecords.Keys
            .Max(key => key.Date);

        // Load existing rows in one database query for
        // each attendance table.
        //
        // This prevents one SQL query per attendance day.
        var existingOnlineRows =
            await _context.OnlineAttendances
                .Where(record =>
                    userIds.Contains(record.UserId) &&
                    record.AttendanceDate >= firstDate &&
                    record.AttendanceDate <= lastDate)
                .ToListAsync(cancellationToken);

        var existingOnsiteRows =
            await _context.OnsiteAttendances
                .Where(record =>
                    userIds.Contains(record.UserId) &&
                    record.AttendanceDate >= firstDate &&
                    record.AttendanceDate <= lastDate)
                .ToListAsync(cancellationToken);

        // GroupBy protects the synchronization from
        // crashing if old duplicate rows already exist.
        var onlineByUserAndDate =
            existingOnlineRows
                .GroupBy(record => (
                    record.UserId,
                    record.AttendanceDate))
                .ToDictionary(
                    group => group.Key,
                    group => group.First());

        var onsiteByUserAndDate =
            existingOnsiteRows
                .GroupBy(record => (
                    record.UserId,
                    record.AttendanceDate))
                .ToDictionary(
                    group => group.Key,
                    group => group.First());

        var now = DateTime.UtcNow;
        var insertedRows = 0;
        var updatedRows = 0;

        foreach (var dailyRecord in
                 dailyRecords.Values)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var checkIn =
                GetEarliestCheckIn(dailyRecord);

            var checkOut =
                GetLatestCheckOut(dailyRecord);

            var attendanceStatus =
                dailyRecord.IsLate
                    ? "Late"
                    : "Present";

            var attendanceType =
                dailyRecord.IsOnline
                    ? "Online"
                    : "OnSite";

            // Stable source ID for this user, date
            // and attendance type.
            var externalRecordId =
                $"WDBCS:{dailyRecord.FileNo}:" +
                $"{dailyRecord.Date:yyyyMMdd}:" +
                $"{attendanceType}";

            var lookupKey = (
                dailyRecord.UserId,
                dailyRecord.Date);

            if (dailyRecord.IsOnline)
            {
                if (onlineByUserAndDate.TryGetValue(
                        lookupKey,
                        out var existing))
                {
                    UpdateOnlineRecord(
                        existing,
                        checkIn,
                        checkOut,
                        attendanceStatus,
                        externalRecordId,
                        now);

                    updatedRows++;
                }
                else
                {
                    var newRecord =
                        new OnlineAttendance
                        {
                            UserId =
                                dailyRecord.UserId,

                            AttendanceDate =
                                dailyRecord.Date,

                            CheckInTime =
                                checkIn,

                            CheckOutTime =
                                checkOut,

                            AttendanceStatus =
                                attendanceStatus,

                            ExternalRecordId =
                                externalRecordId,

                            SourceSystem =
                                "WDBCS",

                            SyncedAt =
                                now,

                            CreatedAt =
                                now
                        };

                    _context.OnlineAttendances.Add(
                        newRecord);

                    // Add it to the local dictionary so
                    // this run cannot add it twice.
                    onlineByUserAndDate[lookupKey] =
                        newRecord;

                    insertedRows++;
                }
            }
            else
            {
                if (onsiteByUserAndDate.TryGetValue(
                        lookupKey,
                        out var existing))
                {
                    UpdateOnsiteRecord(
                        existing,
                        checkIn,
                        checkOut,
                        attendanceStatus,
                        externalRecordId,
                        now);

                    updatedRows++;
                }
                else
                {
                    var newRecord =
                        new OnsiteAttendance
                        {
                            UserId =
                                dailyRecord.UserId,

                            AttendanceDate =
                                dailyRecord.Date,

                            CheckInTime =
                                checkIn,

                            CheckOutTime =
                                checkOut,

                            AttendanceStatus =
                                attendanceStatus,

                            ExternalRecordId =
                                externalRecordId,

                            SourceSystem =
                                "WDBCS",

                            SyncedAt =
                                now,

                            CreatedAt =
                                now
                        };

                    _context.OnsiteAttendances.Add(
                        newRecord);

                    onsiteByUserAndDate[lookupKey] =
                        newRecord;

                    insertedRows++;
                }
            }
        }

        // All inserts and updates are committed together.
        await _context.SaveChangesAsync(
            cancellationToken);

        var result =
            new AttendanceWebsiteSyncResult(
                SourceEvents:
                    sourceEvents.Count,

                RegisteredInternEvents:
                    registeredEventCount,

                DailyRecords:
                    dailyRecords.Count,

                InsertedRows:
                    insertedRows,

                UpdatedRows:
                    updatedRows,

                IgnoredUnregisteredRows:
                    sourceEvents.Count -
                    registeredEventCount,

                SyncedAt:
                    now);

        _logger.LogInformation(
            "Attendance synchronized. " +
            "Source events: {SourceEvents}, " +
            "registered events: {RegisteredEvents}, " +
            "daily records: {DailyRecords}, " +
            "inserted: {Inserted}, " +
            "updated: {Updated}.",
            result.SourceEvents,
            result.RegisteredInternEvents,
            result.DailyRecords,
            result.InsertedRows,
            result.UpdatedRows);

        return result;
    }

    private static DateTime?
        GetEarliestCheckIn(
            DailyRecord dailyRecord)
    {
        if (dailyRecord.CheckIns.Count == 0)
            return null;

        var earliest =
            dailyRecord.CheckIns.Min();

        return dailyRecord.Date.ToDateTime(
            earliest);
    }

    private static DateTime?
        GetLatestCheckOut(
            DailyRecord dailyRecord)
    {
        if (dailyRecord.CheckOuts.Count == 0)
            return null;

        var latest =
            dailyRecord.CheckOuts.Max();

        return dailyRecord.Date.ToDateTime(
            latest);
    }

    private static void UpdateOnlineRecord(
        OnlineAttendance existing,
        DateTime? checkIn,
        DateTime? checkOut,
        string attendanceStatus,
        string externalRecordId,
        DateTime syncedAt)
    {
        // Never erase an existing time when the
        // source website currently omits it.
        if (checkIn.HasValue)
        {
            existing.CheckInTime = checkIn;
        }

        if (checkOut.HasValue)
        {
            existing.CheckOutTime = checkOut;
        }

        existing.AttendanceStatus =
            attendanceStatus;

        existing.ExternalRecordId =
            externalRecordId;

        existing.SourceSystem =
            "WDBCS";

        existing.SyncedAt =
            syncedAt;
    }

    private static void UpdateOnsiteRecord(
        OnsiteAttendance existing,
        DateTime? checkIn,
        DateTime? checkOut,
        string attendanceStatus,
        string externalRecordId,
        DateTime syncedAt)
    {
        if (checkIn.HasValue)
        {
            existing.CheckInTime = checkIn;
        }

        if (checkOut.HasValue)
        {
            existing.CheckOutTime = checkOut;
        }

        existing.AttendanceStatus =
            attendanceStatus;

        existing.ExternalRecordId =
            externalRecordId;

        existing.SourceSystem =
            "WDBCS";

        existing.SyncedAt =
            syncedAt;
    }

    private static bool IsOnline(
        string status)
    {
        // Arabic text: "عن بعد"
        const string arabicRemote =
            "\u0639\u0646 \u0628\u0639\u062F";

        return status.Contains(
                   arabicRemote,
                   StringComparison.OrdinalIgnoreCase) ||
               status.Contains(
                   "Remote",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCheckIn(
        string status)
    {
        // Arabic text: "تحضير"
        const string arabicCheckIn =
            "\u062A\u062D\u0636\u064A\u0631";

        return status.Contains(
                   arabicCheckIn,
                   StringComparison.OrdinalIgnoreCase) ||
               status.Contains(
                   "CheckIn",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsCheckOut(
        string status)
    {
        // Arabic text: "انصراف"
        const string arabicCheckOut =
            "\u0627\u0646\u0635\u0631\u0627\u0641";

        return status.Contains(
                   arabicCheckOut,
                   StringComparison.OrdinalIgnoreCase) ||
               status.Contains(
                   "CheckOut",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLate(
        string status)
    {
        // Arabic text: "متأخر"
        const string arabicLateWithHamza =
            "\u0645\u062A\u0623\u062E\u0631";

        // Arabic text: "متاخر"
        const string arabicLateWithoutHamza =
            "\u0645\u062A\u0627\u062E\u0631";

        return status.Contains(
                   arabicLateWithHamza,
                   StringComparison.OrdinalIgnoreCase) ||
               status.Contains(
                   arabicLateWithoutHamza,
                   StringComparison.OrdinalIgnoreCase) ||
               status.Contains(
                   "Late",
                   StringComparison.OrdinalIgnoreCase);
    }

    private sealed record RegisteredUser(
        int UserId,
        string FileNo);

    private sealed class DailyRecord
    {
        public DailyRecord(
            int userId,
            string fileNo,
            DateOnly date,
            bool isOnline)
        {
            UserId = userId;
            FileNo = fileNo;
            Date = date;
            IsOnline = isOnline;
        }

        public int UserId { get; }

        public string FileNo { get; }

        public DateOnly Date { get; }

        public bool IsOnline { get; }

        public List<TimeOnly> CheckIns { get; } =
            new();

        public List<TimeOnly> CheckOuts { get; } =
            new();

        public bool IsLate { get; set; }
    }
}