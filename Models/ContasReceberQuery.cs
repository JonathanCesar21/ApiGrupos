using System.ComponentModel.DataAnnotations;

namespace ApiGrupos.Models;

public class ContasReceberQuery
{
    [Range(1, int.MaxValue)] public int? CodCli { get; set; }
    [Range(0, int.MaxValue)] public int? Loja { get; set; }
    [Range(0, int.MaxValue)] public int? CodFormaPgt { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string TipoData { get; set; } = "vencimento";
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string Situacao { get; set; } = "todos";
}
