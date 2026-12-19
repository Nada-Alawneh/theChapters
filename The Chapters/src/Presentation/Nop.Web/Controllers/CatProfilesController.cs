using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Http;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Web.Models.Customer;
using SkiaSharp;

namespace Nop.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CatProfilesController(
    IWorkContext workContext,
    ICustomerService customerService,
    IGenericAttributeService attributes) : BasePublicController
{
    private const string ProfileKey = "TheChapters.CatProfile";
    private const int MaxPhotoBytes = 4 * 1024 * 1024;

    [HttpGet("/customer/cat", Name = "ChapterCatProfile")]
    public async Task<IActionResult> Index(bool edit = false)
    {
        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return RedirectToRoute(NopRouteNames.General.LOGIN, new { returnUrl = Url.RouteUrl("ChapterCatProfile") });

        var cat = await GetCatAsync(customer);
        var form = cat is null ? new CatProfileForm() : edit
            ? new CatProfileForm { Name = cat.Name, AgeMonths = cat.AgeMonths, Favorite = cat.Favorite }
            : null;
        return View(new CatProfilePage(cat, form));
    }

    [HttpPost("/customer/cat", Name = "ChapterCatProfileSave")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPhotoBytes + 65_536)]
    public async Task<IActionResult> Save(CatProfileForm form)
    {
        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return RedirectToRoute(NopRouteNames.General.LOGIN, new { returnUrl = Url.RouteUrl("ChapterCatProfile") });

        var current = await GetCatAsync(customer);
        var name = form.Name?.Trim() ?? string.Empty;
        var favorite = form.Favorite?.Trim() ?? string.Empty;
        var arabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        if (!ModelState.IsValid || name.Length is < 1 or > 60 ||
            form.AgeMonths is null or < 0 or > 360 || favorite.Length > 100)
            return View("Index", new CatProfilePage(current, form, arabic
                ? "اكتبي اسم البسّة وعمرها بالأشهر. خانة الشي المفضل بتقبل لحد ١٠٠ حرف."
                : "Enter a name and an age from 0 to 360 months. Favorites can be up to 100 characters."));

        var photo = current?.Photo;
        if (form.Photo is { Length: > 0 })
        {
            photo = ReadPhoto(form.Photo);
            if (photo is null)
                return View("Index", new CatProfilePage(current, form, arabic
                    ? "اختاري صورة JPG أو PNG بحجم لحد ٤ ميغابايت."
                    : "Choose a JPG or PNG image up to 4 MB."));
        }

        var cat = new CatProfile(name, form.AgeMonths.Value, favorite, photo);
        await attributes.SaveAttributeAsync(customer, ProfileKey, JsonSerializer.Serialize(cat));
        return RedirectToRoute("ChapterCatProfile");
    }

    private async Task<CatProfile> GetCatAsync(Customer customer)
    {
        var value = await attributes.GetAttributeAsync<string>(customer, ProfileKey);
        return string.IsNullOrEmpty(value) ? null : JsonSerializer.Deserialize<CatProfile>(value);
    }

    private static string ReadPhoto(IFormFile file)
    {
        if (file.Length > MaxPhotoBytes)
            return null;

        using var stream = file.OpenReadStream();
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png) ||
            codec.Info.Width is < 1 or > 5000 || codec.Info.Height is < 1 or > 5000)
            return null;

        using var bitmap = SKBitmap.Decode(codec);
        var scale = 640d / Math.Max(codec.Info.Width, codec.Info.Height);
        if (bitmap is null)
            return null;

        using var resized = scale < 1
            ? bitmap.Resize(new SKImageInfo(Math.Max(1, (int)(bitmap.Width * scale)), Math.Max(1, (int)(bitmap.Height * scale))),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
            : null;
        using var encoded = (resized ?? bitmap).Encode(SKEncodedImageFormat.Jpeg, 85);
        return encoded is null ? null : Convert.ToBase64String(encoded.ToArray());
    }
}
