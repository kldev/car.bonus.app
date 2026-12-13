using System.Text.Json;
using System.Text.Json.Serialization;
using Calculations.Domain;
using Calculations.Domain.CarBonus;

namespace Calculations.Api.Common.Http;

/// <summary>YearMonth as "2026-11", like java.time.YearMonth in the Quarkus API.</summary>
public sealed class YearMonthJsonConverter : JsonConverter<YearMonth>
{
    public override YearMonth Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        YearMonth.TryParse(reader.GetString(), out var month) ? month : throw new JsonException("Month must be yyyy-MM");

    public override void Write(Utf8JsonWriter writer, YearMonth value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

/// <summary>CarCode as COMPANY_CAR / OWN_CAR / NONE.</summary>
public sealed class CarCodeJsonConverter : JsonConverter<CarCode>
{
    public override CarCode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        CarCodes.TryParse(reader.GetString(), out var code)
            ? code
            : throw new JsonException("Car code must be COMPANY_CAR, OWN_CAR or NONE");

    public override void Write(Utf8JsonWriter writer, CarCode value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToCode());
}
