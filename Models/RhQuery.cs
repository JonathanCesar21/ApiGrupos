using System.ComponentModel.DataAnnotations;

namespace ApiGrupos.Models;

public class RhFiltroQuery
{
    [Range(0, int.MaxValue)] public int? Codigo { get; set; }
    [Range(0, int.MaxValue)] public int? Loja { get; set; }
    [Range(0, int.MaxValue)] public int? CodCargo { get; set; }
    [StringLength(200, MinimumLength = 1)]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? Nome { get; set; }
}

public class RhFuncionariosQuery : RhFiltroQuery
{
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Situacao { get; set; } = "todos";
    public DateOnly? DataReferencia { get; set; }
}

public class RhAniversariantesQuery : RhFuncionariosQuery
{
    public RhAniversariantesQuery() => Situacao = "ativos";
    [Range(1, 12)] public int? Mes { get; set; }
}

public class RhMovimentacoesQuery : RhFiltroQuery
{
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Tipo { get; set; } = "todos";
}

public class RhResumoQuery : RhFiltroQuery
{
    public DateOnly? DataInicio { get; set; }
    public DateOnly? DataFim { get; set; }
    public DateOnly? DataReferencia { get; set; }
}
