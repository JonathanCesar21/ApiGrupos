using System.ComponentModel.DataAnnotations;

namespace ApiGrupos.Models;

public class ContasReceberRecebimentosQuery
{
    [Range(1, int.MaxValue)] public int? CodCli { get; set; }
    [Range(1, int.MaxValue)] public int? SeqTitulo { get; set; }
    [Range(0, int.MaxValue)] public int? Loja { get; set; }
    [Range(0, int.MaxValue)] public int? LojaRecebimento { get; set; }
    public DateTime? DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false)] public string Fonte { get; set; } = "creceber";
}
