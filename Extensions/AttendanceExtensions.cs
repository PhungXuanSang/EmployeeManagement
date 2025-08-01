using MyWeb.Models;
using System;
using System.Linq;
using System.Collections.Generic;

namespace MyWeb.Extensions
{
    public static class AttendanceExtensions
    {
        // Kiểm tra trạng thái an toàn
        public static bool IsPresent(this Attendance attendance)
        {
            return attendance != null && attendance.Status == AttendanceStatus.Present;
        }

        // Kiểm tra đi trễ an toàn
        public static bool IsLate(this Attendance attendance)
        {
            return attendance != null && attendance.Status == AttendanceStatus.Late;
        }

        // Lấy giờ vào an toàn
        public static TimeSpan? CheckIn(this Attendance attendance)
        {
            if (attendance?.CheckInTime == null)
                return null;

            return new TimeSpan(
                attendance.CheckInTime.Value.Hour, 
                attendance.CheckInTime.Value.Minute, 
                0
            );
        }

        // Lấy giờ ra an toàn
        public static TimeSpan? CheckOut(this Attendance attendance)
        {
            if (attendance?.CheckOutTime == null)
                return null;

            return new TimeSpan(
                attendance.CheckOutTime.Value.Hour, 
                attendance.CheckOutTime.Value.Minute, 
                0
            );
        }

        // Nhóm theo ngày với kiểu rõ ràng
        public static IEnumerable<IGrouping<DateTime, Attendance>> GroupByDate(
            this IEnumerable<Attendance> attendances)
        {
            return attendances.GroupBy(a => a.Date.Date);
        }

        // Kiểm tra điều kiện an toàn
        public static bool CheckCondition(this Attendance attendance, Func<Attendance, bool> condition)
        {
            return attendance != null && condition(attendance);
        }

        // Lấy giá trị với giá trị mặc định
        public static T GetValueOrDefault<T>(
            this Attendance attendance, 
            Func<Attendance, T> selector, 
            T defaultValue = default)
        {
            return attendance != null ? selector(attendance) : defaultValue;
        }
    }
}