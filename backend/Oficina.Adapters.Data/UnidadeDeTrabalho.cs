using Microsoft.EntityFrameworkCore;
using Npgsql;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data;

/// <summary>
/// Unidade de trabalho sobre o OficinaDbContext. Salva as alterações traduzindo conflitos de concorrência e
/// violações de banco em ConflitoException, e executa operações dentro de transação.
/// </summary>
/// <param name="db">Contexto EF Core usado para salvar e abrir transações. Não nulo.</param>
public sealed class UnidadeDeTrabalho(OficinaDbContext db) : IUnidadeDeTrabalho
{
    /// <summary>
    /// Persiste as alterações pendentes do contexto. Traduz conflitos de concorrência otimista, chave única
    /// duplicada e violação de chave estrangeira (PostgreSQL) em ConflitoException com mensagem para o usuário.
    /// </summary>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <exception cref="ConflitoException">
    /// Quando a linha foi alterada por outra operação, há chave única duplicada ou o registro está vinculado a
    /// outros.
    /// </exception>
    public async Task SalvarAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflitoException("O registro foi alterado por outra operação. Recarregue e tente novamente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflitoException("Já existe um registro com estes dados.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ConflitoException("A operação conflita com registros vinculados.");
        }
    }

    /// <summary>
    /// Executa a operação dentro de uma transação. Confirma (commit) se a operação concluir; se ela lançar exceção,
    /// a transação não é confirmada.
    /// </summary>
    /// <typeparam name="T">Tipo do resultado produzido pela operação.</typeparam>
    /// <param name="operacao">Operação assíncrona a executar dentro da transação. Não nula.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Resultado devolvido pela operação, depois de confirmada a transação.</returns>
    public async Task<T> EmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken ct)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(ct);
        var resultado = await operacao();
        await transacao.CommitAsync(ct);
        return resultado;
    }
}
