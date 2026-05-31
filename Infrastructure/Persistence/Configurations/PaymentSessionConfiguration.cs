using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class PaymentSessionConfiguration : IEntityTypeConfiguration<PaymentSession>
{
    public void Configure(EntityTypeBuilder<PaymentSession> builder)
    {
        builder.ToTable("PaymentSessions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.PaymentReference)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.PaymentForService)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.ServiceType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.ServiceIntentId)
            .IsRequired(false);

        builder.Property(x => x.SubscriptionId)
            .IsRequired(false);

        builder.Property(x => x.PaymentDate)
            .IsRequired();

        builder.Property(x => x.ProviderChannel)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.ProviderReference)
            .HasMaxLength(200);

        builder.Property(x => x.PlanType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.InstallmentNumber)
            .IsRequired(false);

        builder.Property(x => x.SubtotalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.VATAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.VATRate)
            .IsRequired()
            .HasColumnType("decimal(5,2)");

        builder.Property(x => x.ExpectedAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.CouponCode)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(x => x.DiscountAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.FinalAmount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.PaymentStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            // IsConcurrencyToken() mirrors the [ConcurrencyCheck] attribute on the entity and
            // ensures EF Core includes PaymentStatus in the WHERE clause of every UPDATE:
            //   UPDATE PaymentSessions SET ... WHERE Id = @id AND PaymentStatus = @original
            // This is the Fluent API counterpart required so the EF model snapshot is consistent
            // and the migration correctly records the concurrency token configuration.
            .IsConcurrencyToken();

        builder.Property(x => x.ErrorCode)
            .HasMaxLength(50);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(500);

        builder.Property(x => x.NameInitiatedWithPayment)
            .HasMaxLength(200);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.PaidAt)
            .IsRequired(false);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasMaxLength(3);

        // Unique constraint on PaymentReference
        builder.HasIndex(x => x.PaymentReference)
            .IsUnique()
            .HasDatabaseName("IX_PaymentSessions_PaymentReference_Unique");

        // Indexes
        builder.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_PaymentSessions_UserId");

        builder.HasIndex(x => x.PaymentStatus)
            .HasDatabaseName("IX_PaymentSessions_PaymentStatus");

        builder.HasIndex(x => x.ProviderReference)
            .HasDatabaseName("IX_PaymentSessions_ProviderReference");

        builder.HasIndex(x => x.ServiceIntentId)
            .HasDatabaseName("IX_PaymentSessions_ServiceIntentId")
            .HasFilter("[ServiceIntentId] IS NOT NULL");

        builder.HasIndex(x => x.SubscriptionId)
            .HasDatabaseName("IX_PaymentSessions_SubscriptionId")
            .HasFilter("[SubscriptionId] IS NOT NULL");

        builder.HasIndex(x => x.CreatedAt)
            .HasDatabaseName("IX_PaymentSessions_CreatedAt");

        builder.HasIndex(x => x.CouponCode)
            .HasDatabaseName("IX_PaymentSessions_CouponCode")
            .HasFilter("[CouponCode] IS NOT NULL");

        // Composite indexes
        builder.HasIndex(x => new { x.UserId, x.PaymentStatus })
            .HasDatabaseName("IX_PaymentSessions_UserId_PaymentStatus");

        builder.HasIndex(x => new { x.SubscriptionId, x.InstallmentNumber })
            .HasDatabaseName("IX_PaymentSessions_SubscriptionId_InstallmentNumber")
            .HasFilter("[SubscriptionId] IS NOT NULL");

        // Ignore navigation properties
        builder.Ignore(x => x.User);
        builder.Ignore(x => x.ServiceIntent);
    }
}
