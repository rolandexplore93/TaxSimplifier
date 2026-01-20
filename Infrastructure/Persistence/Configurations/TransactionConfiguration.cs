using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.PaymentSessionId)
            .IsRequired();

        builder.Property(x => x.ProviderReference)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.PaymentForService)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.ServiceType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.SubscriptionId)
            .IsRequired(false);

        builder.Property(x => x.ServiceIntentId)
            .IsRequired(false);

        builder.Property(x => x.TransactionType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.SubtotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.VATAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.ExpectedAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.DiscountAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.FinalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CouponCode)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(x => x.InstallmentNumber)
            .IsRequired(false);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.PaidAt)
            .IsRequired(false);

        builder.Property(x => x.ProviderPayload)
            .HasColumnType("nvarchar(max)")
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_Transactions_UserId");

        builder.HasIndex(x => x.PaymentSessionId)
            .HasDatabaseName("IX_Transactions_PaymentSessionId");

        builder.HasIndex(x => x.ProviderReference)
            .HasDatabaseName("IX_Transactions_ProviderReference");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_Transactions_Status");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_Transactions_CreatedAt");

        builder.HasIndex(x => x.ServiceIntentId)
            .HasDatabaseName("IX_Transactions_ServiceIntentId")
            .HasFilter("[ServiceIntentId] IS NOT NULL");

        builder.HasIndex(x => x.SubscriptionId)
            .HasDatabaseName("IX_Transactions_SubscriptionId")
            .HasFilter("[SubscriptionId] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.Status })
                 .HasDatabaseName("IX_Transactions_UserId_Status");

        builder.HasIndex(x => new { x.PaymentSessionId, x.TransactionType })
               .HasDatabaseName("IX_Transactions_PaymentSessionId_TransactionType");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.PaymentSession);
        builder.Ignore(x => x.ServiceIntent);
    }
}
