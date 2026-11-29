using System;
using System.Collections.Generic;
using System.Web;
using VLXD_PRO.Models;

namespace VLXD_PRO.Security
{
    [Serializable]
    public class TabUserSession
    {
        public string TabId { get; set; }
        public TaiKhoan TaiKhoan { get; set; }
        public KhachHang KhachHang { get; set; }
        public NhanVien NhanVien { get; set; }
        public DateTime LastActive { get; set; } = DateTime.Now;
    }

    public static class TabSessionManager
    {
        private const string TAB_DICT_KEY = "VLXD_TAB_SESSIONS";
        public const string TAB_ID_HEADER = "X-Tab-Id";
        public const string TAB_ID_COOKIE = "VLXD_TAB_ID";

        public static string ResolveTabId(HttpContextBase context)
        {
            if (context?.Request == null) return null;

            // 1. Check Header (AJAX/Fetch)
            try
            {
                string headerVal = context.Request.Headers[TAB_ID_HEADER];
                if (!string.IsNullOrEmpty(headerVal)) return headerVal;
            }
            catch { }

            // 2. Check QueryString
            try
            {
                string queryVal = context.Request.QueryString["tabId"];
                if (!string.IsNullOrEmpty(queryVal)) return queryVal;
            }
            catch { }

            // 3. Check Form
            try
            {
                string formVal = context.Request.Unvalidated?.Form?["tabId"] ?? context.Request.Form?["tabId"];
                if (!string.IsNullOrEmpty(formVal)) return formVal;
            }
            catch { }

            // 4. Check Cookie (Active focused tab in browser)
            try
            {
                var cookie = context.Request.Cookies[TAB_ID_COOKIE];
                if (cookie != null && !string.IsNullOrEmpty(cookie.Value))
                {
                    return cookie.Value;
                }
            }
            catch { }

            return null;
        }

        public static Dictionary<string, TabUserSession> GetTabDictionary(HttpSessionStateBase session)
        {
            if (session == null) return new Dictionary<string, TabUserSession>();
            var dict = session[TAB_DICT_KEY] as Dictionary<string, TabUserSession>;
            if (dict == null)
            {
                dict = new Dictionary<string, TabUserSession>();
                session[TAB_DICT_KEY] = dict;
            }
            return dict;
        }

        public static TabUserSession GetCurrentTabSession(HttpContextBase context)
        {
            if (context?.Session == null) return null;
            string tabId = ResolveTabId(context);
            if (string.IsNullOrEmpty(tabId)) return null;

            var dict = GetTabDictionary(context.Session);
            if (dict.ContainsKey(tabId))
            {
                var tabUser = dict[tabId];
                tabUser.LastActive = DateTime.Now;
                return tabUser;
            }
            return null;
        }

        public static TaiKhoan GetCurrentTaiKhoan(HttpContextBase context)
        {
            var tabSession = GetCurrentTabSession(context);
            if (tabSession?.TaiKhoan != null)
            {
                return tabSession.TaiKhoan;
            }
            return context?.Session?["TaiKhoan"] as TaiKhoan;
        }

        public static KhachHang GetCurrentKhachHang(HttpContextBase context)
        {
            var tabSession = GetCurrentTabSession(context);
            if (tabSession?.KhachHang != null)
            {
                return tabSession.KhachHang;
            }
            return context?.Session?["KhachHang"] as KhachHang;
        }

        public static NhanVien GetCurrentNhanVien(HttpContextBase context)
        {
            var tabSession = GetCurrentTabSession(context);
            if (tabSession?.NhanVien != null)
            {
                return tabSession.NhanVien;
            }
            return context?.Session?["NhanVien"] as NhanVien;
        }

        public static void SetTabUser(HttpContextBase context, string tabId, TaiKhoan tk, KhachHang kh, NhanVien nv)
        {
            if (context?.Session == null) return;
            if (string.IsNullOrEmpty(tabId))
            {
                tabId = ResolveTabId(context) ?? ("tab_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            }

            var dict = GetTabDictionary(context.Session);
            dict[tabId] = new TabUserSession
            {
                TabId = tabId,
                TaiKhoan = tk,
                KhachHang = kh,
                NhanVien = nv,
                LastActive = DateTime.Now
            };

            // Also synchronize current session slot for backward compatibility
            context.Session["TaiKhoan"] = tk;
            context.Session["KhachHang"] = kh;
            context.Session["NhanVien"] = nv;
            context.Session["CURRENT_TAB_ID"] = tabId;
        }

        public static void ClearTabUser(HttpContextBase context, string tabId)
        {
            if (context?.Session == null) return;
            if (string.IsNullOrEmpty(tabId))
            {
                tabId = ResolveTabId(context);
            }

            if (!string.IsNullOrEmpty(tabId))
            {
                var dict = GetTabDictionary(context.Session);
                if (dict.ContainsKey(tabId))
                {
                    dict.Remove(tabId);
                }
            }

            context.Session["TaiKhoan"] = null;
            context.Session["KhachHang"] = null;
            context.Session["NhanVien"] = null;
        }

        public static void SyncSessionForTab(HttpContextBase context)
        {
            if (context?.Session == null) return;
            string tabId = ResolveTabId(context);
            if (string.IsNullOrEmpty(tabId)) return;

            var dict = GetTabDictionary(context.Session);
            if (dict.ContainsKey(tabId))
            {
                var tabUser = dict[tabId];
                context.Session["TaiKhoan"] = tabUser.TaiKhoan;
                context.Session["KhachHang"] = tabUser.KhachHang;
                context.Session["NhanVien"] = tabUser.NhanVien;
                context.Session["CURRENT_TAB_ID"] = tabId;
            }
        }
    }
}
