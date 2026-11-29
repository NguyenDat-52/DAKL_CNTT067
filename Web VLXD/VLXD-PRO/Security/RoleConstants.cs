using System;
using System.Linq;

namespace VLXD_PRO.Security
{
    public static class RoleConstants
    {
        public const string Admin = "ADMIN";
        public const string Sales = "SALES";
        public const string Shipper = "SHIPPER";
        public const string Customer = "CUSTOMER";

        public static bool IsAdmin(string role)
        {
            if (string.IsNullOrEmpty(role)) return false;
            role = role.Trim().ToUpperInvariant();
            return role == "ADMIN" || role == "QUANLY";
        }

        public static bool IsSales(string role)
        {
            if (string.IsNullOrEmpty(role)) return false;
            role = role.Trim().ToUpperInvariant();
            return role == "SALES" || role == "EMPLOYEE" || role == "NHANVIENBANHANG" || role == "BANHANG";
        }

        public static bool IsShipper(string role)
        {
            if (string.IsNullOrEmpty(role)) return false;
            role = role.Trim().ToUpperInvariant();
            return role == "SHIPPER" || role == "GIAOHANG" || role == "NHANVIENGIAOHANG";
        }

        public static bool MatchesRole(string userRole, string targetRole)
        {
            if (string.IsNullOrEmpty(userRole)) return false;
            if (string.IsNullOrEmpty(targetRole)) return true;

            if (targetRole.Contains(","))
            {
                var parts = targetRole.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                return parts.Any(p => MatchesRole(userRole, p.Trim()));
            }

            userRole = userRole.Trim().ToUpperInvariant();
            targetRole = targetRole.Trim().ToUpperInvariant();

            if (userRole == targetRole) return true;

            if (targetRole == "ADMIN") return IsAdmin(userRole);
            if (targetRole == "SALES" || targetRole == "EMPLOYEE" || targetRole == "NHANVIENBANHANG") return IsSales(userRole);
            if (targetRole == "SHIPPER" || targetRole == "GIAOHANG" || targetRole == "NHANVIENGIAOHANG") return IsShipper(userRole);
            if (targetRole == "CUSTOMER") return userRole == "CUSTOMER";

            return false;
        }

        public static string GetRoleDisplayName(string role)
        {
            if (IsAdmin(role)) return "\u0051\u0075\u1ea3\u006e\u0020\u0054\u0072\u1ecb\u0020\u0056\u0069\u00ea\u006e\u0020\u0028\u0041\u0064\u006d\u0069\u006e\u0029"; // Quản Trị Viên (Admin)
            if (IsSales(role)) return "\u004e\u0068\u00e2\u006e\u0020\u0056\u0069\u00ea\u006e\u0020\u0042\u00e1\u006e\u0020\u0048\u00e0\u006e\u0067\u0020\u0028\u0053\u0061\u006c\u0065\u0073\u0029"; // Nhân Viên Bán Hàng (Sales)
            if (IsShipper(role)) return "\u004e\u0068\u00e2\u006e\u0020\u0056\u0069\u00ea\u006e\u0020\u0047\u0069\u0061\u006f\u0020\u0048\u00e0\u006e\u0067\u0020\u0028\u0053\u0068\u0069\u0070\u0070\u0065\u0072\u0029"; // Nhân Viên Giao Hàng (Shipper)
            return "\u004b\u0068\u00e1\u0063\u0068\u0020\u0048\u00e0\u006e\u0067"; // Khách Hàng
        }

        public static string GetRoleBadgeName(string role)
        {
            if (IsAdmin(role)) return "Admin";
            if (IsShipper(role)) return "Shipper";
            if (IsSales(role)) return "\u004e\u0068\u00e2\u006e\u0020\u0056\u0069\u00ea\u006e"; // Nhân Viên
            return "";
        }
    }
}
