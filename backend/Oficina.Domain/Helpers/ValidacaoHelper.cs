using Oficina.Domain.Exceptions;

namespace Oficina.Domain.Helpers;

/// <summary>Validações de entrada; todas lançam <see cref="ValidacaoException"/> com o nome do campo.</summary>
public static class ValidacaoHelper
{
    /// <summary>
    /// Valida um texto obrigatório: não pode ser vazio ou só espaços, não pode conter caractere nulo e
    /// deve respeitar o tamanho máximo. O valor é retornado sem espaços nas extremidades.
    /// </summary>
    /// <param name="valor">Texto informado; nulo, vazio ou só espaços são rejeitados.</param>
    /// <param name="campo">Nome do campo, usado na mensagem e em <see cref="ValidacaoException.Campo"/>.</param>
    /// <param name="maximo">Quantidade máxima de caracteres, após o corte dos espaços.</param>
    /// <returns>O texto sem espaços nas extremidades.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o campo está vazio, contém caractere nulo ou excede o
    /// tamanho máximo.</exception>
    public static string Texto(string? valor, string campo, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw CampoObrigatorio(campo);

        return Conferir(valor.Trim(), campo, maximo);
    }

    /// <summary>
    /// Valida um texto opcional. Valor nulo ou só com espaços vira nulo; caso contrário, aplica as mesmas
    /// regras de <see cref="Texto"/>.
    /// </summary>
    /// <param name="valor">Texto informado; pode ser nulo.</param>
    /// <param name="campo">Nome do campo, usado nas mensagens de erro.</param>
    /// <param name="maximo">Quantidade máxima de caracteres, após o corte dos espaços.</param>
    /// <returns>O texto sem espaços nas extremidades, ou nulo quando não há conteúdo.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o texto contém caractere nulo ou excede o tamanho
    /// máximo.</exception>
    public static string? TextoOpcional(string? valor, string campo, int maximo) =>
        string.IsNullOrWhiteSpace(valor) ? null : Conferir(valor.Trim(), campo, maximo);

    /// <summary>
    /// Confere se o valor é um membro definido do enum informado.
    /// </summary>
    /// <typeparam name="TEnum">Tipo enum a ser validado.</typeparam>
    /// <param name="valor">Valor a ser conferido; valores fora da lista definida são rejeitados.</param>
    /// <param name="campo">Nome do campo, usado na mensagem de erro.</param>
    /// <returns>O próprio <paramref name="valor"/>, quando válido.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o valor não é um membro definido do enum.</exception>
    public static TEnum Enumerado<TEnum>(TEnum valor, string campo) where TEnum : struct, Enum =>
        Enum.IsDefined(valor) ? valor : throw new ValidacaoException(campo, $"Valor inválido para '{campo}'.");

    /// <summary>
    /// Confere se o identificador foi informado, isto é, se é diferente de <see cref="Guid.Empty"/>.
    /// </summary>
    /// <param name="valor">Identificador a ser conferido.</param>
    /// <param name="campo">Nome do campo, usado na mensagem de erro.</param>
    /// <returns>O próprio <paramref name="valor"/>, quando diferente de vazio.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o identificador é <see cref="Guid.Empty"/>.</exception>
    public static Guid Identificador(Guid valor, string campo) =>
        valor != Guid.Empty ? valor : throw CampoObrigatorio(campo);

    /// <summary>
    /// Exige um valor de tipo struct anulável já preenchido.
    /// </summary>
    /// <typeparam name="T">Tipo de valor (struct) contido no nullable.</typeparam>
    /// <param name="valor">Valor anulável a ser conferido.</param>
    /// <param name="campo">Nome do campo, usado na mensagem de erro.</param>
    /// <returns>O valor contido em <paramref name="valor"/>.</returns>
    /// <exception cref="ValidacaoException">Lançada quando <paramref name="valor"/> é nulo.</exception>
    public static T Obrigatorio<T>(T? valor, string campo) where T : struct =>
        valor ?? throw CampoObrigatorio(campo);

    /// <summary>
    /// Monta a exceção padrão de campo obrigatório ausente.
    /// </summary>
    /// <param name="campo">Nome do campo ausente.</param>
    /// <returns>Exceção de validação pronta para ser lançada.</returns>
    private static ValidacaoException CampoObrigatorio(string campo) =>
        new(campo, $"O campo '{campo}' é obrigatório.");

    /// <summary>
    /// Confere caractere nulo e tamanho máximo de um texto já sem espaços nas extremidades.
    /// </summary>
    /// <param name="valor">Texto já aparado.</param>
    /// <param name="campo">Nome do campo, usado nas mensagens de erro.</param>
    /// <param name="maximo">Quantidade máxima de caracteres permitida.</param>
    /// <returns>O próprio <paramref name="valor"/>, quando válido.</returns>
    /// <exception cref="ValidacaoException">Lançada quando contém caractere nulo ou excede o tamanho
    /// máximo.</exception>
    private static string Conferir(string valor, string campo, int maximo)
    {
        if (valor.ContemCaractereNulo())
            throw new ValidacaoException(campo, $"O campo '{campo}' contém caracteres inválidos.");

        return valor.Length <= maximo
            ? valor
            : throw new ValidacaoException(campo, $"O campo '{campo}' aceita no máximo {maximo} caracteres.");
    }
}
