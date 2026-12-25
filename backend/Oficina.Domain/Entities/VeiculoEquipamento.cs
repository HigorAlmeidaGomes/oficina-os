using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Veículo ou equipamento de um cliente, identificado por placa ou número de série.
/// </summary>
public class VeiculoEquipamento
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private VeiculoEquipamento() { }

    /// <summary>
    /// Cria um veículo/equipamento validando todos os dados por meio de <see cref="Atualizar"/>.
    /// </summary>
    /// <param name="clienteId">Id do cliente dono do bem. Não pode ser vazio.</param>
    /// <param name="modelo">Modelo do veículo/equipamento. Obrigatório, até 100 caracteres.</param>
    /// <param name="marca">Marca do veículo/equipamento. Obrigatória, até 100 caracteres.</param>
    /// <param name="placaOuSerie">Placa ou número de série. Obrigatória, até 50 caracteres.</param>
    /// <param name="ano">Ano de fabricação entre 1900 e o ano atual + 1; nulo quando não informado.</param>
    /// <param name="quilometragem">Quilometragem não negativa; nulo quando não informada.</param>
    /// <param name="agora">Instante de referência para a validação do ano.</param>
    /// <exception cref="ValidacaoException">Lançada quando algum campo é inválido.</exception>
    public VeiculoEquipamento(Guid clienteId, string? modelo, string? marca, string? placaOuSerie, int? ano,
        int? quilometragem, DateTimeOffset agora)
    {
        Atualizar(clienteId, modelo, marca, placaOuSerie, ano, quilometragem, agora);
    }

    /// <summary>Identificador único do veículo/equipamento (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Id do cliente dono do veículo/equipamento.</summary>
    public Guid ClienteId { get; private set; }

    /// <summary>Modelo do veículo/equipamento.</summary>
    public string Modelo { get; private set; } = null!;

    /// <summary>Marca do veículo/equipamento.</summary>
    public string Marca { get; private set; } = null!;

    /// <summary>Placa ou número de série já normalizado (ver <see cref="NormalizarPlacaOuSerie"/>).</summary>
    public string PlacaOuSerie { get; private set; } = null!;

    /// <summary>Ano de fabricação; nulo quando não informado.</summary>
    public int? Ano { get; private set; }

    /// <summary>Quilometragem atual; nulo quando não informada.</summary>
    public int? Quilometragem { get; private set; }

    /// <summary>
    /// Atualiza os dados do veículo/equipamento. Todas as validações ocorrem antes da alteração dos campos.
    /// </summary>
    /// <param name="clienteId">Id do cliente dono do bem. Não pode ser vazio.</param>
    /// <param name="modelo">Modelo. Obrigatório, até 100 caracteres.</param>
    /// <param name="marca">Marca. Obrigatória, até 100 caracteres.</param>
    /// <param name="placaOuSerie">Placa ou número de série. Obrigatória, até 50 caracteres; após normalização
    /// não pode ficar vazia.</param>
    /// <param name="ano">Ano entre 1900 e o ano de <paramref name="agora"/> + 1; nulo quando não informado.</param>
    /// <param name="quilometragem">Quilometragem não negativa; nulo quando não informada.</param>
    /// <param name="agora">Instante de referência para a validação do ano.</param>
    /// <exception cref="ValidacaoException">Lançada quando algum campo é inválido.</exception>
    public void Atualizar(Guid clienteId, string? modelo, string? marca, string? placaOuSerie, int? ano,
        int? quilometragem, DateTimeOffset agora)
    {
        ValidacaoHelper.Identificador(clienteId, "clienteId");
        var novoModelo = ValidacaoHelper.Texto(modelo, "modelo", 100);
        var novaMarca = ValidacaoHelper.Texto(marca, "marca", 100);
        var novaPlaca = NormalizarPlacaOuSerie(ValidacaoHelper.Texto(placaOuSerie, "placaOuSerie", 50));

        if (novaPlaca.Length == 0)
            throw new ValidacaoException("placaOuSerie", "Placa ou número de série inválido.");
        if (ano is { } a && (a < 1900 || a > agora.Year + 1))
            throw new ValidacaoException("ano", "Ano inválido.");
        if (quilometragem < 0)
            throw new ValidacaoException("quilometragem", "A quilometragem não pode ser negativa.");

        ClienteId = clienteId;
        Modelo = novoModelo;
        Marca = novaMarca;
        PlacaOuSerie = novaPlaca;
        Ano = ano;
        Quilometragem = quilometragem;
    }

    /// <summary>Maiúsculas, sem espaços nem hífens, para busca e unicidade.</summary>
    /// <param name="valor">Placa ou número de série informado. Não pode ser nulo.</param>
    /// <returns>Valor sem espaços em branco nem hífens, em maiúsculas (pode ser vazio).</returns>
    public static string NormalizarPlacaOuSerie(string valor) =>
        new(valor.Where(c => !char.IsWhiteSpace(c) && c != '-').Select(char.ToUpperInvariant).ToArray());
}
