using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Xadrez.Servidor.Email;

public interface ICarteiro
{
    /// <summary>Falso quando o site não tem como enviar e-mail; a interface esconde o que depende disso.</summary>
    bool Ativo { get; }

    Task EnviarAsync(string para, string assunto, string texto);
}

/// <summary>Seção "Email" da configuração.</summary>
public sealed class OpcoesDeEmail
{
    public string? Servidor { get; set; }
    public int Porta { get; set; } = 587;
    public string? Usuario { get; set; }
    public string? Senha { get; set; }
    public string Remetente { get; set; } = "";
}

public sealed class CarteiroSmtp(OpcoesDeEmail opcoes) : ICarteiro
{
    public bool Ativo => true;

    public async Task EnviarAsync(string para, string assunto, string texto)
    {
        var mensagem = new MimeMessage { Subject = assunto, Body = new TextPart("plain") { Text = texto } };
        mensagem.From.Add(new MailboxAddress("Xadrez 3D", opcoes.Remetente));
        mensagem.To.Add(MailboxAddress.Parse(para));

        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var smtp = new SmtpClient();
        // A 465 já começa cifrada; nas outras a conexão precisa passar para TLS ou falha.
        await smtp.ConnectAsync(opcoes.Servidor!, opcoes.Porta,
            opcoes.Porta == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, limite.Token);
        if (!string.IsNullOrEmpty(opcoes.Usuario))
        {
            await smtp.AuthenticateAsync(opcoes.Usuario, opcoes.Senha ?? "", limite.Token);
        }
        await smtp.SendAsync(new SendRequest(mensagem), limite.Token);
        await smtp.DisconnectAsync(quit: true, limite.Token);
    }
}

/// <summary>Em desenvolvimento, mostra a mensagem no terminal em vez de enviar.</summary>
public sealed class CarteiroDeDesenvolvimento(ILogger<CarteiroDeDesenvolvimento> log) : ICarteiro
{
    public bool Ativo => true;

    public Task EnviarAsync(string para, string assunto, string texto)
    {
        log.LogInformation("E-mail para {Para}: {Assunto}\n{Texto}", para, assunto, texto);
        return Task.CompletedTask;
    }
}

public sealed class CarteiroDesligado : ICarteiro
{
    public bool Ativo => false;

    public Task EnviarAsync(string para, string assunto, string texto) => Task.CompletedTask;
}
