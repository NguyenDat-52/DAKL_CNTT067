using System;

namespace VLXD_PRO.Models
{
    public class TimeRangeResult
    {
        public string TimeFilter { get; set; }
        public string FilterLabel { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string FromDateInput { get; set; }
        public string ToDateInput { get; set; }
    }

    public static class TimeFilterHelper
    {
        /// <summary>
        /// Chuẩn hóa bộ lọc thời gian dùng chung cho Quản lý nhập hàng, Công nợ, Đơn hàng, Đổi trả:
        /// Hỗ trợ: all (Tất cả), today (Hôm nay), yesterday (Hôm qua), thisweek (Tuần này), thismonth (Tháng này), custom.
        /// </summary>
        public static TimeRangeResult Resolve(string timeFilter, DateTime? fromDate, DateTime? toDate, string defaultPreset = "all")
        {
            string normalized = (timeFilter ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(normalized))
            {
                normalized = (fromDate.HasValue || toDate.HasValue)
                    ? "custom"
                    : (defaultPreset ?? "all").ToLowerInvariant();
            }

            DateTime today = DateTime.Today;
            DateTime? start = null;
            DateTime? end = null;
            string label = "Tất cả thời gian";

            switch (normalized)
            {
                case "today":
                    start = today;
                    end = today.AddDays(1).AddMilliseconds(-10);
                    label = $"Hôm nay ({today:dd/MM/yyyy})";
                    break;

                case "yesterday":
                    DateTime yesterday = today.AddDays(-1);
                    start = yesterday;
                    end = today.AddMilliseconds(-10);
                    label = $"Hôm qua ({yesterday:dd/MM/yyyy})";
                    break;

                case "thisweek":
                case "week":
                    normalized = "thisweek";
                    int daysSinceMonday = ((int)today.DayOfWeek + 6) % 7;
                    DateTime monday = today.AddDays(-daysSinceMonday);
                    DateTime sunday = monday.AddDays(6);
                    start = monday;
                    end = sunday.AddDays(1).AddMilliseconds(-10);
                    label = $"Tuần này ({monday:dd/MM} - {sunday:dd/MM})";
                    break;

                case "thismonth":
                case "month":
                    normalized = "thismonth";
                    DateTime monthStart = new DateTime(today.Year, today.Month, 1);
                    DateTime monthEnd = monthStart.AddMonths(1).AddDays(-1);
                    start = monthStart;
                    end = monthEnd.AddDays(1).AddMilliseconds(-10);
                    label = $"Tháng này (T{today:MM/yyyy})";
                    break;

                case "custom":
                    if (fromDate.HasValue || toDate.HasValue)
                    {
                        start = fromDate?.Date;
                        end = toDate?.Date.AddDays(1).AddMilliseconds(-10);
                        string fText = start.HasValue ? start.Value.ToString("dd/MM/yyyy") : "...";
                        string tText = toDate.HasValue ? toDate.Value.ToString("dd/MM/yyyy") : "...";
                        label = $"Từ {fText} đến {tText}";
                    }
                    else
                    {
                        normalized = "all";
                    }
                    break;

                default:
                    normalized = "all";
                    start = null;
                    end = null;
                    label = "Tất cả thời gian";
                    break;
            }

            return new TimeRangeResult
            {
                TimeFilter = normalized,
                FilterLabel = label,
                FromDate = start,
                ToDate = end,
                FromDateInput = normalized == "custom"
                    ? (fromDate?.ToString("yyyy-MM-dd") ?? "")
                    : (start?.ToString("yyyy-MM-dd") ?? ""),
                ToDateInput = normalized == "custom"
                    ? (toDate?.ToString("yyyy-MM-dd") ?? "")
                    : (end.HasValue ? end.Value.Date.ToString("yyyy-MM-dd") : "")
            };
        }
    }
}
