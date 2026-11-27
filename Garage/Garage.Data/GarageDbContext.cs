using System;
using System.Collections.Generic;
using System.Linq;

namespace Garage.Data
{
    /// <summary>Контекст данных ПС «Автомобильный гараж» с предзаполненными данными ГСК.</summary>
    public class GarageDbContext
    {
        public static readonly List<Role> Roles = new List<Role>();
        public static readonly List<Guard> Guards = new List<Guard>();
        public static readonly List<AppUser> Users = new List<AppUser>();
        public static readonly List<Owner> Owners = new List<Owner>();
        public static readonly List<Car> Cars = new List<Car>();
        public static readonly List<Shift> Shifts = new List<Shift>();
        public static readonly List<JournalRecord> JournalRecords = new List<JournalRecord>();
        public static readonly List<AuditLogEntry> AuditLog = new List<AuditLogEntry>();

        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            var rGuard = new Role { RoleId = 1, RoleName = "сторожКПП" };
            var rChair = new Role { RoleId = 2, RoleName = "председательГСК" };
            Roles.AddRange(new[] { rGuard, rChair });

            var g1 = new Guard { GuardId = 1, BadgeNumber = "СТ-001", LastName = "Соколов", FirstName = "Виктор", Patronymic = "Иванович", Phone = "+79181001122", HiredDate = new DateTime(2024, 3, 10), IsWorking = true };
            var g2 = new Guard { GuardId = 2, BadgeNumber = "СТ-002", LastName = "Кузьмин", FirstName = "Пётр", Patronymic = "Сергеевич", Phone = "+79181002233", HiredDate = new DateTime(2024, 5, 15), IsWorking = true };
            var g3 = new Guard { GuardId = 3, BadgeNumber = "СТ-003", LastName = "Абрамов", FirstName = "Николай", Patronymic = "Ильич", Phone = "+79181003344", HiredDate = new DateTime(2025, 1, 20), IsWorking = true };
            Guards.AddRange(new[] { g1, g2, g3 });

            Users.AddRange(new[]
            {
                new AppUser { UserId = 1, Login = "chairman", PasswordHash = "12345678", FullName = "Петросян Павел Юрьевич", RoleId = 2, Role = rChair },
                new AppUser { UserId = 2, Login = "guard1", PasswordHash = "12345678", FullName = "Соколов Виктор Иванович", RoleId = 1, GuardId = 1, Role = rGuard, Guard = g1 },
                new AppUser { UserId = 3, Login = "guard2", PasswordHash = "12345678", FullName = "Кузьмин Пётр Сергеевич", RoleId = 1, GuardId = 2, Role = rGuard, Guard = g2 }
            });

            var ow1 = new Owner { OwnerId = 1, LastName = "Петросян", FirstName = "Павел", Patronymic = "Юрьевич", Phone = "+79184102233", BoxNumber = "41", Sector = "А", AreaSqm = 24.0m, JoinedDate = new DateTime(2023, 9, 1), IsActive = true };
            var ow2 = new Owner { OwnerId = 2, LastName = "Иванов", FirstName = "Сергей", Patronymic = "Александрович", Phone = "+79185501122", BoxNumber = "12", Sector = "А", AreaSqm = 18.0m, JoinedDate = new DateTime(2022, 4, 12), IsActive = true };
            var ow3 = new Owner { OwnerId = 3, LastName = "Коваленко", FirstName = "Дмитрий", Patronymic = "Викторович", Phone = "+79283344556", BoxNumber = "08", Sector = "А", AreaSqm = 18.0m, JoinedDate = new DateTime(2023, 2, 18), IsActive = true };
            var ow4 = new Owner { OwnerId = 4, LastName = "Морозов", FirstName = "Алексей", Patronymic = "Николаевич", Phone = "+79189988776", BoxNumber = "105", Sector = "В", AreaSqm = 22.0m, JoinedDate = new DateTime(2021, 11, 5), IsActive = true };
            var ow5 = new Owner { OwnerId = 5, LastName = "Белова", FirstName = "Ольга", Patronymic = "Игоревна", Phone = "+79612233445", BoxNumber = "64", Sector = "Б", AreaSqm = 18.0m, JoinedDate = new DateTime(2023, 6, 15), IsActive = true };
            var ow6 = new Owner { OwnerId = 6, LastName = "Тарасов", FirstName = "Игорь", Patronymic = "Геннадьевич", Phone = "+79187766554", BoxNumber = "27", Sector = "А", AreaSqm = 18.0m, JoinedDate = new DateTime(2022, 8, 20), IsActive = true };
            var ow7 = new Owner { OwnerId = 7, LastName = "Семёнов", FirstName = "Павел", Patronymic = "Игоревич", Phone = "+79094455667", BoxNumber = "83", Sector = "Б", AreaSqm = 18.0m, JoinedDate = new DateTime(2024, 1, 10), IsActive = true };
            Owners.AddRange(new[] { ow1, ow2, ow3, ow4, ow5, ow6, ow7 });

            var c1 = new Car { CarId = 1, PlateNumber = "А814КВ193", OwnerId = 1, Owner = ow1, BrandName = "LADA", ModelName = "Vesta NG", ColorName = "белый", StatusName = "допущен", RegisteredAt = new DateTime(2024, 9, 10) };
            var c2 = new Car { CarId = 2, PlateNumber = "К450МН93", OwnerId = 2, Owner = ow2, BrandName = "Toyota", ModelName = "Camry", ColorName = "чёрный", StatusName = "допущен", RegisteredAt = new DateTime(2023, 5, 20) };
            var c3 = new Car { CarId = 3, PlateNumber = "М102ОР123", OwnerId = 3, Owner = ow3, BrandName = "Kia", ModelName = "Rio", ColorName = "серый", StatusName = "допущен", RegisteredAt = new DateTime(2023, 7, 14) };
            var c4 = new Car { CarId = 4, PlateNumber = "Е777ХХ93", OwnerId = 4, Owner = ow4, BrandName = "BMW", ModelName = "X5", ColorName = "чёрный", StatusName = "допущен", RegisteredAt = new DateTime(2022, 11, 30) };
            var c5 = new Car { CarId = 5, PlateNumber = "В309СТ193", OwnerId = 5, Owner = ow5, BrandName = "Hyundai", ModelName = "Creta", ColorName = "синий", StatusName = "допущен", RegisteredAt = new DateTime(2023, 8, 12) };
            var c6 = new Car { CarId = 6, PlateNumber = "О518АА93", OwnerId = 6, Owner = ow6, BrandName = "Volkswagen", ModelName = "Polo", ColorName = "белый", StatusName = "допущен", RegisteredAt = new DateTime(2022, 10, 5) };
            var c7 = new Car { CarId = 7, PlateNumber = "Р904ТУ93", OwnerId = 7, Owner = ow7, BrandName = "Ford", ModelName = "Focus", ColorName = "серебристый", StatusName = "запрещён", RegisteredAt = new DateTime(2024, 2, 1) };
            Cars.AddRange(new[] { c1, c2, c3, c4, c5, c6, c7 });

            var today = DateTime.Today;
            var sh1 = new Shift { ShiftId = 13, GuardId = 1, Guard = g1, ShiftDate = today.AddDays(-1), ShiftNum = 2, ActualStart = today.AddHours(-4), ActualEnd = today.AddHours(8), StatusName = "закрыта" };
            var sh2 = new Shift { ShiftId = 14, GuardId = 1, Guard = g1, ShiftDate = today, ShiftNum = 1, ActualStart = today.AddHours(8), StatusName = "открыта" };
            var sh3 = new Shift { ShiftId = 15, GuardId = 2, Guard = g2, ShiftDate = today, ShiftNum = 2, StatusName = "запланирована" };
            Shifts.AddRange(new[] { sh1, sh2, sh3 });

            var now = DateTime.Now;
            JournalRecords.AddRange(new[]
            {
                new JournalRecord { RecordId = 22, CarId = 1, Car = c1, EntryShiftId = 13, EntryShift = sh1, ExitShiftId = 13, ExitShift = sh1, EntryTime = now.AddMinutes(-890), ExitTime = now.AddMinutes(-80), Status = "закрыта" },
                new JournalRecord { RecordId = 23, CarId = 6, Car = c6, EntryShiftId = 14, EntryShift = sh2, EntryTime = now.AddMinutes(-225), Status = "открыта" },
                new JournalRecord { RecordId = 24, CarId = 5, Car = c5, EntryShiftId = 14, EntryShift = sh2, EntryTime = now.AddMinutes(-200), Status = "открыта" },
                new JournalRecord { RecordId = 25, CarId = 4, Car = c4, EntryShiftId = 14, EntryShift = sh2, EntryTime = now.AddMinutes(-175), Status = "открыта" },
                new JournalRecord { RecordId = 26, CarId = 3, Car = c3, EntryShiftId = 14, EntryShift = sh2, EntryTime = now.AddMinutes(-150), Status = "открыта" },
                new JournalRecord { RecordId = 27, CarId = 2, Car = c2, EntryShiftId = 14, EntryShift = sh2, ExitShiftId = 14, ExitShift = sh2, EntryTime = now.AddMinutes(-135), ExitTime = now.AddMinutes(-10), Status = "закрыта" },
                new JournalRecord { RecordId = 28, CarId = 1, Car = c1, EntryShiftId = 14, EntryShift = sh2, EntryTime = now.AddMinutes(-45), Status = "открыта" }
            });

            AuditLog.AddRange(new[]
            {
                new AuditLogEntry { LogId = 1, UserName = "Петросян Павел Юрьевич", EntityName = "owners", ActionText = "Сохранён владелец Петросян П. Ю., бокс № 41", OccurredAt = now.AddHours(-3) },
                new AuditLogEntry { LogId = 2, UserName = "Петросян Павел Юрьевич", EntityName = "cars", ActionText = "Сохранён автомобиль А814КВ193 (статус «допущен»)", OccurredAt = now.AddHours(-2) },
                new AuditLogEntry { LogId = 3, UserName = "Соколов Виктор Иванович", EntityName = "shifts", ActionText = "Открыта дежурная смена № 14", OccurredAt = now.AddHours(-1) }
            });
        }
    }
}
