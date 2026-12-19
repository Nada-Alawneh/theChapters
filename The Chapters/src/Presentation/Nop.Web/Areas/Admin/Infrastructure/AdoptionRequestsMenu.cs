using System.Globalization;
using Nop.Core.Domain.Orders;
using Nop.Services.Events;
using Nop.Services.Security;
using Nop.Web.Framework.Events;

namespace Nop.Web.Areas.Admin.Infrastructure;

public sealed class AdoptionRequestsMenu(ReturnRequestSettings returnRequestSettings) : IConsumer<AdminMenuCreatedEvent>
{
    public Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        if (!returnRequestSettings.ReturnRequestsEnabled &&
            eventMessage.RootMenuItem.GetItemBySystemName("Return requests") is { } returns)
            returns.Visible = false;

        var arabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        eventMessage.RootMenuItem.InsertAfter("Customers list", new()
        {
            SystemName = "Adoption requests",
            Title = arabic ? "طلبات التبنّي" : "Adoption requests",
            PermissionNames = [StandardPermission.Customers.CUSTOMERS_VIEW],
            Url = eventMessage.GetMenuItemUrl("AdoptionRequests", "List"),
            IconClass = "far fa-heart"
        });
        return Task.CompletedTask;
    }
}

