using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("ExchangeRates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(x => x.RateDate)
            .IsRequired();

        builder.Property(x => x.BuyingRate)
            .IsRequired()
            .HasColumnType("decimal(18,6)");

        builder.Property(x => x.CentralRate)
            .IsRequired()
            .HasColumnType("decimal(18,6)");

        builder.Property(x => x.SellingRate)
            .IsRequired()
            .HasColumnType("decimal(18,6)");

        // Indexes
        builder.HasIndex(x => x.CurrencyCode)
            .HasDatabaseName("IX_ExchangeRates_CurrencyCode");

        builder.HasIndex(x => x.RateDate)
            .HasDatabaseName("IX_ExchangeRates_RateDate");

        // Composite index for efficient lookups by currency and date
        builder.HasIndex(x => new { x.CurrencyCode, x.RateDate })
            .HasDatabaseName("IX_ExchangeRates_CurrencyCode_RateDate")
            .IsUnique();
    }
}
