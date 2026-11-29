﻿using System;

namespace VLXD_PRO.Security
{
    /// <summary>
    /// Chuẩn hóa băm và xác thực mật khẩu sử dụng thuật toán Bcrypt (tích hợp Salt ngẫu nhiên 128-bit và Work Factor = 11).
    /// Đảm bảo an toàn chống tấn công Rainbow Table và Brute-force (thay thế hoàn toàn chuẩn băm cũ không có salt).
    /// </summary>
    public static class PasswordHasher
    {
        public const int DefaultWorkFactor = 11;

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return string.Empty;
            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: DefaultWorkFactor);
        }

        public static bool VerifyPassword(string inputPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(inputPassword) || string.IsNullOrEmpty(storedHash))
                return false;

            string trimmedHash = storedHash.Trim();
            if (!IsBcryptHash(trimmedHash))
                return false;

            try
            {
                return BCrypt.Net.BCrypt.Verify(inputPassword, trimmedHash);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsBcryptHash(string hash)
        {
            if (string.IsNullOrWhiteSpace(hash)) return false;
            return hash.StartsWith("$2a$", StringComparison.Ordinal)
                || hash.StartsWith("$2b$", StringComparison.Ordinal)
                || hash.StartsWith("$2y$", StringComparison.Ordinal);
        }

        public static bool NeedsRehash(string storedHash)
        {
            if (!IsBcryptHash(storedHash)) return true;
            try
            {
                return BCrypt.Net.BCrypt.PasswordNeedsRehash(storedHash.Trim(), DefaultWorkFactor);
            }
            catch
            {
                return true;
            }
        }
    }
}
