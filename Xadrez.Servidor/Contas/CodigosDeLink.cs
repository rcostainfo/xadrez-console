using Microsoft.AspNetCore.Identity;

namespace Xadrez.Servidor.Contas;

/// <summary>
/// Códigos dos links enviados por e-mail. Incluem o e-mail atual da conta: quando ele muda, os links
/// anteriores deixam de valer, inclusive os que estão na caixa do endereço antigo.
/// </summary>
public static class CodigosDeLink
{
    private static string DeEmail(Usuario usuario, string? novo) => $"email:{usuario.NormalizedEmail}:{novo}";

    private static string DeSenha(Usuario usuario) => $"senha:{usuario.NormalizedEmail}";

    public static Task<string> CriarParaEmailAsync(this UserManager<Usuario> usuarios, Usuario usuario, string novo) =>
        usuarios.GenerateUserTokenAsync(usuario, TokenOptions.DefaultProvider, DeEmail(usuario, novo));

    public static Task<bool> ConferirEmailAsync(this UserManager<Usuario> usuarios, Usuario usuario, string? novo, string? codigo) =>
        usuarios.VerifyUserTokenAsync(usuario, TokenOptions.DefaultProvider, DeEmail(usuario, novo), codigo ?? "");

    public static Task<string> CriarParaSenhaAsync(this UserManager<Usuario> usuarios, Usuario usuario) =>
        usuarios.GenerateUserTokenAsync(usuario, TokenOptions.DefaultProvider, DeSenha(usuario));

    public static Task<bool> ConferirSenhaAsync(this UserManager<Usuario> usuarios, Usuario usuario, string? codigo) =>
        usuarios.VerifyUserTokenAsync(usuario, TokenOptions.DefaultProvider, DeSenha(usuario), codigo ?? "");
}
