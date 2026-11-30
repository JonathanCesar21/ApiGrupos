using System.Data.Common;
using System.Globalization;
using System.Reflection;
using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class DashboardReader
{
    // A projecao SQL e explicita e cada coluna precisa existir no DTO: evita campos
    // adicionados no SELECT sem mapeamento e preserva NULL (inclusive bool false).
    public static T Read<T>(DbDataReader reader) where T : new()
    {
        var result = new T();
        for (var i = 0; i < reader.FieldCount; i++)
        {
            if (!Properties<T>.Writable.TryGetValue(reader.GetName(i), out var property))
                throw new InvalidOperationException($"Coluna sem mapeamento em {typeof(T).Name}: {reader.GetName(i)}.");
            if (reader.IsDBNull(i))
            {
                if (property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) is null)
                    throw new InvalidOperationException($"NULL inesperado em {typeof(T).Name}.{property.Name}.");
                property.SetValue(result, null);
                continue;
            }
            var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var value = reader.GetValue(i);
            if (typeof(T) == typeof(DashboardPrevisaoPagar) && property.Name == nameof(DashboardPrevisaoPagar.Tipo))
                value = ReadPrevisaoTipo(value);
            property.SetValue(result, targetType == typeof(DateOnly)
                ? DateOnly.FromDateTime(Convert.ToDateTime(value, CultureInfo.InvariantCulture))
                : targetType == typeof(DateTime)
                ? DateTime.SpecifyKind(Convert.ToDateTime(value, CultureInfo.InvariantCulture), DateTimeKind.Unspecified)
                : Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture));
        }
        return result;
    }

    private static string ReadPrevisaoTipo(object value)
    {
        // Somente equivalencias explicitas. Valores inesperados indicam divergencia
        // do esquema/dominio e falham como erro da origem, nunca como filtro invalido.
        return Convert.ToString(value, CultureInfo.InvariantCulture)?.ToLowerInvariant() switch
        {
            "true" or "1" => "true",
            "false" or "0" => "false",
            _ => throw new InvalidOperationException("ItemPrevisao.Previsao possui valor fora do dominio do contrato.")
        };
    }

    private static class Properties<T>
    {
        internal static readonly Dictionary<string, PropertyInfo> Writable = typeof(T).GetProperties()
            .Where(p => p.CanWrite).ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
    }
}
