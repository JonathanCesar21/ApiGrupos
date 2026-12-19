using System.Text.Json.Serialization;

namespace ApiGrupos.Models;

public class AcordoHistoricoItem
{
    public int? CodCli { get; set; }
    public DateTime? Vencimento { get; set; }
    public decimal? Valor { get; set; }
    public int? Parcela { get; set; }
    [JsonPropertyName("total_parcelas")]
    public int? TotalParcelas { get; set; }
    public string? Pedido { get; set; }
    public DateTime? DtPedido { get; set; }
    public int? Empresa { get; set; }
    public string? Acordo { get; set; }
}
