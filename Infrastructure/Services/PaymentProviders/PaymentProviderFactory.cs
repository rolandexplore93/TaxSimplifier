using Application.Interfaces;
using Domain.Enums;

namespace Infrastructure.Services.PaymentProviders;

public class PaymentProviderFactory : IPaymentProviderFactory
{
    private readonly IServiceProvider _serviceProvider;

    public PaymentProviderFactory(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public IPaymentProviderService GetProvider(ProviderChannel channel)
    {
        return channel switch
        {
            ProviderChannel.Paystack => _serviceProvider.GetService(typeof(PaystackService)) as IPaymentProviderService
                         ?? throw new InvalidOperationException("Paystack service not registered"),
            ProviderChannel.Flutterwave => _serviceProvider.GetService(typeof(FlutterwaveService)) as IPaymentProviderService
                        ?? throw new InvalidOperationException("Flutterwave service not registered"),
            _ => throw new NotSupportedException($"Payment provider {channel} is not supported")
        };
    }
}
