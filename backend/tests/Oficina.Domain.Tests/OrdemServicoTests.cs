using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Exceptions;

namespace Oficina.Domain.Tests;

/// <summary>
/// Testes da entidade OrdemServico: matriz de transições de status, regras de itens, bloqueio de ordem encerrada,
/// veículo de outro cliente e previsão de entrega.
/// </summary>
public class OrdemServicoTests
{
    /// <summary>Instante fixo usado nos testes, para que os resultados não dependam do relógio.</summary>
    private static readonly DateTimeOffset Agora = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Transições de status permitidas pelo domínio. Qualquer outro par de status deve ser recusado.</summary>
    private static readonly HashSet<(StatusOS, StatusOS)> Permitidas =
    [
        (StatusOS.Aberta, StatusOS.EmDiagnostico),
        (StatusOS.Aberta, StatusOS.Cancelada),
        (StatusOS.EmDiagnostico, StatusOS.AguardandoAprovacao),
        (StatusOS.EmDiagnostico, StatusOS.Cancelada),
        (StatusOS.AguardandoAprovacao, StatusOS.EmExecucao),
        (StatusOS.AguardandoAprovacao, StatusOS.Cancelada),
        (StatusOS.EmExecucao, StatusOS.Concluida),
        (StatusOS.EmExecucao, StatusOS.Cancelada),
        (StatusOS.Concluida, StatusOS.Entregue)
    ];

    /// <summary>Gera todas as combinações de status atual e status de destino para a matriz de transições.</summary>
    /// <returns>TheoryData com cada par possível de StatusOS.</returns>
    public static TheoryData<StatusOS, StatusOS> Matriz()
    {
        var dados = new TheoryData<StatusOS, StatusOS>();
        foreach (var de in Enum.GetValues<StatusOS>())
            foreach (var para in Enum.GetValues<StatusOS>())
                dados.Add(de, para);
        return dados;
    }

    /// <summary>Cria uma ordem nova, recém aberta, para um veículo de um cliente. Usada como base dos testes.</summary>
    /// <returns>Ordem de serviço no status inicial.</returns>
    private static OrdemServico NovaOrdem()
    {
        var clienteId = Guid.NewGuid();
        var veiculo = new VeiculoEquipamento(clienteId, "Gol", "VW", "abc-1d23", 2020, 1000, Agora);
        return new OrdemServico(clienteId, veiculo, "Barulho no motor", null, Agora);
    }

    /// <summary>
    /// Leva uma ordem nova até o status informado, avançando pelas transições válidas e adicionando um item antes
    /// de EmExecucao. Cancelada é alcançada diretamente.
    /// </summary>
    /// <param name="status">Status desejado para a ordem.</param>
    /// <returns>Ordem de serviço no status solicitado.</returns>
    private static OrdemServico OrdemEm(StatusOS status)
    {
        var ordem = NovaOrdem();
        if (status == StatusOS.Cancelada)
        {
            ordem.AvancarStatus(StatusOS.Cancelada, Agora);
            return ordem;
        }

        for (var s = StatusOS.EmDiagnostico; s <= status; s++)
        {
            if (s == StatusOS.EmExecucao)
                ordem.AdicionarItem(TipoItem.Peca, "Filtro", 1, 10, Agora);
            ordem.AvancarStatus(s, Agora);
        }

        return ordem;
    }

    /// <summary>
    /// Para cada par (de, para), uma transição permitida deve ser aceita e alterar o status. Uma transição proibida
    /// deve ser recusada com RegraDeNegocioException e manter o status anterior. Quando necessário, um item é
    /// adicionado para que a execução seja possível.
    /// </summary>
    /// <param name="de">Status atual da ordem.</param>
    /// <param name="para">Status de destino pretendido.</param>
    [Theory]
    [MemberData(nameof(Matriz))]
    public void Matriz_de_transicao(StatusOS de, StatusOS para)
    {
        var ordem = OrdemEm(de);
        if (ordem.Itens.Count == 0 && de is not (StatusOS.Concluida or StatusOS.Entregue or StatusOS.Cancelada))
            ordem.AdicionarItem(TipoItem.Peca, "Filtro", 1, 10, Agora);

        if (Permitidas.Contains((de, para)))
        {
            Assert.Contains(para, ordem.ProximosStatus);
            ordem.AvancarStatus(para, Agora);
            Assert.Equal(para, ordem.Status);
        }
        else
        {
            Assert.DoesNotContain(para, ordem.ProximosStatus);
            Assert.Throws<RegraDeNegocioException>(() => ordem.AvancarStatus(para, Agora));
            Assert.Equal(de, ordem.Status);
        }
    }

    /// <summary>
    /// Ordem aguardando aprovação sem itens só pode ser cancelada. Avançar para EmExecucao sem itens deve lançar
    /// RegraDeNegocioException.
    /// </summary>
    [Fact]
    public void Execucao_exige_item()
    {
        var ordem = OrdemEm(StatusOS.AguardandoAprovacao);

        Assert.Equal([StatusOS.Cancelada], ordem.ProximosStatus);
        Assert.Throws<RegraDeNegocioException>(() => ordem.AvancarStatus(StatusOS.EmExecucao, Agora));
    }

    /// <summary>Um valor de StatusOS fora da enumeração (99) deve ser recusado com ValidacaoException.</summary>
    [Fact]
    public void Status_fora_do_enum_e_invalido() =>
        Assert.Throws<ValidacaoException>(() => NovaOrdem().AvancarStatus((StatusOS)99, Agora));

    /// <summary>
    /// O valor total é a soma dos subtotais arredondados de cada item: 3,5 × 39,99 vira 139,97 e o total final é
    /// 219,97.
    /// </summary>
    [Fact]
    public void Total_soma_subtotais_arredondados()
    {
        var ordem = NovaOrdem();
        ordem.AdicionarItem(TipoItem.Peca, "Oleo", 3.5m, 39.99m, Agora);    // 139,965 -> 139,97
        ordem.AdicionarItem(TipoItem.MaoDeObra, "Troca", 1, 80m, Agora);
        ordem.AdicionarItem(TipoItem.MaoDeObra, "Cortesia", 1, 0m, Agora);

        Assert.Equal(219.97m, ordem.ValorTotal);
    }

    /// <summary>
    /// Item com descrição vazia, quantidade fora do intervalo permitido, valor negativo, valor com mais de duas
    /// casas ou valor acima do limite deve ser recusado com ValidacaoException e não ser adicionado à ordem.
    /// </summary>
    /// <param name="descricao">Descrição do item. Vazia ou só espaços é inválida.</param>
    /// <param name="quantidade">Quantidade do item, como número de ponto flutuante usado no teste.</param>
    /// <param name="valor">Valor unitário do item, como número de ponto flutuante usado no teste.</param>
    [Theory]
    [InlineData("", 1, 1)]
    [InlineData("  ", 1, 1)]
    [InlineData("Peça", 0, 1)]
    [InlineData("Peça", -1, 1)]
    [InlineData("Peça", 1.0001, 1)]
    [InlineData("Peça", 1000000, 1)]
    [InlineData("Peça", 1, -0.01)]
    [InlineData("Peça", 1, 1.001)]
    [InlineData("Peça", 1, 10000000)]
    public void Item_invalido(string descricao, double quantidade, double valor)
    {
        var ordem = NovaOrdem();

        Assert.Throws<ValidacaoException>(() =>
            ordem.AdicionarItem(TipoItem.Peca, descricao, (decimal)quantidade, (decimal)valor, Agora));
        Assert.Empty(ordem.Itens);
    }

    /// <summary>
    /// Ordem em status final (Concluida, Entregue ou Cancelada) não aceita novos itens nem alteração de dados;
    /// ambas as operações devem lançar RegraDeNegocioException.
    /// </summary>
    /// <param name="status">Status final da ordem.</param>
    [Theory]
    [InlineData(StatusOS.Concluida)]
    [InlineData(StatusOS.Entregue)]
    [InlineData(StatusOS.Cancelada)]
    public void Ordem_encerrada_nao_muda(StatusOS status)
    {
        var ordem = OrdemEm(status);

        Assert.Throws<RegraDeNegocioException>(() => ordem.AdicionarItem(TipoItem.Peca, "X", 1, 1, Agora));
        Assert.Throws<RegraDeNegocioException>(() => ordem.AtualizarDados("novo", null, null, Agora));
    }

    /// <summary>
    /// Abrir ordem com um cliente diferente do dono do veículo deve ser recusado com ValidacaoException.
    /// </summary>
    [Fact]
    public void Veiculo_de_outro_cliente_e_recusado()
    {
        var veiculo = new VeiculoEquipamento(Guid.NewGuid(), "Gol", "VW", "ABC1D23", null, null, Agora);

        Assert.Throws<ValidacaoException>(() => new OrdemServico(Guid.NewGuid(), veiculo, "relato", null, Agora));
    }

    /// <summary>
    /// Relato em branco deve ser recusado com ValidacaoException. A previsão de entrega informada com fuso -03:00
    /// deve ser convertida para UTC: 9h em -03:00 vira 12h em UTC.
    /// </summary>
    [Fact]
    public void Relato_e_obrigatorio_e_previsao_vai_para_utc()
    {
        var clienteId = Guid.NewGuid();
        var veiculo = new VeiculoEquipamento(clienteId, "Gol", "VW", "ABC1D23", null, null, Agora);

        Assert.Throws<ValidacaoException>(() => new OrdemServico(clienteId, veiculo, " ", null, Agora));

        var ordem = new OrdemServico(clienteId, veiculo, "relato",
            new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.FromHours(-3)), Agora);
        Assert.Equal(TimeSpan.Zero, ordem.PrevisaoEntrega!.Value.Offset);
        Assert.Equal(12, ordem.PrevisaoEntrega.Value.Hour);
    }
}
