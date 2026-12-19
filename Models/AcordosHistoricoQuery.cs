using System.ComponentModel.DataAnnotations;

namespace ApiGrupos.Models;

public class AcordosHistoricoQuery
{
    [Range(1, int.MaxValue)] public int? CodCli { get; set; }
    [Range(0, int.MaxValue)] public int? Empresa { get; set; }
    [StringLength(200), MinLength(1)]
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string? Acordo { get; set; }
    [StringLength(200), MinLength(1)]
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string? Pedido { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string TipoData { get; set; } = "vencimento";
}
