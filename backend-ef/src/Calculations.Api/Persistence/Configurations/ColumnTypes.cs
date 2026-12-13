using Calculations.Domain.CarBonus;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Calculations.Api.Persistence.Configurations;

/// <summary>Column types shared by the configurations - the same types as the Flyway schema.</summary>
internal static class ColumnTypes
{
    /// <summary>Current UTC time as the column default (sysutcdatetime()).</summary>
    public const string UtcNow = "sysutcdatetime()";

    /// <summary>CarCode is stored as its API text: COMPANY_CAR / OWN_CAR / NONE.</summary>
    private static readonly ValueConverter<CarCode, string> CarCodeConverter = new(code => code.ToCode(), text => CarCodes.Parse(text));

    extension(PropertyBuilder<string> property)
    {
        /// <summary>varchar(n) - codes and plate numbers are ASCII.</summary>
        public void Ascii(int maxLength) => property.IsUnicode(false).HasMaxLength(maxLength);

        /// <summary>nvarchar(128) - who did something (login).</summary>
        public void AsLogin() => property.HasMaxLength(128);
    }

    extension(PropertyBuilder<CarCode> property)
    {
        /// <summary>varchar(20) with COMPANY_CAR / OWN_CAR / NONE.</summary>
        public void AsCarCode() => property.HasConversion(CarCodeConverter).IsUnicode(false).HasMaxLength(20);
    }

    extension<T>(PropertyBuilder<T> property)
    {
        /// <summary>datetime2(0) in UTC.</summary>
        public PropertyBuilder<T> AsUtcSeconds() => property.HasColumnType("datetime2(0)");
    }

    extension(PropertyBuilder<decimal> property)
    {
        /// <summary>decimal(9,2) - EUR amounts.</summary>
        public void AsEur() => property.HasPrecision(9, 2);
    }
}
