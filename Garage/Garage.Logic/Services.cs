using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Garage.Data;

namespace Garage.Logic
{
    public class PassageResult
    {
        public bool Allowed { get; set; }
        public string Title { get; set; }
        public string Details { get; set; }
    }

    public class CheckpointService
    {
        public PassageResult RegisterEntry(string rawPlate)
        {
            var plate = Calculator.NormalizePlate(rawPlate);
            if (string.IsNullOrEmpty(plate))
                throw new BusinessException("Введите государственный регистрационный знак автомобиля.");

            var openShift = GarageDbContext.Shifts.FirstOrDefault(s => s.StatusName == "открыта");
            if (openShift == null)
                throw new BusinessException("Правило 2: на шлагбауме не открыта дежурная смена! Откройте смену в разделе «Сторожа и смены».");

            var car = GarageDbContext.Cars.FirstOrDefault(c => c.PlateNumber == plate);
            if (car == null)
            {
                return new PassageResult
                {
                    Allowed = false,
                    Title = "ПРОЕЗД ЗАПРЕЩЁН (ОТКАЗ — ПРАВИЛО 1)",
                    Details = "Госномер: " + plate + "\r\nПричина отказа: автомобиль отсутствует в списке ГСК.\r\nДействие: шлагбаум заблокирован."
                };
            }

            if (car.Owner == null || !car.Owner.IsActive || car.StatusName != "допущен")
            {
                return new PassageResult
                {
                    Allowed = false,
                    Title = "ПРОЕЗД ЗАПРЕЩЁН (ОТКАЗ — ПРАВИЛО 1)",
                    Details = string.Format("Госномер: {0} ({1} {2}, {3})\r\nАрендатор: {4} (бокс № {5})\r\nПричина отказа: допуск автомобиля имеет статус «{6}».\r\nДействие: шлагбаум заблокирован.",
                        car.PlateNumber, car.BrandName, car.ModelName, car.ColorName, car.Owner != null ? car.Owner.FullName : "—", car.BoxNumber, car.StatusName)
                };
            }

            var existingOpen = GarageDbContext.JournalRecords.FirstOrDefault(r => r.CarId == car.CarId && r.Status == "открыта");
            if (existingOpen != null)
            {
                return new PassageResult
                {
                    Allowed = false,
                    Title = "ПРОЕЗД ЗАПРЕЩЁН (ОТКАЗ — ПРАВИЛО 3)",
                    Details = string.Format("Госномер: {0} ({1} {2})\r\nАрендатор: {3} (бокс № {4})\r\nПричина отказа: автомобиль уже числится на территории гаража с {5:dd.MM.yyyy HH:mm} (незакрытый въезд).",
                        car.PlateNumber, car.BrandName, car.ModelName, car.Owner.FullName, car.BoxNumber, existingOpen.EntryTime)
                };
            }

            var now = DateTime.Now;
            var rec = new JournalRecord
            {
                RecordId = GarageDbContext.JournalRecords.Max(r => r.RecordId) + 1,
                CarId = car.CarId,
                Car = car,
                EntryShiftId = openShift.ShiftId,
                EntryShift = openShift,
                EntryTime = now,
                Status = "открыта"
            };
            GarageDbContext.JournalRecords.Add(rec);
            AppSession.AddAudit("journal_records", "Зарегистрирован въезд ТС " + car.PlateNumber + " (запись № " + rec.RecordId + ")");

            return new PassageResult
            {
                Allowed = true,
                Title = "ПРОЕЗД РАЗРЕШЁН (ВЪЕЗД)",
                Details = string.Format("Госномер ТС: {0}\r\nАвтомобиль: {1} {2} ({3})\r\nАрендатор: {4}\r\nГаражный бокс: № {5} (сектор {6})\r\nВремя въезда: {7:dd.MM.yyyy HH:mm:ss} (запись № {8})",
                    car.PlateNumber, car.BrandName, car.ModelName, car.ColorName, car.Owner.FullName, car.BoxNumber, car.Sector, now, rec.RecordId)
            };
        }

        public PassageResult RegisterExit(string rawPlate)
        {
            var plate = Calculator.NormalizePlate(rawPlate);
            if (string.IsNullOrEmpty(plate))
                throw new BusinessException("Введите госномер выезжающего автомобиля.");

            var openShift = GarageDbContext.Shifts.FirstOrDefault(s => s.StatusName == "открыта");
            if (openShift == null)
                throw new BusinessException("На шлагбауме не открыта дежурная смена (правило 2).");

            var rec = GarageDbContext.JournalRecords.FirstOrDefault(r => r.Car.PlateNumber == plate && r.Status == "открыта");
            if (rec == null)
            {
                return new PassageResult
                {
                    Allowed = false,
                    Title = "ОШИБКА РЕГИСТРАЦИИ ВЫЕЗДА",
                    Details = "Автомобиль " + plate + " не числится на территории гаражного комплекса (нет открытой записи о въезде)."
                };
            }

            rec.ExitTime = DateTime.Now;
            rec.ExitShiftId = openShift.ShiftId;
            rec.ExitShift = openShift;
            rec.Status = "закрыта";
            int dt = Calculator.DurationMinutes(rec.EntryTime, rec.ExitTime);
            AppSession.AddAudit("journal_records", "Зарегистрирован выезд ТС " + plate + ", стоянка Δt = " + dt + " мин");

            return new PassageResult
            {
                Allowed = true,
                Title = "ВЫЕЗД РАЗРЕШЁН (ЗАПИСЬ ЗАКРЫТА)",
                Details = string.Format("Госномер ТС: {0} ({1} {2})\r\nАрендатор: {3} (бокс № {4})\r\nВремя въезда: {5:dd.MM.yyyy HH:mm}\r\nВремя выезда: {6:dd.MM.yyyy HH:mm}\r\nДлительность стоянки по формуле (1): Δt = {7} мин",
                    rec.Car.PlateNumber, rec.Car.BrandName, rec.Car.ModelName, rec.Car.Owner.FullName, rec.Car.BoxNumber, rec.EntryTime, rec.ExitTime, dt)
            };
        }
    }
}
