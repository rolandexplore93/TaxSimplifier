using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using FluentValidation;
using MediatR;

namespace Application.Queries.ExchangeRates;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.ExchangeRates)]
public class GetExchangeRatesQuery : IRequest<GetExchangeRatesResult>
{
    public string? CurrencyCode { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class GetExchangeRatesResult
{
    public IEnumerable<ExchangeRateDto> Rates { get; set; } = new List<ExchangeRateDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class ExchangeRateDto
{
    public int Id { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime RateDate { get; set; }
    public decimal BuyingRate { get; set; }
    public decimal CentralRate { get; set; }
    public decimal SellingRate { get; set; }
}

public class GetExchangeRatesQueryValidator : AbstractValidator<GetExchangeRatesQuery>
{
    public GetExchangeRatesQueryValidator()
    {
        RuleFor(x => x.CurrencyCode)
            .Length(3).When(x => !string.IsNullOrEmpty(x.CurrencyCode))
            .WithMessage("Currency code must be exactly 3 characters");

        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Page number must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0).WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100).WithMessage("Page size must not exceed 100");

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("End date must be greater than or equal to start date");
    }
}

public class GetExchangeRatesQueryHandler : IRequestHandler<GetExchangeRatesQuery, GetExchangeRatesResult>
{
    private readonly IExchangeRateRepository _exchangeRateRepository;

    public GetExchangeRatesQueryHandler(IExchangeRateRepository exchangeRateRepository)
    {
        _exchangeRateRepository = exchangeRateRepository;
    }

    public async Task<GetExchangeRatesResult> Handle(GetExchangeRatesQuery request, CancellationToken cancellationToken)
    {
        IEnumerable<ExchangeRate> rates;

        if (!string.IsNullOrEmpty(request.CurrencyCode))
        {
            rates = await _exchangeRateRepository.GetRatesByCurrencyAsync(
                request.CurrencyCode.ToUpperInvariant(), cancellationToken);
        }
        else if (request.StartDate.HasValue && request.EndDate.HasValue)
        {
            rates = await _exchangeRateRepository.GetRatesByDateRangeAsync(
                request.StartDate.Value, request.EndDate.Value, cancellationToken);
        }
        else
        {
            var allRates = await _exchangeRateRepository.GetAllAsync();
            rates = allRates.OrderByDescending(r => r.RateDate).ThenBy(r => r.CurrencyCode);
        }

        var ratesList = rates.ToList();
        var totalCount = ratesList.Count;
        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

        var pagedRates = ratesList
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new ExchangeRateDto
            {
                Id = r.Id,
                CurrencyCode = r.CurrencyCode,
                RateDate = r.RateDate,
                BuyingRate = r.BuyingRate,
                CentralRate = r.CentralRate,
                SellingRate = r.SellingRate
            });

        return new GetExchangeRatesResult
        {
            Rates = pagedRates,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = totalPages
        };
    }
}
