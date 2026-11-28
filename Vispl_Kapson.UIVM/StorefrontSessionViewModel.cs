using Vispl_Kapson.Contracts.Storefront;

namespace Vispl_Kapson.UIVM;

/// <summary>
/// Circuit-scoped ViewModel (aligned with Vispl.HRManagement.UIVM) preserving selected store
/// and shopping bag across all storefront pages.
/// </summary>
public sealed class StorefrontSessionViewModel
{
    private readonly List<ShoppingBagItemDto> bag = [];

    public StoreLocationDto? SelectedStore { get; private set; }
    public IReadOnlyList<ShoppingBagItemDto> BagItems => bag;
    public int BagCount => bag.Sum(x => x.Quantity);
    public decimal BagSubtotal => bag.Sum(x => x.UnitPrice * x.Quantity);

    public event Action? Changed;

    public void SetSelectedStore(StoreLocationDto? store)
    {
        SelectedStore = store;
        Notify();
    }

    public void AddToBag(CatalogProductDto product, string selectedSize, int quantity = 1)
    {
        if (quantity <= 0) return;
        var size = string.IsNullOrWhiteSpace(selectedSize) ? "M" : selectedSize.Trim();
        var existing = bag.FirstOrDefault(i =>
            string.Equals(i.SkuCode, product.SkuCode, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(i.SelectedSize, size, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            existing.Quantity += quantity;
        }
        else
        {
            bag.Add(new ShoppingBagItemDto
            {
                SkuCode = product.SkuCode,
                ProductName = product.ProductName,
                BrandName = product.BrandName,
                BrandSlug = product.BrandSlug,
                ImageUrl = product.ImageUrl,
                ColourName = product.ColourName,
                SelectedSize = size,
                UnitPrice = product.SellingPrice,
                Mrp = product.Mrp,
                Quantity = quantity
            });
        }
        Notify();
    }

    public void UpdateQuantity(string skuCode, string selectedSize, int delta)
    {
        var item = bag.FirstOrDefault(i =>
            string.Equals(i.SkuCode, skuCode, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(i.SelectedSize, selectedSize, StringComparison.OrdinalIgnoreCase));
        if (item is null) return;

        item.Quantity += delta;
        if (item.Quantity <= 0) bag.Remove(item);
        Notify();
    }

    public void RemoveFromBag(string skuCode, string selectedSize)
    {
        bag.RemoveAll(i =>
            string.Equals(i.SkuCode, skuCode, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(i.SelectedSize, selectedSize, StringComparison.OrdinalIgnoreCase));
        Notify();
    }

    public void ClearBag()
    {
        bag.Clear();
        Notify();
    }

    private void Notify() => Changed?.Invoke();
}
