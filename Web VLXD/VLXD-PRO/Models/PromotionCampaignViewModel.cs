using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class PromotionCampaignDashboardViewModel
    {
        public List<ChienDichKhuyenMai> Campaigns { get; set; } = new List<ChienDichKhuyenMai>();
        public List<KhuyenMai> StandalonePromotions { get; set; } = new List<KhuyenMai>();
        public int TotalCampaigns { get; set; }
        public int ActiveCampaigns { get; set; }
        public int ExpiredOrDisabledCampaigns { get; set; }
        public int TotalRules { get; set; }
        public int ActiveRules { get; set; }
        public int AutoDeactivatedCount { get; set; }
        public string CurrentSearch { get; set; }
        public string CurrentStatus { get; set; }
        public int? SelectedCampaignId { get; set; }
    }
}
