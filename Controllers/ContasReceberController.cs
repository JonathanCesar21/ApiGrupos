using System.Data;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Controllers;

[ApiController]
[Route("api/contas-receber")]
[Route("api/contasreceber")]
public class ContasReceberController(ConnectionStringProvider connectionStringProvider, ILogger<ContasReceberController> logger) : ControllerBase
{
    [HttpGet("titulos")]
    [ProducesResponseType(typeof(List<ContaReceberTitulo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> Titulos([FromQuery] ContasReceberQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => ContasReceberSql.Titulos(query), resumo: false, cancellationToken);

    [HttpGet("resumo")]
    [ProducesResponseType(typeof(ContasReceberResumo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> Resumo([FromQuery] ContasReceberQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => ContasReceberSql.Resumo(query), resumo: true, cancellationToken);

    [HttpGet("recebimentos")]
    [ProducesResponseType(typeof(List<ContaReceberRecebimento>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> Recebimentos([FromQuery] ContasReceberRecebimentosQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => ContasReceberRecebimentosSql.Build(query), resumo: false, cancellationToken, recebimentos: true);

    [HttpGet("acordos/historico")]
    [ProducesResponseType(typeof(List<AcordoHistoricoItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> HistoricoAcordos([FromQuery] AcordosHistoricoQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => AcordosHistoricoSql.Build(query), resumo: false, cancellationToken, historicoAcordos: true);

    private async Task<ActionResult> Execute(Func<ContasReceberCommand> build, bool resumo, CancellationToken cancellationToken, bool recebimentos = false, bool historicoAcordos = false)
    {
        ContasReceberCommand plan;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (historicoAcordos && ControllerContext.HttpContext?.Request.Query.Keys.Any(k =>
                !new[] { "codCli", "empresa", "acordo", "pedido", "dataInicio", "dataFim", "tipoData" }
                    .Contains(k, StringComparer.OrdinalIgnoreCase)) == true)
                return BadRequest("Filtros do historico: codCli, empresa, acordo, pedido, dataInicio, dataFim e tipoData. Sem paginacao.");
            if (ControllerContext.HttpContext?.Request.Query.Keys.Any(k =>
                k.Equals("page", StringComparison.OrdinalIgnoreCase) || k.Equals("pageSize", StringComparison.OrdinalIgnoreCase)) == true)
                return BadRequest("Esta consulta nao aceita page/pageSize. Use codCli ou um periodo para restringir os titulos.");
            if (recebimentos && ControllerContext.HttpContext?.Request.Query.Keys.Any(k =>
                !new[] { "codCli", "seqTitulo", "loja", "lojaRecebimento", "dataInicio", "dataFim", "fonte" }
                    .Contains(k, StringComparer.OrdinalIgnoreCase)) == true)
                return BadRequest("Filtros de recebimentos: codCli, seqTitulo, loja, lojaRecebimento, dataInicio, dataFim e fonte. O periodo usa sempre Baixa.");
            plan = build();
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }

        var connectionString = connectionStringProvider.GetConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Credenciais do banco nao configuradas. Acesse /configuracao.");

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(plan.Sql, connection) { CommandTimeout = ContasReceberSql.TimeoutSeconds };
            command.Parameters.AddRange(plan.Parameters.ToArray());
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken);
            if (resumo)
            {
                if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Consulta de resumo sem resultado agregado.");
                return Ok(ContasReceberReader.Resumo(reader));
            }
            if (recebimentos)
            {
                var registros = new List<ContaReceberRecebimento>();
                while (await reader.ReadAsync(cancellationToken)) registros.Add(ContasReceberReader.Recebimento(reader));
                return Ok(registros);
            }
            if (historicoAcordos)
            {
                var historico = new List<AcordoHistoricoItem>();
                while (await reader.ReadAsync(cancellationToken)) historico.Add(ContasReceberReader.HistoricoAcordo(reader));
                return Ok(historico);
            }
            var titulos = new List<ContaReceberTitulo>();
            while (await reader.ReadAsync(cancellationToken)) titulos.Add(ContasReceberReader.Titulo(reader));
            return Ok(titulos);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException ex) when (ex.Number == -2)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, $"A consulta excedeu o timeout de {ContasReceberSql.TimeoutSeconds} segundos.");
        }
        catch (Exception ex)
        {
            logger.LogError("Falha na consulta de contas a receber: {ErrorType}; SQL numero {SqlNumber}.", ex.GetType().Name, (ex as SqlException)?.Number);
            return StatusCode(StatusCodes.Status500InternalServerError, "Erro ao consultar contas a receber.");
        }
    }
}
