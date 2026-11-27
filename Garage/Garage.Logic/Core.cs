using System;
using Garage.Data;

namespace Garage.Logic
{
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message) { }
    }

    public static class AppSession
    {
        public static AppUser CurrentUser { get; set; }
        public static string RoleName
        {
            get { return CurrentUser != null && CurrentUser.Role != null ? CurrentUser.Role.RoleName : ""; }
        }

        public static void AddAudit(string entity, string action)
        {
            GarageDbContext.AuditLog.Insert(0, new AuditLogEntry
            {
                LogId = GarageDbContext.AuditLog.Count + 1,
                UserName = CurrentUser != null ? CurrentUser.FullName : "Система",
                EntityName = entity,
                ActionText = action,
                OccurredAt = DateTime.Now
            });
        }
    }
}
