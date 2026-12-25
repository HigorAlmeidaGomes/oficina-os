using Oficina.Application.Dtos;
using Oficina.Application.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;
using Oficina.Domain.Ports;

namespace Oficina.Application.Services;

/// <summary>
/// Caso de uso das ordens de serviço: abertura, consulta, edição, lançamento de itens e mudança de status.
/// As regras de transição e de edição ficam no domínio (<see cref="OrdemServico"/>).
/// </summary>
/// <param name="ordens">Repositório das ordens de serviço.</param>
/// <param name="veiculos">Repositório de veículos/equipamentos, usado para localizar o bem ao abrir a OS.</param>
/// <param name="unidade">Unidade de trabalho que grava as alterações.</param>
/// <param name="relogio">Fonte de tempo, usada para carimbar abertura e alterações.</param>
public sealed class OrdemServicoService(IOrdemServicoRepository ordens, IVeiculoRepository veiculos,
    IUnidadeDeTrabalho unidade, TimeProvider relogio)
{
    /// <summary>
    /// Lista ordens de serviço paginadas, com filtros opcionais por status e texto.
    /// </summary>
    /// <param name="status">Status para filtrar; nulo para todos os status. Se informado, deve ser válido.</param>
    /// <param name="busca">Texto de busca; nulo para não filtrar.</param>
    /// <param name="pagina">Página pedida, a partir de 1; nulo vira 1.</param>
    /// <param name="tamanhoPagina">Tamanho da página, limitado entre 1 e 100; nulo vira 20.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de resumos de OS no formato de resposta da API.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o status ou o texto de busca são inválidos.</exception>
    public async Task<PaginaResponse<OrdemResumoResponse>> ListarAsync(StatusOS? status, string? busca, int? pagina,
        int? tamanhoPagina, CancellationToken ct)
    {
        if (status is { } s)
            ValidacaoHelper.Enumerado(s, "status");

        return await PaginacaoHelper.ListarAsync(pagina, tamanhoPagina,
            (p, t) => ordens.ListarAsync(status, BuscaHelper.Validar(busca), p, t, ct), OrdemResumoResponse.De);
    }

    /// <summary>
    /// Obtém a OS completa (cliente, veículo, itens, checklist e fotos).
    /// </summary>
    /// <param name="id">Identificador da ordem de serviço.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Detalhe da OS no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando a OS não existe.</exception>
    public async Task<OrdemDetalheResponse> ObterAsync(Guid id, CancellationToken ct) =>
        OrdemDetalheResponse.De(await BuscarAsync(id, ct));

    /// <summary>
    /// Abre uma nova OS para um veículo/equipamento existente, em status <c>Aberta</c>.
    /// </summary>
    /// <param name="r">Dados de abertura: cliente, veículo, relato e previsão de entrega opcional.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Detalhe da OS recém-criada no formato de resposta da API.</returns>
    /// <exception cref="ValidacaoException">
    /// Lançada quando o veículo não existe (campo <c>veiculoId</c>) ou quando os dados da OS são inválidos,
    /// inclusive quando o veículo não pertence ao cliente informado.
    /// </exception>
    public async Task<OrdemDetalheResponse> AbrirAsync(AbrirOrdemRequest r, CancellationToken ct)
    {
        var veiculo = await veiculos.ObterAsync(r.VeiculoId ?? Guid.Empty, ct)
                      ?? throw new ValidacaoException("veiculoId", "Veículo/equipamento não encontrado.");
        var ordem = new OrdemServico(r.ClienteId ?? Guid.Empty, veiculo, r.RelatoCliente, r.PrevisaoEntrega,
            relogio.GetUtcNow());

        ordens.Adicionar(ordem);
        await unidade.SalvarAsync(ct);
        return await ObterAsync(ordem.Id, ct);
    }

    /// <summary>
    /// Atualiza relato, diagnóstico e previsão de entrega de uma OS que não esteja encerrada.
    /// </summary>
    /// <param name="id">Identificador da OS.</param>
    /// <param name="r">Novos dados da OS.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Detalhe atualizado da OS no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando a OS não existe.</exception>
    /// <exception cref="RegraDeNegocioException">Lançada quando a OS já está encerrada.</exception>
    /// <exception cref="ValidacaoException">Lançada quando o relato ou o diagnóstico são inválidos.</exception>
    public async Task<OrdemDetalheResponse> AtualizarAsync(Guid id, AtualizarOrdemRequest r, CancellationToken ct)
    {
        var ordem = await BuscarAsync(id, ct);
        ordem.AtualizarDados(r.RelatoCliente, r.DiagnosticoTecnico, r.PrevisaoEntrega, relogio.GetUtcNow());
        await unidade.SalvarAsync(ct);
        return OrdemDetalheResponse.De(ordem);
    }

    /// <summary>
    /// Lança um item (peça ou serviço) na OS e devolve o item com o novo valor total da OS.
    /// </summary>
    /// <param name="id">Identificador da OS.</param>
    /// <param name="r">Dados do item. Tipo, quantidade e valor unitário são obrigatórios.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O item criado e o valor total atualizado da OS.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando a OS não existe.</exception>
    /// <exception cref="ValidacaoException">Lançada quando um campo obrigatório falta ou o item é inválido.</exception>
    /// <exception cref="RegraDeNegocioException">Lançada quando a OS já está encerrada.</exception>
    public async Task<ItemAdicionadoResponse> AdicionarItemAsync(Guid id, AdicionarItemRequest r, CancellationToken ct)
    {
        var ordem = await BuscarAsync(id, ct);
        var item = ordem.AdicionarItem(
            ValidacaoHelper.Obrigatorio(r.Tipo, "tipo"),
            r.Descricao,
            ValidacaoHelper.Obrigatorio(r.Quantidade, "quantidade"),
            ValidacaoHelper.Obrigatorio(r.ValorUnitario, "valorUnitario"),
            relogio.GetUtcNow());

        await unidade.SalvarAsync(ct);
        return new ItemAdicionadoResponse(ItemResponse.De(item), ordem.ValorTotal);
    }

    /// <summary>
    /// Move a OS para um novo status, conforme as transições permitidas pelo domínio.
    /// </summary>
    /// <param name="id">Identificador da OS.</param>
    /// <param name="r">Status de destino. Obrigatório.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Detalhe da OS após a mudança de status.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando a OS não existe.</exception>
    /// <exception cref="ValidacaoException">Lançada quando o status não foi informado ou é inválido.</exception>
    /// <exception cref="RegraDeNegocioException">
    /// Lançada quando a transição não é permitida ou a OS não tem itens para entrar em execução.
    /// </exception>
    public async Task<OrdemDetalheResponse> AlterarStatusAsync(Guid id, AlterarStatusRequest r, CancellationToken ct)
    {
        var ordem = await BuscarAsync(id, ct);
        ordem.AvancarStatus(ValidacaoHelper.Obrigatorio(r.Status, "status"),
            relogio.GetUtcNow());
        await unidade.SalvarAsync(ct);
        return OrdemDetalheResponse.De(ordem);
    }

    /// <summary>
    /// Carrega a OS completa pelo identificador ou falha se ela não existir.
    /// </summary>
    /// <param name="id">Identificador da OS.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>A ordem de serviço com os agregados carregados.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando a OS não existe.</exception>
    private async Task<OrdemServico> BuscarAsync(Guid id, CancellationToken ct) =>
        await ordens.ObterCompletaAsync(id, ct) ?? throw new NaoEncontradoException("Ordem de serviço não encontrada.");
}
