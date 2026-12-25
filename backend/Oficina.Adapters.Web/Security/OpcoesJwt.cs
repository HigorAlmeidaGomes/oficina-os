namespace Oficina.Adapters.Web.Security;

/// <summary>Opções de emissão e validação dos tokens JWT, lidas da seção Jwt da configuração.</summary>
public sealed class OpcoesJwt
{
    /// <summary>Tamanho mínimo, em bytes UTF-8, da chave de assinatura Jwt:Chave.</summary>
    public const int TamanhoMinimoChave = 32;

    /// <summary>
    /// Segredo HMAC-SHA256 usado para assinar os tokens. Obrigatório, com no mínimo 32 bytes; deve vir de
    /// user-secrets ou de variável de ambiente.
    /// </summary>
    public string Chave { get; set; } = string.Empty;
    /// <summary>Emissor (iss) gravado nos tokens e exigido na validação. Padrão: oficina-os.</summary>
    public string Emissor { get; set; } = "oficina-os";
    /// <summary>Audiência (aud) gravada nos tokens e exigida na validação. Padrão: oficina-os-app.</summary>
    public string Audiencia { get; set; } = "oficina-os-app";
    /// <summary>Validade, em minutos, do token de acesso. Padrão: 15.</summary>
    public int MinutosAcesso { get; set; } = 15;
    /// <summary>Validade, em dias, do refresh token. Padrão: 7.</summary>
    public int DiasRefresh { get; set; } = 7;
}
