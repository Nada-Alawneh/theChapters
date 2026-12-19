using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Nop.Core;
using Nop.Core.Http;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Data;
using Nop.Data.Extensions;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Web.Models.Customer;

namespace Nop.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ChapterAdoptionController(IWorkContext workContext, ICustomerService customerService,
    IGenericAttributeService attributes, IRepository<GenericAttribute> pledgeAttributes, IMemoryCache cache) : BasePublicController
{
    private static bool Arabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    [HttpGet("/customer/adoptions", Name = "ChapterCustomerAdoptions")]
    public async Task<IActionResult> CustomerRequests()
    {
        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return RedirectToRoute(NopRouteNames.General.LOGIN,
                new { returnUrl = Url.RouteUrl("ChapterCustomerAdoptions") });

        var values = await pledgeAttributes.Table
            .Where(attribute => attribute.EntityId == customer.Id && attribute.KeyGroup == nameof(Customer) &&
                attribute.StoreId == 0 && attribute.Key.StartsWith(ChapterAdoption.PledgeKeyPrefix))
            .Select(attribute => attribute.Value).ToListAsync();

        var requests = from value in values
                       let pledge = JsonSerializer.Deserialize<AdoptionPledge>(value)
                       where pledge is not null
                       join cat in ChapterAdoption.Cats on pledge.CatId equals cat.Id
                       orderby pledge.SignedAtUtc descending
                       select new CustomerAdoptionRequest(cat, pledge);
        return View(requests.ToList());
    }

    [HttpGet("/adopt", Name = "ChapterAdoption")]
    public async Task<IActionResult> Index(string cat = null)
    {
        ViewBag.AdoptedCats = await GetAdoptedCatsAsync();
        if (string.IsNullOrEmpty(cat))
            return View(new ChapterAdoptionPage(ChapterAdoption.Cats));

        var selected = ChapterAdoption.Cats.SingleOrDefault(item => item.Id == cat);
        if (selected is null)
            return NotFound();

        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return RequireLogin(selected.Id);

        return View(await PreparePageAsync(customer, selected));
    }

    [HttpPost("/adopt/meet", Name = "ChapterAdoptionMeet")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Meet(string catId)
    {
        var selected = ChapterAdoption.Cats.SingleOrDefault(item => item.Id == catId);
        if (selected is null)
            return NotFound();

        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return Unauthorized();

        if ((await GetAdoptedCatsAsync()).Contains(selected.Id))
            return Conflict();

        var key = MeetKey(customer.Id, selected.Id);
        var purred = cache.TryGetValue<bool>(key, out _);
        cache.Set(key, purred, TimeSpan.FromMinutes(30));
        return Json(new { purred });
    }

    [HttpPost("/adopt", Name = "ChapterAdoptionSign")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16_384)]
    public async Task<IActionResult> Sign(AdoptionPledgeForm form, CancellationToken cancellationToken)
    {
        var selected = ChapterAdoption.Cats.SingleOrDefault(item => item.Id == form.CatId);
        if (selected is null)
            return NotFound();

        var customer = await workContext.GetCurrentCustomerAsync();
        if (!await customerService.IsRegisteredAsync(customer))
            return RequireLogin(selected.Id);

        var oath = form.Oath?.Trim() ?? "";
        var address = (await customerService.GetAddressesByCustomerIdAsync(customer.Id))
            .FirstOrDefault(candidate => candidate.Id == form.AddressId && IsDeliveryAddress(candidate));
        if (!ModelState.IsValid || !HasPurred(customer.Id, selected.Id) || address is null ||
            !ChapterAdoption.MatchesOath(oath, Arabic))
        {
            ViewBag.AdoptedCats = await GetAdoptedCatsAsync();
            var error = Arabic
                ? "كمّلي اللقاء، واختاري عنوان توصيل محفوظ، واكتبي جملة التعهّد الظاهرة."
                : "Finish the introduction, select a saved delivery address and type the pledge as shown.";
            return View("Index", await PreparePageAsync(customer, selected, error, form.AddressId, oath));
        }

        var key = ChapterAdoption.PledgeKey(selected.Id);
        await ChapterAdoption.SaveGate.WaitAsync(cancellationToken);
        try
        {
            if (string.IsNullOrEmpty(await attributes.GetAttributeAsync<string>(customer, key)) &&
                !(await GetAdoptedCatsAsync()).Contains(selected.Id))
            {
                var delivery = new AdoptionDelivery(address.City, FormatStreet(address), address.PhoneNumber);
                var signature = $"{address.FirstName} {address.LastName}".Trim();
                var pledge = new AdoptionPledge(selected.Id, signature, DateTimeOffset.UtcNow, ChapterAdoption.PledgeVersion,
                    Language: Arabic ? "ar" : "en", Delivery: delivery, Oath: oath);
                await attributes.SaveAttributeAsync(customer, key, JsonSerializer.Serialize(pledge));
                cache.Remove(MeetKey(customer.Id, selected.Id));
            }
        }
        finally
        {
            ChapterAdoption.SaveGate.Release();
        }

        return LocalRedirect(Url.RouteUrl("ChapterAdoption", new { cat = selected.Id }) + "#care-pledge");
    }

    private async Task<ChapterAdoptionPage> PreparePageAsync(Customer customer, AdoptableCat cat,
        string error = null, int addressId = 0, string oath = null)
    {
        var value = await attributes.GetAttributeAsync<string>(customer, ChapterAdoption.PledgeKey(cat.Id));
        var pledge = string.IsNullOrEmpty(value) ? null : JsonSerializer.Deserialize<AdoptionPledge>(value);
        var addresses = (await customerService.GetAddressesByCustomerIdAsync(customer.Id))
            .Where(IsDeliveryAddress)
            .Select(address => new AdoptionAddress(address.Id, $"{address.City} · {FormatStreet(address)}"))
            .ToArray();
        var met = cache.TryGetValue<bool>(MeetKey(customer.Id, cat.Id), out var purred);
        return new ChapterAdoptionPage(ChapterAdoption.Cats, cat, pledge, error, purred,
            addresses, addressId != 0 ? addressId : customer.ShippingAddressId.GetValueOrDefault(), oath, met);
    }

    private static string FormatStreet(Address address) =>
        string.Join(", ", new[] { address.Address1, address.Address2, address.ZipPostalCode }.Where(value => !string.IsNullOrWhiteSpace(value)));

    private static bool IsDeliveryAddress(Address address) =>
        !string.IsNullOrWhiteSpace(address.City) && !string.IsNullOrWhiteSpace(address.Address1) &&
        !string.IsNullOrWhiteSpace(address.PhoneNumber);

    private static string MeetKey(int customerId, string catId) => $"ChaptersAdoptionMeet:{customerId}:{catId}";

    private bool HasPurred(int customerId, string catId) =>
        cache.TryGetValue<bool>(MeetKey(customerId, catId), out var purred) && purred;

    private async Task<HashSet<string>> GetAdoptedCatsAsync()
    {
        var values = await pledgeAttributes.Table
            .Where(attribute => attribute.KeyGroup == nameof(Customer) && attribute.StoreId == 0 &&
                attribute.Key.StartsWith(ChapterAdoption.PledgeKeyPrefix))
            .Select(attribute => attribute.Value).ToListAsync();
        return values.Select(value => JsonSerializer.Deserialize<AdoptionPledge>(value))
            .Where(pledge => pledge?.Status is AdoptionStatus.Approved or AdoptionStatus.Shipped)
            .Select(pledge => pledge.CatId).ToHashSet();
    }

    private IActionResult RequireLogin(string catId)
    {
        var returnUrl = Url.RouteUrl("ChapterAdoption", new { cat = catId }) + "#care-pledge";
        return RedirectToRoute(NopRouteNames.General.LOGIN, new { returnUrl });
    }
}
