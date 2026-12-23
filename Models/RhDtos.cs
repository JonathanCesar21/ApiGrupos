namespace ApiGrupos.Models;

public class RhLoja
{
    public long? Codigo { get; set; }
    public string? Nome { get; set; }
}

public class RhCargo
{
    public int? Codigo { get; set; }
    public string? Descricao { get; set; }
}

public class RhLojaCadastro
{
    public long Codigo { get; set; }
    public string? Empresa { get; set; }
    public string? Cidade { get; set; }
    public string? Fantasia { get; set; }
    public string? Cep { get; set; }
}

public class RhFuncionario
{
    public int Codigo { get; set; }
    public string? Nome { get; set; }
    public int? CodCliente { get; set; }
    public string? Cpf { get; set; }
    public bool? Ativo { get; set; }
    public RhLoja? Loja { get; set; }
    public RhCargo? Cargo { get; set; }
    public decimal? Salario { get; set; }
    public DateOnly? DataAdmissao { get; set; }
    public DateOnly? DataDemissao { get; set; }
    public DateOnly? DataNascimento { get; set; }
    public int? Idade { get; set; }
    public string? Sexo { get; set; }
    public string? Whatsapp { get; set; }
}

public class RhAniversariante
{
    public int Codigo { get; set; }
    public string? Nome { get; set; }
    public int Dia { get; set; }
    public int Mes { get; set; }
    public int? Idade { get; set; }
    public RhLoja? Loja { get; set; }
    public RhCargo? Cargo { get; set; }
    public string? Whatsapp { get; set; }
}

public class RhMovimentacao
{
    public string Tipo { get; set; } = string.Empty;
    public DateOnly Data { get; set; }
    public int Codigo { get; set; }
    public string? Nome { get; set; }
    public RhLoja? Loja { get; set; }
    public RhCargo? Cargo { get; set; }
}

public class RhPeriodo
{
    public DateOnly DataInicio { get; set; }
    public DateOnly DataFim { get; set; }
}

public class RhAgrupamentoResumo
{
    public long? Codigo { get; set; }
    public string? Descricao { get; set; }
    public int Total { get; set; }
    public int Ativos { get; set; }
    public int Inativos { get; set; }
    public int SituacaoNaoInformada { get; set; }
}

public class RhQuantidadeResumo
{
    public string Descricao { get; set; } = string.Empty;
    public int Quantidade { get; set; }
}

public class RhResumo
{
    public DateOnly DataReferencia { get; set; }
    public RhPeriodo? Periodo { get; set; }
    public int Total { get; set; }
    public int Ativos { get; set; }
    public int Inativos { get; set; }
    public int SituacaoNaoInformada { get; set; }
    public int? Admitidos { get; set; }
    public int? Desligados { get; set; }
    public int AtivosComSalario { get; set; }
    public decimal? SalarioTotalAtivos { get; set; }
    public decimal? SalarioMedioAtivos { get; set; }
    public List<RhAgrupamentoResumo> PorLoja { get; set; } = [];
    public List<RhAgrupamentoResumo> PorCargo { get; set; } = [];
    public List<RhQuantidadeResumo> PorSexo { get; set; } = [];
    public List<RhQuantidadeResumo> PorFaixaEtaria { get; set; } = [];
}

// Projecao interna do SQL. O contrato publico usa os objetos loja e cargo acima.
public class RhFuncionarioLinha
{
    public int Codigo { get; set; }
    public string? Nome { get; set; }
    public int? CodCliente { get; set; }
    public string? Cpf { get; set; }
    public bool? Inativo { get; set; }
    public long? CodLoja { get; set; }
    public string? LojaFantasia { get; set; }
    public string? LojaEmpresa { get; set; }
    public int? CodCargo { get; set; }
    public string? CargoDescricao { get; set; }
    public decimal? Salario { get; set; }
    public DateOnly? DataAdmissao { get; set; }
    public DateOnly? DataDemissao { get; set; }
    public DateOnly? DataNascimento { get; set; }
    public bool? Sexo { get; set; }
    public string? Whatsapp { get; set; }
}
