using System.Linq;

namespace ShoeStore
{
    public partial class Orders
    {
        public string ArticlesSummary => string.Join(", ", OrderItems.Select(oi => $"{oi.Products.Article}, {oi.Quantity}"));
    }
}
