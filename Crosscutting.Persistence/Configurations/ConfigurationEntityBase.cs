using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crosscutting.Persistence.Configurations;

public abstract class ConfigurationEntityBase<T> : IEntityTypeConfiguration<T>
    where T : class
{
    /// <summary>
    /// Property names that form the entity key. Derived configurations can override
    /// this for entities that do not use the default <c>Id</c> convention.
    /// </summary>
    protected virtual string[] KeyPropertyNames => ["Id"];

    public void Configure(EntityTypeBuilder<T> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(KeyPropertyNames);

        AppendConfig(builder);
    }

    public abstract void AppendConfig(EntityTypeBuilder<T> builder);
}
