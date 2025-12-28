using Domain.Enums;

namespace Application.Interfaces;

public interface IPaymentProviderFactory
{
    IPaymentProviderService GetProvider(ProviderChannel channel);
}
