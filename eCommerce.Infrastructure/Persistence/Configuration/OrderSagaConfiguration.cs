using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace eCommerce.Infrastructure.Persistence.Configuration
{
    public class OrderSagaConfiguration : IEntityTypeConfiguration<OrderSaga>
    {
        public void Configure(EntityTypeBuilder<OrderSaga> builder)
        {
            builder.ToTable("OrderSagas");
            builder.HasKey(x => x.SagaId);
            builder.Property(x => x.SagaId).ValueGeneratedNever();
            builder.Property(x => x.Status).IsRequired().HasMaxLength(50);
            builder.Property(x => x.ItemsJson).IsRequired();
            builder.Property(x => x.OrderNumber).HasMaxLength(50);
            builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.PaymentReference).HasMaxLength(100);
            builder.HasIndex(x => x.Status);

            builder.HasMany(x => x.LogEntries)
                .WithOne()
                .HasForeignKey(x => x.SagaId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class OrderSagaLogEntryConfiguration : IEntityTypeConfiguration<OrderSagaLogEntry>
    {
        public void Configure(EntityTypeBuilder<OrderSagaLogEntry> builder)
        {
            builder.ToTable("OrderSagaLogEntries");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Step).IsRequired().HasMaxLength(100);
            builder.Property(x => x.Outcome).IsRequired().HasMaxLength(50);
        }
    }
}
