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

    /// <summary>varchar(n) - codes and plate numbers are ASCII.</summary>
    public static void Ascii(this PropertyBuilder<string> property, int maxLength) => property.IsUnicode(false).HasMaxLength(maxLength);

    /// <summary>varchar(20) with COMPANY_CAR / OWN_CAR / NONE.</summary>
    public static void AsCarCode(this PropertyBuilder<CarCode> property) =>
        property.HasConversion(CarCodeConverter).IsUnicode(false).HasMaxLength(20);

    /// <summary>datetime2(0) in UTC.</summary>
    public static PropertyBuilder<T> AsUtcSeconds<T>(this PropertyBuilder<T> property) => property.HasColumnType("datetime2(0)");

    /// <summary>decimal(9,2) - EUR amounts.</summary>
    public static void AsEur(this PropertyBuilder<decimal> property) => property.HasPrecision(9, 2);

    /// <summary>nvarchar(128) - who did something (login).</summary>
    public static void AsLogin(this PropertyBuilder<string> property) => property.HasMaxLength(128);
}
