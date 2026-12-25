using Oficina.Application.Dtos;
using Oficina.Application.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Application.Services;

/// <summary>
/// Caso de uso de veículos e equipamentos: listagem, consulta, cadastro, atualização e exclusão. Garante que
/// placa ou série sejam únicas, que o cliente exista e que bens com ordens não troquem de dono nem sejam excluídos.
/// </summary>
/// <param name="veiculos">Repositório de veículos/equipamentos.</param>
/// <param name="clientes">Repositório de clientes, usado para validar o dono do bem.</param>
/// <param name="unidade">Unidade de trabalho que grava as alterações.</param>
/// <param name="relogio">Fonte de tempo, usada para validar o ano do bem.</param>
public sealed class VeiculoService(IVeiculoRepository veiculos, IClienteRepository clientes,
    IUnidadeDeTrabalho unidade, TimeProvider relogio)
{
    /// <summary>
    /// Lista veículos/equipamentos paginados, com filtros opcionais por cliente e texto.
    /// </summary>
    /// <param name="clienteId">Id do cliente para filtrar; nulo para todos.</param>
    /// <param name="busca">Texto de busca; nulo para não filtrar.</param>
    /// <param name="pagina">Página pedida, a partir de 1; nulo vira 1.</param>
    /// <param name="tamanhoPagina">Tamanho da página, limitado entre 1 e 100; nulo vira 20.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de veículos/equipamentos no formato de resposta da API.</returns>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">Lançada quando o texto de busca contém caractere
    /// nulo.</exception>
    public Task<PaginaResponse<VeiculoResponse>> ListarAsync(Guid? clienteId, string? busca, int? pagina,
        int? tamanhoPagina, CancellationToken ct) =>
        PaginacaoHelper.ListarAsync(pagina, tamanhoPagina,
            (p, t) => veiculos.ListarAsync(clienteId, BuscaHelper.Validar(busca), p, t, ct), VeiculoResponse.De);

    /// <summary>
    /// Obtém um veículo/equipamento pelo identificador.
    /// </summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Dados do veículo/equipamento no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o veículo/equipamento não existe.</exception>
    public async Task<VeiculoResponse> ObterAsync(Guid id, CancellationToken ct) =>
        VeiculoResponse.De(await BuscarAsync(id, ct));

    /// <summary>
    /// Cadastra um veículo/equipamento para um cliente existente, com placa ou série única.
    /// </summary>
    /// <param name="r">Dados do bem: cliente, modelo, marca, placa ou série, ano e quilometragem.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O veículo/equipamento criado no formato de resposta da API.</returns>
    /// <exception cref="ValidacaoException">
    /// Lançada quando algum dado é inválido ou o cliente informado não existe (campo <c>clienteId</c>).
    /// </exception>
    /// <exception cref="ConflitoException">Lançada quando a placa ou série já está cadastrada.</exception>
    public async Task<VeiculoResponse> CriarAsync(VeiculoRequest r, CancellationToken ct)
    {
        var veiculo = new VeiculoEquipamento(r.ClienteId ?? Guid.Empty, r.Modelo, r.Marca, r.PlacaOuSerie, r.Ano,
            r.Quilometragem, relogio.GetUtcNow());
        await ValidarReferenciasAsync(veiculo, ct);
        veiculos.Adicionar(veiculo);
        await unidade.SalvarAsync(ct);
        return VeiculoResponse.De(veiculo);
    }

    /// <summary>
    /// Atualiza um veículo/equipamento. Se o dono mudar, a alteração só é aceita quando não há ordens vinculadas.
    /// </summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="r">Novos dados do bem.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O veículo/equipamento atualizado no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o veículo/equipamento não existe.</exception>
    /// <exception cref="ValidacaoException">Lançada quando algum dado é inválido ou o cliente não existe.</exception>
    /// <exception cref="ConflitoException">
    /// Lançada quando o bem tem ordens e troca de cliente, ou quando a placa/série já está em uso.
    /// </exception>
    public async Task<VeiculoResponse> AtualizarAsync(Guid id, VeiculoRequest r, CancellationToken ct)
    {
        var veiculo = await BuscarAsync(id, ct);
        var donoAnterior = veiculo.ClienteId;
        veiculo.Atualizar(r.ClienteId ?? Guid.Empty, r.Modelo, r.Marca, r.PlacaOuSerie, r.Ano, r.Quilometragem,
            relogio.GetUtcNow());

        if (veiculo.ClienteId != donoAnterior && await veiculos.PossuiOrdensAsync(id, ct))
            throw new ConflitoException("O veículo possui ordens de serviço e não pode mudar de cliente.");

        await ValidarReferenciasAsync(veiculo, ct);
        await unidade.SalvarAsync(ct);
        return VeiculoResponse.De(veiculo);
    }

    /// <summary>
    /// Exclui um veículo/equipamento que não possui ordens de serviço vinculadas.
    /// </summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando a exclusão é gravada.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o veículo/equipamento não existe.</exception>
    /// <exception cref="ConflitoException">Lançada quando o bem possui ordens de serviço vinculadas.</exception>
    public async Task ExcluirAsync(Guid id, CancellationToken ct)
    {
        var veiculo = await BuscarAsync(id, ct);
        if (await veiculos.PossuiOrdensAsync(id, ct))
            throw new ConflitoException("O veículo possui ordens de serviço e não pode ser excluído.");

        veiculos.Remover(veiculo);
        await unidade.SalvarAsync(ct);
    }

    /// <summary>
    /// Carrega o veículo/equipamento pelo identificador ou falha se ele não existir.
    /// </summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O veículo/equipamento encontrado.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o veículo/equipamento não existe.</exception>
    private async Task<VeiculoEquipamento> BuscarAsync(Guid id, CancellationToken ct) =>
        await veiculos.ObterAsync(id, ct) ?? throw new NaoEncontradoException("Veículo/equipamento não encontrado.");

    /// <summary>
    /// Confere que o cliente dono do bem existe e que a placa ou série não está em uso por outro bem.
    /// </summary>
    /// <param name="veiculo">Veículo/equipamento já alterado em memória, a ser conferido.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando as referências são válidas.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o cliente não existe.</exception>
    /// <exception cref="ConflitoException">Lançada quando a placa ou série já está cadastrada em outro bem.</exception>
    private async Task ValidarReferenciasAsync(VeiculoEquipamento veiculo, CancellationToken ct)
    {
        if (await clientes.ObterAsync(veiculo.ClienteId, ct) is null)
            throw new ValidacaoException("clienteId", "Cliente não encontrado.");
        if (await veiculos.PlacaEmUsoAsync(veiculo.PlacaOuSerie, veiculo.Id, ct))
            throw new ConflitoException("Já existe um veículo/equipamento com esta placa ou série.");
    }
}
