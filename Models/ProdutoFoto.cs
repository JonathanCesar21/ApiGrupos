using System.Text.Json.Serialization;

namespace ApiGrupos.Models;

public class ProdutoFoto
{
    public int Codigo { get; set; }
    public string? Referencia { get; set; }
    public string? Foto { get; set; }

    [JsonPropertyName("codcor")]
    public int? CodCor { get; set; }

    public string? Cor { get; set; }
}
