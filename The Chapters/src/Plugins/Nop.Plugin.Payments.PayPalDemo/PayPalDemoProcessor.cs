using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Configuration;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.PayPalDemo;

public sealed class PayPalDemoProcessor(IWebHostEnvironment environment, ISettingService settingsService) : BasePlugin, IPaymentMethod
{
    private const string SystemName = "Payments.PayPalDemo";
    private const string DemoPaymentKey = "PayPal Demo";
    private const string DemoPaymentDescription = "Local payment simulation (no charge)";

    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Standard;
    public bool SkipPaymentInfo => false;

    public override async Task InstallAsync()
    {
        if (environment.IsDevelopment())
        {
            var paymentSettings = await settingsService.LoadSettingAsync<PaymentSettings>();
            if (!paymentSettings.ActivePaymentMethodSystemNames.Contains(SystemName))
            {
                paymentSettings.ActivePaymentMethodSystemNames.Add(SystemName);
                await settingsService.SaveSettingAsync(paymentSettings, value => value.ActivePaymentMethodSystemNames);
            }
        }

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        var paymentSettings = await settingsService.LoadSettingAsync<PaymentSettings>();
        if (paymentSettings.ActivePaymentMethodSystemNames.Remove(SystemName))
            await settingsService.SaveSettingAsync(paymentSettings, value => value.ActivePaymentMethodSystemNames);

        await base.UninstallAsync();
    }

    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        IList<string> errors = IsDemoPaymentForm(form) ? [] :
        [
            IsArabic ? "اختاري باي بال التجريبي مرة ثانية لإكمال الطلب." : "Select PayPal Demo again to continue."
        ];
        return Task.FromResult(errors);
    }

    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        var request = new ProcessPaymentRequest();
        if (IsDemoPaymentForm(form))
            request.CustomValues.Add(new CustomValue(DemoPaymentKey, DemoPaymentDescription));

        return Task.FromResult(request);
    }

    private bool IsDemoPaymentForm(IFormCollection form) => environment.IsDevelopment()
        && string.Equals(form[PayPalDemoFormModel.FieldName].ToString(), PayPalDemoFormModel.FieldValue, StringComparison.Ordinal);

    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest request)
    {
        if (!environment.IsDevelopment() || request.PaymentMethodSystemName != SystemName ||
            !request.CustomValues.TryGetValue(DemoPaymentKey, out var demoPayment) ||
            !string.Equals(demoPayment?.ToString(), DemoPaymentDescription, StringComparison.Ordinal))
            return Task.FromResult(new ProcessPaymentResult
            {
                Errors = [IsArabic ? "اختاري باي بال التجريبي مرة ثانية لإكمال الطلب." : "Select PayPal Demo again to continue."]
            });

        return Task.FromResult(new ProcessPaymentResult
        {
            NewPaymentStatus = PaymentStatus.Pending
        });
    }

    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart) => Task.FromResult(!environment.IsDevelopment());
    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart) => Task.FromResult(0m);
    public Task PostProcessPaymentAsync(PostProcessPaymentRequest request) => Task.CompletedTask;
    public Task<bool> CanRePostProcessPaymentAsync(Order order) => Task.FromResult(false);
    public Type GetPublicViewComponent() => typeof(PayPalDemoViewComponent);
    public Task<string> GetPaymentMethodDescriptionAsync() => Task.FromResult(IsArabic
        ? "دفع تجريبي بدون خصم. الطلب بيوصل للمتجر للموافقة."
        : "Demo payment with no charge. The store reviews your order.");

    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest request) =>
        Task.FromResult(new CapturePaymentResult { Errors = ["Review the demo payment from the order page."] });
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest request) =>
        Task.FromResult(new RefundPaymentResult { Errors = ["The local demo does not send refunds."] });
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest request) =>
        Task.FromResult(new VoidPaymentResult { Errors = ["Simulated approval cannot be voided."] });
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest request) =>
        Task.FromResult(new ProcessPaymentResult { Errors = ["Recurring payments are unavailable in the local demo."] });
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest request) =>
        Task.FromResult(new CancelRecurringPaymentResult { Errors = ["There is no recurring payment to cancel."] });

    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
}

public sealed class PayPalDemoViewComponent : NopViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        await ViewAsync("~/Plugins/Payments.PayPalDemo/Views/PaymentInfo.cshtml", new PayPalDemoFormModel());
}

public sealed class PayPalDemoFormModel
{
    public const string FieldName = "PayPalDemoMode";
    public const string FieldValue = "test";
}

