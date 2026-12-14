using System.Text.Json.Serialization;

namespace ApiGrupos.Models;

public class CapitalizacaoItem : CapitalizacaoRecebimento
{
    [JsonPropertyName("dataCapitalizacao")]
    public DateTime? DataCapitalizacao { get; set; }

    [JsonPropertyName("origemCapitalizacao")]
    public string? OrigemCapitalizacao { get; set; }

    // Vlpago permanece como alias para consumidores existentes desta rota.
    // Um cheque contabilizado na venda ainda pode estar sem baixa.
    [JsonPropertyName("valorCapitalizacao")]
    public decimal? ValorCapitalizacao => Vlpago;
}
