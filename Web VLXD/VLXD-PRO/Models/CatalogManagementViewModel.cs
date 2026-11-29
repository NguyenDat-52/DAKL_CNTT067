using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class CatalogManagementViewModel
    {
        public string ActiveTab { get; set; } = "categories";
        public string Search { get; set; }
        public int? FilterCategoryId { get; set; }

        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();
        public List<QuyCachKyThuat> Specs { get; set; } = new List<QuyCachKyThuat>();
        public List<DonViTinh> Units { get; set; } = new List<DonViTinh>();

        public Dictionary<int, int> CategoryProductCounts { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, int> SpecProductCounts { get; set; } = new Dictionary<int, int>();
        public Dictionary<string, int> UnitProductCounts { get; set; } = new Dictionary<string, int>();
    }

    public class CatalogOptionDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int UsageCount { get; set; }
    }

    public class RetailConversionInputItem
    {
        public string TenDonViQuyDoi { get; set; }
        public decimal HeSoQuyDoi { get; set; }
        public decimal GiaBanQuyDoi { get; set; }
        public string GhiChu { get; set; }
    }
}
