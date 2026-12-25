using Oficina.Domain.Enums;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Agregado raiz da ordem de serviço. Concentra o ciclo de vida (<see cref="StatusOS"/>), os itens lançados,
/// o checklist e as fotos de evidência, e aplica as regras de transição de status.
/// </summary>
public class OrdemServico
{
    /// <summary>Mapa das transições de status permitidas. Estados finais têm lista vazia.</summary>
    private static readonly IReadOnlyDictionary<StatusOS, StatusOS[]> Transicoes = new Dictionary<StatusOS, StatusOS[]>
    {
        [StatusOS.Aberta] = [StatusOS.EmDiagnostico, StatusOS.Cancelada],
        [StatusOS.EmDiagnostico] = [StatusOS.AguardandoAprovacao, StatusOS.Cancelada],
        [StatusOS.AguardandoAprovacao] = [StatusOS.EmExecucao, StatusOS.Cancelada],
        [StatusOS.EmExecucao] = [StatusOS.Concluida, StatusOS.Cancelada],
        [StatusOS.Concluida] = [StatusOS.Entregue],
        [StatusOS.Entregue] = [],
        [StatusOS.Cancelada] = []
    };

    /// <summary>Itens lançados na OS (peças e serviços).</summary>
    private readonly List<ItemOS> _itens = [];

    /// <summary>Itens do checklist da OS.</summary>
    private readonly List<ChecklistItem> _checklist = [];

    /// <summary>Fotos de evidência da OS.</summary>
    private readonly List<FotoEvidencia> _fotos = [];

    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private OrdemServico() { }

    /// <summary>
    /// Abre uma nova ordem de serviço em status <see cref="StatusOS.Aberta"/>, garantindo que o veículo/equipamento
    /// pertence ao cliente informado.
    /// </summary>
    /// <param name="clienteId">Id do cliente que solicita o serviço. Não pode ser vazio.</param>
    /// <param name="veiculo">Veículo/equipamento a ser atendido. Não pode ser nulo e deve pertencer ao cliente.</param>
    /// <param name="relatoCliente">Relato do cliente sobre o problema. Obrigatório, até 2000 caracteres.</param>
    /// <param name="previsaoEntrega">Previsão de entrega opcional; é convertida para UTC. Nulo quando não
    /// definida.</param>
    /// <param name="agora">Instante de abertura, usado em <see cref="CriadoEm"/> e <see cref="AtualizadoEm"/>.</param>
    /// <exception cref="ArgumentNullException">Lançada quando <paramref name="veiculo"/> é nulo.</exception>
    /// <exception cref="ValidacaoException">
    /// Lançada quando o cliente é inválido, o relato é inválido ou o veículo não pertence ao cliente informado.
    /// </exception>
    public OrdemServico(Guid clienteId, VeiculoEquipamento veiculo, string? relatoCliente,
        DateTimeOffset? previsaoEntrega, DateTimeOffset agora)
    {
        ArgumentNullException.ThrowIfNull(veiculo);
        ValidacaoHelper.Identificador(clienteId, "clienteId");

        if (veiculo.ClienteId != clienteId)
            throw new ValidacaoException("veiculoId", "O veículo/equipamento não pertence ao cliente informado.");

        ClienteId = clienteId;
        VeiculoId = veiculo.Id;
        RelatoCliente = ValidacaoHelper.Texto(relatoCliente, "relatoCliente", 2000);
        PrevisaoEntrega = previsaoEntrega?.ToUniversalTime();
        CriadoEm = agora;
        AtualizadoEm = agora;
    }

    /// <summary>Identificador único da OS (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Número sequencial legível da OS, atribuído pela persistência.</summary>
    public int NumeroSequencial { get; private set; }

    /// <summary>Id do cliente dono da OS.</summary>
    public Guid ClienteId { get; private set; }

    /// <summary>Id do veículo/equipamento atendido.</summary>
    public Guid VeiculoId { get; private set; }

    /// <summary>Status atual do ciclo de vida da OS. Começa em <see cref="StatusOS.Aberta"/>.</summary>
    public StatusOS Status { get; private set; } = StatusOS.Aberta;

    /// <summary>Relato do cliente sobre o problema.</summary>
    public string RelatoCliente { get; private set; } = null!;

    /// <summary>Diagnóstico técnico; nulo enquanto não informado.</summary>
    public string? DiagnosticoTecnico { get; private set; }

    /// <summary>Previsão de entrega em UTC; nulo quando não definida.</summary>
    public DateTimeOffset? PrevisaoEntrega { get; private set; }

    /// <summary>Instante de abertura da OS.</summary>
    public DateTimeOffset CriadoEm { get; private set; }

    /// <summary>Instante da última alteração. Também serve à concorrência otimista.</summary>
    public DateTimeOffset AtualizadoEm { get; private set; }

    /// <summary>Cliente dono da OS, carregado pela persistência quando necessário.</summary>
    public Cliente? Cliente { get; private set; }

    /// <summary>Veículo/equipamento atendido, carregado pela persistência quando necessário.</summary>
    public VeiculoEquipamento? Veiculo { get; private set; }

    /// <summary>Itens lançados na OS, somente leitura.</summary>
    public IReadOnlyCollection<ItemOS> Itens => _itens.AsReadOnly();

    /// <summary>Itens do checklist da OS, somente leitura.</summary>
    public IReadOnlyCollection<ChecklistItem> Checklist => _checklist.AsReadOnly();

    /// <summary>Fotos de evidência da OS, somente leitura.</summary>
    public IReadOnlyCollection<FotoEvidencia> Fotos => _fotos.AsReadOnly();

    /// <summary>Soma dos subtotais de todos os itens lançados.</summary>
    public decimal ValorTotal => _itens.Sum(i => i.Subtotal);

    /// <summary>Transições que <see cref="AvancarStatus"/> aceita neste momento.</summary>
    /// <remarks>A transição para <see cref="StatusOS.EmExecucao"/> só aparece quando há ao menos um item
    /// lançado.</remarks>
    public IReadOnlyList<StatusOS> ProximosStatus =>
        Transicoes[Status].Where(s => s != StatusOS.EmExecucao || _itens.Count > 0).ToArray();

    /// <summary>Indica se a OS está em estado encerrado (concluída, entregue ou cancelada).</summary>
    private bool Encerrada => Status is StatusOS.Concluida or StatusOS.Entregue or StatusOS.Cancelada;

    /// <summary>
    /// Lança um novo item (peça ou serviço) na OS, desde que ela não esteja encerrada.
    /// </summary>
    /// <param name="tipo">Natureza do item: peça ou mão de obra.</param>
    /// <param name="descricao">Descrição do item. Obrigatória, até 200 caracteres.</param>
    /// <param name="quantidade">Quantidade maior que zero, com até 3 casas decimais.</param>
    /// <param name="valorUnitario">Valor unitário não negativo, com até 2 casas decimais.</param>
    /// <param name="agora">Instante da alteração, gravado em <see cref="AtualizadoEm"/>.</param>
    /// <returns>O item recém-criado e adicionado à OS.</returns>
    /// <exception cref="RegraDeNegocioException">Lançada quando a OS já está encerrada.</exception>
    /// <exception cref="ValidacaoException">Lançada quando os dados do item são inválidos.</exception>
    public ItemOS AdicionarItem(TipoItem tipo, string? descricao, decimal quantidade, decimal valorUnitario,
        DateTimeOffset agora)
    {
        if (Encerrada)
            throw new RegraDeNegocioException("Não é possível alterar itens de uma OS encerrada.");

        var item = new ItemOS(Id, tipo, descricao, quantidade, valorUnitario);
        _itens.Add(item);
        // Atualiza a própria OS para que a concorrência otimista enxergue a inclusão.
        AtualizadoEm = agora;
        return item;
    }

    /// <summary>
    /// Atualiza o relato, o diagnóstico e a previsão de entrega da OS, desde que ela não esteja encerrada.
    /// </summary>
    /// <param name="relatoCliente">Novo relato do cliente. Obrigatório, até 2000 caracteres.</param>
    /// <param name="diagnosticoTecnico">Diagnóstico técnico opcional, até 4000 caracteres; vazio vira nulo.</param>
    /// <param name="previsaoEntrega">Nova previsão de entrega, convertida para UTC; nulo para remover.</param>
    /// <param name="agora">Instante da alteração, gravado em <see cref="AtualizadoEm"/>.</param>
    /// <exception cref="RegraDeNegocioException">Lançada quando a OS já está encerrada.</exception>
    /// <exception cref="ValidacaoException">Lançada quando o relato ou o diagnóstico são inválidos.</exception>
    public void AtualizarDados(string? relatoCliente, string? diagnosticoTecnico, DateTimeOffset? previsaoEntrega,
        DateTimeOffset agora)
    {
        if (Encerrada)
            throw new RegraDeNegocioException("Não é possível alterar uma OS encerrada.");

        var relato = ValidacaoHelper.Texto(relatoCliente, "relatoCliente", 2000);
        var diagnostico = ValidacaoHelper.TextoOpcional(diagnosticoTecnico, "diagnosticoTecnico", 4000);

        RelatoCliente = relato;
        DiagnosticoTecnico = diagnostico;
        PrevisaoEntrega = previsaoEntrega?.ToUniversalTime();
        AtualizadoEm = agora;
    }

    /// <summary>
    /// Move a OS para um novo status, desde que a transição esteja no mapa de transições e, para
    /// <see cref="StatusOS.EmExecucao"/>, exista ao menos um item lançado.
    /// </summary>
    /// <param name="novoStatus">Status de destino. Deve ser um valor válido do enum.</param>
    /// <param name="agora">Instante da mudança, gravado em <see cref="AtualizadoEm"/>.</param>
    /// <exception cref="ValidacaoException">Lançada quando <paramref name="novoStatus"/> não é um valor do
    /// enum.</exception>
    /// <exception cref="RegraDeNegocioException">
    /// Lançada quando a transição não é permitida a partir do status atual ou quando a OS não tem itens para
    /// entrar em execução.
    /// </exception>
    public void AvancarStatus(StatusOS novoStatus, DateTimeOffset agora)
    {
        ValidacaoHelper.Enumerado(novoStatus, "status");

        if (!Transicoes[Status].Contains(novoStatus))
            throw new RegraDeNegocioException($"Transição de {Status} para {novoStatus} não é permitida.");
        if (novoStatus == StatusOS.EmExecucao && _itens.Count == 0)
            throw new RegraDeNegocioException("Adicione ao menos uma peça ou serviço antes de executar.");

        Status = novoStatus;
        AtualizadoEm = agora;
    }
}
