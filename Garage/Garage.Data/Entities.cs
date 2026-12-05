using System;
using System.Collections.Generic;

namespace Garage.Data
{
    public class Role
    {
        public short RoleId { get; set; }
        public string RoleName { get; set; }
    }

    public class Guard
    {
        public int GuardId { get; set; }
        public string BadgeNumber { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public string Phone { get; set; }
        public DateTime HiredDate { get; set; }
        public bool IsWorking { get; set; }

        public string FullName
        {
            get { return (LastName + " " + FirstName + " " + (Patronymic ?? "")).Trim(); }
        }
    }

    public class AppUser
    {
        public int UserId { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string FullName { get; set; }
        public short RoleId { get; set; }
        public int? GuardId { get; set; }
        public bool IsBlocked { get; set; }
        public Role Role { get; set; }
        public Guard Guard { get; set; }
    }

    /// <summary>Арендатор (клиент ГСК).</summary>
    public class Owner
    {
        public int OwnerId { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public string Phone { get; set; }
        public DateTime JoinedDate { get; set; }
        public bool IsActive { get; set; }

        public string FullName
        {
            get { return (LastName + " " + FirstName + " " + (Patronymic ?? "")).Trim(); }
        }
    }

    public class Car
    {
        public int CarId { get; set; }
        public string PlateNumber { get; set; }
        public int OwnerId { get; set; }
        public string BoxNumber { get; set; }
        public string Sector { get; set; }
        public string BrandName { get; set; }
        public string ModelName { get; set; }
        public string ColorName { get; set; }
        public string StatusName { get; set; }
        public bool IsCustomPlate { get; set; }
        public DateTime RegisteredAt { get; set; }
        public Owner Owner { get; set; }
    }

    public class Shift
    {
        public int ShiftId { get; set; }
        public int GuardId { get; set; }
        public DateTime ShiftDate { get; set; }
        public short ShiftNum { get; set; }
        public DateTime? ActualStart { get; set; }
        public DateTime? ActualEnd { get; set; }
        public string StatusName { get; set; }
        public Guard Guard { get; set; }
    }

    public class JournalRecord
    {
        public long RecordId { get; set; }
        public int CarId { get; set; }
        public int EntryShiftId { get; set; }
        public int? ExitShiftId { get; set; }
        public DateTime EntryTime { get; set; }
        public DateTime? ExitTime { get; set; }
        public string Status { get; set; }
        public string CorrectionNote { get; set; }
        public Car Car { get; set; }
        public Shift EntryShift { get; set; }
        public Shift ExitShift { get; set; }
    }

    public class AuditLogEntry
    {
        public long LogId { get; set; }
        public string UserName { get; set; }
        public string EntityName { get; set; }
        public string ActionText { get; set; }
        public DateTime OccurredAt { get; set; }
    }
}
