using Microsoft.AspNetCore.Mvc;
using Oficina.Application.Dtos;
using Oficina.Application.Services;
using Oficina.Domain.Enums;

namespace Oficina.Adapters.Web.Controllers;

/// <summary>
/// Endpoints REST de ordens de serviço em /api/os: listagem, consulta, abertura, alteração, inclusão de itens e
/// mudança de status. Exige autenticação.
/// </summary>
/// <param name="servico">Serviço de aplicação das ordens de serviço. Não nulo.</param>
[ApiController]
[Route("api/os")]
public sealed class OrdensServicoController(OrdemServicoService servico) : ControllerBase
{
    /// <summary>
    /// Lista ordens de serviço paginadas, da mais recente para a mais antiga, com filtro por status e busca por
    /// cliente ou placa/série.
    /// </summary>
    /// <param name="status">Status a filtrar. Opcional.</param>
    /// <param name="busca">Termo buscado no nome do cliente e na placa/série. Opcional.</param>
    /// <param name="pagina">Número da página, começando em 1. Opcional.</param>
    /// <param name="tamanhoPagina">Itens por página. Opcional.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de ordens em formato resumido, com o total de registros.</returns>
    /// <response code="200">Página de ordens.</response>
    /// <response code="400">Status inválido ou busca com caracteres inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    public Task<PaginaResponse<OrdemResumoResponse>> Listar(StatusOS? status, string? busca, int? pagina,
        int? tamanhoPagina, CancellationToken ct) => servico.ListarAsync(status, busca, pagina, tamanhoPagina, ct);

    /// <summary>Obtém uma ordem de serviço completa, com cliente, veículo, itens, checklist e fotos.</summary>
    /// <param name="id">Identificador da ordem de serviço (GUID).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Ordem de serviço completa.</returns>
    /// <response code="200">Ordem encontrada.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ordem de serviço não encontrada.</response>
    [HttpGet("{id:guid}")]
    public Task<OrdemDetalheResponse> Obter(Guid id, CancellationToken ct) => servico.ObterAsync(id, ct);

    /// <summary>
    /// Abre uma nova ordem de serviço para um cliente e um veículo ou equipamento. Retorna a ordem criada e o
    /// cabeçalho Location.
    /// </summary>
    /// <param name="request">
    /// Dados de abertura: cliente, veículo, relato do cliente e previsão de entrega. Não nulo.
    /// </param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Ordem criada, com status 201.</returns>
    /// <response code="201">Ordem aberta.</response>
    /// <response code="400">Dados inválidos, veículo inexistente ou veículo que não pertence ao cliente.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPost]
    [ProducesResponseType<OrdemDetalheResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OrdemDetalheResponse>> Abrir(AbrirOrdemRequest request, CancellationToken ct)
    {
        var criada = await servico.AbrirAsync(request, ct);
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }

    /// <summary>Altera os dados de uma ordem de serviço. Não é permitido em ordem encerrada.</summary>
    /// <param name="id">Identificador da ordem de serviço a alterar (GUID).</param>
    /// <param name="request">Novos dados da ordem. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Ordem com os dados atualizados.</returns>
    /// <response code="200">Ordem alterada.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ordem de serviço não encontrada.</response>
    /// <response code="409">Ordem encerrada, ou conflito de concorrência.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPut("{id:guid}")]
    public Task<OrdemDetalheResponse> Atualizar(Guid id, AtualizarOrdemRequest request, CancellationToken ct) =>
        servico.AtualizarAsync(id, request, ct);

    /// <summary>Adiciona uma peça ou serviço à ordem de serviço. Não é permitido em ordem encerrada.</summary>
    /// <param name="id">Identificador da ordem de serviço (GUID).</param>
    /// <param name="request">Dados do item: tipo, descrição, quantidade e valor unitário. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Item adicionado e novo valor total da ordem, com status 201.</returns>
    /// <response code="201">Item adicionado.</response>
    /// <response code="400">Tipo, descrição, quantidade ou valor unitário ausentes ou inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ordem de serviço não encontrada.</response>
    /// <response code="409">Ordem encerrada, ou conflito de concorrência.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPost("{id:guid}/itens")]
    [ProducesResponseType<ItemAdicionadoResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ItemAdicionadoResponse>> AdicionarItem(Guid id, AdicionarItemRequest request,
        CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await servico.AdicionarItemAsync(id, request, ct));

    /// <summary>Altera o status da ordem seguindo as transições permitidas pelo domínio.</summary>
    /// <param name="id">Identificador da ordem de serviço (GUID).</param>
    /// <param name="request">Novo status desejado. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Ordem com o status atualizado.</returns>
    /// <response code="200">Status alterado.</response>
    /// <response code="400">Status inválido.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Ordem de serviço não encontrada.</response>
    /// <response code="409">
    /// Transição não permitida, execução sem itens, ordem encerrada ou conflito de concorrência.
    /// </response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPatch("{id:guid}/status")]
    public Task<OrdemDetalheResponse> AlterarStatus(Guid id, AlterarStatusRequest request, CancellationToken ct) =>
        servico.AlterarStatusAsync(id, request, ct);
}
