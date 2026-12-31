using System.Net.Mail;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Xadrez.Servidor.Contas;

namespace Xadrez.Servidor.Email;

/// <summary>Seção "Site" da configuração.</summary>
public sealed class OpcoesDoSite
{
    /// <summary>Endereço público, usado nos links. Nunca vem do pedido, que o visitante controla.</summary>
    public string Endereco { get; set; } = "http://localhost:5173";

    /// <summary>E-mail de quem responde pelo site, mostrado na política de privacidade.</summary>
    public string? Contato { get; set; }
}

/// <summary>Mensagens com links de uso único para confirmar o e-mail e trocar a senha.</summary>
public sealed class MensagensDaConta(ICarteiro carteiro, OpcoesDoSite site, ILogger<MensagensDaConta> log) : IDisposable
{
    // Por destinatário, para ninguém usar o site para encher a caixa de outra pessoa.
    private readonly PartitionedRateLimiter<string> _limite = PartitionedRateLimiter.Create<string, string>(email =>
        RateLimitPartition.GetFixedWindowLimiter(email.ToUpperInvariant(),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));

    public static bool EnderecoValido(string? email) =>
        email is { Length: <= 254 } && MailAddress.TryCreate(email, out MailAddress? lido) && lido.Address == email
        && lido.Host.Contains('.');

    public async Task ConfirmarEmailAsync(UserManager<Usuario> usuarios, Usuario usuario, string email)
    {
        string codigo = await usuarios.GenerateChangeEmailTokenAsync(usuario, email);
        Enviar(email, "Confirme seu e-mail no Xadrez 3D", $"""
            Olá, {usuario.UserName}!

            Abra este link para confirmar seu e-mail:
            {Link("confirmar-email", ("usuario", usuario.Id), ("email", email), ("codigo", codigo))}

            Ele vale por 2 horas. Se você não pediu isto, ignore esta mensagem.
            """);
    }

    public async Task TrocarSenhaAsync(UserManager<Usuario> usuarios, Usuario usuario)
    {
        string codigo = await usuarios.GeneratePasswordResetTokenAsync(usuario);
        Enviar(usuario.Email!, "Nova senha no Xadrez 3D", $"""
            Olá, {usuario.UserName}!

            Abra este link para criar uma nova senha:
            {Link("redefinir-senha", ("usuario", usuario.Id), ("codigo", codigo))}

            Ele vale por 2 horas. Se você não pediu isto, ignore esta mensagem: sua senha continua a mesma.
            """);
    }

    // Depois do #, os dados não vão para o servidor nem para o histórico de outros sites.
    private string Link(string pagina, params (string Nome, string Valor)[] dados) =>
        $"{site.Endereco.TrimEnd('/')}/{pagina}#"
        + string.Join('&', dados.Select(d => $"{d.Nome}={Uri.EscapeDataString(d.Valor)}"));

    // Não espera o envio: a demora revelaria a quem pergunta se o e-mail tem conta.
    private void Enviar(string para, string assunto, string texto)
    {
        using RateLimitLease vaga = _limite.AttemptAcquire(para);
        if (!vaga.IsAcquired)
        {
            log.LogWarning("Limite de mensagens para o mesmo destinatário atingido");
            return;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                await carteiro.EnviarAsync(para, assunto, texto);
            }
            catch (Exception e)
            {
                log.LogError(e, "Falha ao enviar e-mail");
            }
        });
    }

    public void Dispose() => _limite.Dispose();
}
