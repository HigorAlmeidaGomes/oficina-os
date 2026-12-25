using Microsoft.EntityFrameworkCore;
using Oficina.Adapters.Data;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Web.Infrastructure;

/// <summary>
/// Semeia o usuário inicial a partir da seção UsuarioInicial da configuração, na partida da aplicação. Não faz nada
/// se Login e Senha estiverem vazios.
/// </summary>
internal static class UsuarioInicial
{
    /// <summary>Tamanho mínimo, em caracteres, da senha do usuário inicial.</summary>
    private const int TamanhoMinimoSenha = 8;

    /// <summary>Cria o usuário de UsuarioInicial:* quando configurado e ainda inexistente.</summary>
    /// <param name="servicos">Provedor de serviços raiz, usado para criar um escopo próprio. Não nulo.</param>
    /// <param name="configuracao">Configuração da aplicação com a seção UsuarioInicial. Não nula.</param>
    /// <exception cref="InvalidOperationException">
    /// Quando Login ou Senha estão incompletos, a senha é curta demais ou o Perfil é inválido.
    /// </exception>
    public static async Task SemearAsync(IServiceProvider servicos, IConfiguration configuracao)
    {
        var secao = configuracao.GetSection("UsuarioInicial");
        var login = secao["Login"];
        var senha = secao["Senha"];

        if (string.IsNullOrWhiteSpace(login) && string.IsNullOrWhiteSpace(senha))
            return;
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(senha) || senha.Length < TamanhoMinimoSenha)
            throw new InvalidOperationException(
                $"Configuração UsuarioInicial incompleta: informe Login e Senha (mínimo de {TamanhoMinimoSenha} caracteres).");

        if (!Enum.TryParse<PerfilUsuario>(secao["Perfil"] ?? nameof(PerfilUsuario.Atendente), true, out var perfil))
            throw new InvalidOperationException("UsuarioInicial:Perfil deve ser Tecnico ou Atendente.");

        await using var escopo = servicos.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<OficinaDbContext>();
        var normalizado = Usuario.NormalizarLogin(login);

        if (await db.Usuarios.AnyAsync(u => u.Login == normalizado))
            return;

        var hash = escopo.ServiceProvider.GetRequiredService<IHashSenha>().Gerar(senha);
        db.Usuarios.Add(new Usuario(secao["Nome"] ?? "Administrador", normalizado, hash, perfil));
        await db.SaveChangesAsync();
    }
}
