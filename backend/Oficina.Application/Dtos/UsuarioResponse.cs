using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Dados públicos de um usuário para a API (sem a senha ou o hash).</summary>
/// <param name="Id">Identificador do usuário.</param>
/// <param name="Nome">Nome do usuário.</param>
/// <param name="Login">Login do usuário.</param>
/// <param name="Perfil">Perfil de acesso do usuário.</param>
public sealed record UsuarioResponse(Guid Id, string Nome, string Login, PerfilUsuario Perfil);
