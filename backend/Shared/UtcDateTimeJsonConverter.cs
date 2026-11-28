using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shared;

/// <summary>
/// O SQL Server não guarda o "Kind" do DateTime: o valor volta como Unspecified e seria
/// serializado sem o "Z", fazendo o navegador interpretar como horário local.
/// Todas as datas do sistema são gravadas em UTC, então aqui elas saem marcadas como UTC.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var valor = reader.GetDateTime();
        return valor.Kind switch
        {
            DateTimeKind.Local => valor.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(valor, DateTimeKind.Utc),
            _ => valor
        };
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Local => value.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => value
        };
        writer.WriteStringValue(utc);
    }
}
