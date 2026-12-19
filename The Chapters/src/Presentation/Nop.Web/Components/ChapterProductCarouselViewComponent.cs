using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Catalog;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;

namespace Nop.Web.Components;

public sealed class ChapterProductCarouselViewComponent(
    IStoreContext storeContext,
    IProductService productService,
    IProductModelFactory productModelFactory) : NopViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var store = await storeContext.GetCurrentStoreAsync();
        var products = (await productService.SearchProductsAsync(storeId: store.Id, visibleIndividuallyOnly: true))
            .Where(product => !product.DisableBuyButton)
            .ToArray();

        if (products.Length == 0)
            return Content(string.Empty);

        Random.Shared.Shuffle(products);
        var cards = await productModelFactory.PrepareProductOverviewModelsAsync(products.Take(10), productThumbPictureSize: 360);

        return await ViewAsync("~/Themes/TheChapters/Views/Home/_ProductCarousel.cshtml", cards.ToList());
    }
}
