using System.Collections.Generic;

namespace VLXD_PRO.Models
{
    public class ProductListViewModel
    {
        public List<ProductItemViewModel> Products { get; set; } = new List<ProductItemViewModel>();
        public List<DanhMuc> Categories { get; set; } = new List<DanhMuc>();

        public int? CategoryId { get; set; }
        public string SelectedCategoryName { get; set; }
        public string Search { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool InStock { get; set; }
        public bool OnSale { get; set; }
        public string Sort { get; set; } = "moi-nhat";

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalProducts { get; set; } = 0;
        public int PageSize { get; set; } = 12;
    }
}
