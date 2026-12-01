using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogInventory.Domain;

/// <summary>The Fluent API, for the one thing attributes cannot say: the aggregate hides its collection.</summary>
internal sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.HasMany(item => item.Reservations)
            .WithOne()
            .HasForeignKey(reservation => reservation.StockItemId);

        builder.Navigation(item => item.Reservations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
