using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Controllers;

[ApiController]
[Route("api/rh")]
[Produces("application/json")]
public class RhController(ConnectionStringProvider connectionStringProvider, ILogger<RhController> logger) : ControllerBase
{
    [HttpGet("funcionarios")]
    [ProducesResponseType(typeof(List<RhFuncionario>), StatusCodes.Status200OK)]
    public Task<ActionResult> Funcionarios([FromQuery] RhFuncionariosQuery query, CancellationToken cancellationToken = default)
    {
        var referencia = RhCalculos.Referencia(query.DataReferencia);
        return Execute<RhFuncionarioLinha>(() => RhSql.Funcionarios(query),
            rows => rows.Select(row => RhCalculos.Funcionario(row, referencia)).ToList(), cancellationToken);
    }

    [HttpGet("cargos")]
    [ProducesResponseType(typeof(List<RhCargo>), StatusCodes.Status200OK)]
    public Task<ActionResult> Cargos(CancellationToken cancellationToken = default) =>
        Execute<RhCargo>(RhSql.Cargos, rows => rows, cancellationToken);

    [HttpGet("lojas")]
    [ProducesResponseType(typeof(List<RhLojaCadastro>), StatusCodes.Status200OK)]
    public Task<ActionResult> Lojas(CancellationToken cancellationToken = default) =>
        Execute<RhLojaCadastro>(RhSql.Lojas, rows => rows, cancellationToken);

    [HttpGet("aniversariantes")]
    [ProducesResponseType(typeof(List<RhAniversariante>), StatusCodes.Status200OK)]
    public Task<ActionResult> Aniversariantes([FromQuery] RhAniversariantesQuery query, CancellationToken cancellationToken = default)
    {
        var referencia = RhCalculos.Referencia(query.DataReferencia);
        return Execute<RhFuncionarioLinha>(() => RhSql.Aniversariantes(query, referencia),
            rows => RhCalculos.Aniversariantes(rows, referencia), cancellationToken);
    }

    [HttpGet("movimentacoes")]
    [ProducesResponseType(typeof(List<RhMovimentacao>), StatusCodes.Status200OK)]
    public Task<ActionResult> Movimentacoes([FromQuery] RhMovimentacoesQuery query, CancellationToken cancellationToken = default) =>
        Execute<RhFuncionarioLinha>(() => RhSql.Movimentacoes(query), rows => RhCalculos.Movimentacoes(rows, query), cancellationToken);

    [HttpGet("resumo")]
    [ProducesResponseType(typeof(RhResumo), StatusCodes.Status200OK)]
    public Task<ActionResult> Resumo([FromQuery] RhResumoQuery query, CancellationToken cancellationToken = default)
    {
        var referencia = RhCalculos.Referencia(query.DataReferencia);
        return Execute<RhFuncionarioLinha>(() => RhSql.Resumo(query), rows => RhCalculos.Resumo(rows, query, referencia), cancellationToken);
    }

    private async Task<ActionResult> Execute<T>(Func<DashboardCommand> build, Func<List<T>, object> project,
        CancellationToken cancellationToken) where T : new()
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ControllerContext.HttpContext?.Request.Query.Keys.Any(key =>
                key.Equals("page", StringComparison.OrdinalIgnoreCase) || key.Equals("pageSize", StringComparison.OrdinalIgnoreCase)) == true)
                return BadRequest("As rotas de RH retornam listas completas, sem paginacao. Use os filtros documentados.");

            var plan = build();
            var connectionString = connectionStringProvider.GetConnectionString();
            if (string.IsNullOrWhiteSpace(connectionString))
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Credenciais do banco nao configuradas. Acesse /configuracao.");

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(plan.Sql, connection) { CommandTimeout = RhSql.TimeoutSeconds };
            command.Parameters.AddRange(plan.Parameters.ToArray());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var rows = new List<T>();
            while (await reader.ReadAsync(cancellationToken)) rows.Add(DashboardReader.Read<T>(reader));
            cancellationToken.ThrowIfCancellationRequested();
            return Ok(project(rows));
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException ex) when (ex.Number == -2)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, $"A consulta excedeu o timeout de {RhSql.TimeoutSeconds} segundos.");
        }
        catch (Exception ex)
        {
            logger.LogError("Falha na consulta RH {Dto}: {ErrorType}; SQL numero {SqlNumber}.",
                typeof(T).Name, ex.GetType().Name, (ex as SqlException)?.Number);
            return StatusCode(StatusCodes.Status500InternalServerError, "Erro ao consultar dados de RH.");
        }
    }
}
