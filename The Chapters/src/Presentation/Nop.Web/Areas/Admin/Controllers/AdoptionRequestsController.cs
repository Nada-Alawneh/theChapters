using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Data;
using Nop.Data.Extensions;
using Nop.Services.Common;
using Nop.Services.Security;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Models.Customer;

namespace Nop.Web.Areas.Admin.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdoptionRequestsController(IRepository<GenericAttribute> pledgeAttributes,
    IRepository<Customer> customers, IGenericAttributeService attributes, IWorkContext workContext) : BaseAdminController
{
    private const int PageSize = 25;

    private IQueryable<RequestRecord> Requests =>
        from attribute in pledgeAttributes.Table
        join customer in customers.Table on attribute.EntityId equals customer.Id
        where attribute.KeyGroup == nameof(Customer) && attribute.StoreId == 0 &&
              attribute.Key.StartsWith(ChapterAdoption.PledgeKeyPrefix) && !customer.Deleted
        select new RequestRecord { Attribute = attribute, Customer = customer };

    [HttpGet]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_VIEW)]
    public async Task<IActionResult> List(int page = 1)
    {
        var pageIndex = Math.Clamp(page, 1, int.MaxValue / PageSize) - 1;
        var rows = await Requests.OrderByDescending(record => record.Attribute.Id).ToPagedListAsync(pageIndex, PageSize);
        var requests = rows.Select(CreateModel).OfType<AdoptionRequestDetails>().ToList();
        return View(new AdoptionRequestList(requests, rows.PageIndex + 1, rows.TotalPages));
    }

    [HttpGet]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_VIEW)]
    public async Task<IActionResult> Details(int id)
    {
        var record = await Requests.FirstOrDefaultAsync(request => request.Attribute.Id == id);
        var model = record is null ? null : CreateModel(record);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_CREATE_EDIT_DELETE)]
    public async Task<IActionResult> Review(int id, AdoptionStatus decision, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || decision is not (AdoptionStatus.Approved or AdoptionStatus.Rejected))
            return BadRequest();

        await ChapterAdoption.SaveGate.WaitAsync(cancellationToken);
        try
        {
            var record = await Requests.FirstOrDefaultAsync(request => request.Attribute.Id == id);
            var model = record is null ? null : CreateModel(record);
            if (model is null)
                return NotFound();

            if (model.Pledge.Status == AdoptionStatus.Pending)
            {
                if (decision == AdoptionStatus.Approved)
                {
                    var existing = await Requests.Where(request => request.Attribute.Id != id &&
                        request.Attribute.Key == record.Attribute.Key).ToListAsync();
                    if (existing.Any(request => CreateModel(request)?.Pledge.Status is AdoptionStatus.Approved or AdoptionStatus.Shipped))
                    {
                        ViewBag.AdoptionError = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
                            ? "في طلب موافَق عليه لهالبسّة."
                            : "This cat already has an approved adoption request.";
                        return View(nameof(Details), model);
                    }
                }

                var reviewer = await workContext.GetCurrentCustomerAsync();
                var pledge = model.Pledge with
                {
                    Status = decision,
                    ReviewedAtUtc = DateTimeOffset.UtcNow,
                    ReviewedBy = reviewer.Id
                };
                record.Attribute.Value = JsonSerializer.Serialize(pledge);
                await attributes.UpdateAttributeAsync(record.Attribute);
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        finally
        {
            ChapterAdoption.SaveGate.Release();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_CREATE_EDIT_DELETE)]
    public async Task<IActionResult> Ship(int id, CancellationToken cancellationToken)
    {
        await ChapterAdoption.SaveGate.WaitAsync(cancellationToken);
        try
        {
            var record = await Requests.FirstOrDefaultAsync(request => request.Attribute.Id == id);
            var model = record is null ? null : CreateModel(record);
            if (model is null)
                return NotFound();

            if (model.Pledge.Status == AdoptionStatus.Approved && model.Pledge.Delivery is not null)
            {
                var pledge = model.Pledge with { Status = AdoptionStatus.Shipped, ShippedAtUtc = DateTimeOffset.UtcNow };
                record.Attribute.Value = JsonSerializer.Serialize(pledge);
                await attributes.UpdateAttributeAsync(record.Attribute);
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        finally
        {
            ChapterAdoption.SaveGate.Release();
        }
    }

    private static AdoptionRequestDetails CreateModel(RequestRecord record)
    {
        var pledge = JsonSerializer.Deserialize<AdoptionPledge>(record.Attribute.Value);
        var cat = ChapterAdoption.Cats.SingleOrDefault(cat => cat.Id == pledge?.CatId);
        if (pledge is null || cat is null || record.Attribute.Key != ChapterAdoption.PledgeKey(cat.Id))
            return null;

        return new AdoptionRequestDetails(record.Attribute.Id, record.Customer.Id,
            $"{record.Customer.FirstName} {record.Customer.LastName}".Trim(), record.Customer.Email, cat, pledge);
    }

    private sealed class RequestRecord
    {
        public GenericAttribute Attribute { get; init; }
        public Customer Customer { get; init; }
    }
}

public sealed record AdoptionRequestDetails(int Id, int CustomerId, string CustomerName, string Email, AdoptableCat Cat, AdoptionPledge Pledge);
public sealed record AdoptionRequestList(IReadOnlyList<AdoptionRequestDetails> Requests, int Page, int TotalPages);

