using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xadrez.Core;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Email;
using Xadrez.Servidor.Limites;

namespace Xadrez.Servidor.Contas;

/// <param name="Email">Opcional; só serve para recuperar a senha.</param>
public sealed record NovaConta(string? Nome, string? Senha, string? Email);

public sealed record Credenciais(string? Nome, string? Senha);
public sealed record TrocaDeEmail(string? Email, string? Senha);
public sealed record EmailConfirmado(string? Usuario, string? Email, string? Codigo);
public sealed record SenhaEsquecida(string? Email);
public sealed record SenhaRedefinida(string? Usuario, string? Codigo, string? Senha);
public sealed record TrocaDeSenha(string? Atual, string? Nova);
public sealed record Exclusao(string? Senha);

/// <param name="Suspensao">Motivo, se a conta estiver suspensa.</param>
public sealed record Eu(string Nome, string? Email, bool Moderador, string? Suspensao)
{
    public static Eu De(Usuario u) => new(u.UserName!, u.Email, u.Moderador, u.MotivoDaSuspensao);
}

public static class ContasEndpoints
{
    private const string LinkInvalido = "Este link não vale mais. Peça outro.";

    public static void MapearContas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta");
        var limitado = grupo.MapGroup("").RequireRateLimiting(LimitesDeUso.Conta);
        var minha = limitado.MapGroup("").RequireAuthorization();

        grupo.MapGet("/", async (ClaimsPrincipal eu, UserManager<Usuario> usuarios) =>
            await usuarios.GetUserAsync(eu) is { ExcluidoEm: null } usuario
                ? Results.Ok(Eu.De(usuario))
                : Results.Unauthorized());

        limitado.MapPost("/registrar", async (NovaConta c, UserManager<Usuario> usuarios, SignInManager<Usuario> acesso,
            MensagensDaConta mensagens, TimeProvider relogio) =>
        {
            string? email = string.IsNullOrWhiteSpace(c.Email) ? null : c.Email.Trim();
            if (email != null && !MensagensDaConta.EnderecoValido(email))
            {
                return Erro("Confira o e-mail digitado.");
            }
            if (NomesReservados.Contem(c.Nome))
            {
                return Erro("Esse nome é reservado. Escolha outro.");
            }
            var usuario = new Usuario { UserName = c.Nome?.Trim(), CriadoEm = relogio.GetUtcNow() };
            IdentityResult resultado = await usuarios.CreateAsync(usuario, c.Senha ?? "");
            if (!resultado.Succeeded)
            {
                return Erro(resultado);
            }
            if (email != null)
            {
                // Só é gravado depois de confirmado: um endereço errado daria a conta a outra pessoa.
                await mensagens.ConfirmarEmailAsync(usuarios, usuario, email);
            }
            await acesso.SignInAsync(usuario, isPersistent: true);
            return Results.Ok(Eu.De(usuario));
        });

        limitado.MapPost("/entrar", async (Credenciais c, UserManager<Usuario> usuarios, SignInManager<Usuario> acesso) =>
        {
            Usuario? usuario = await usuarios.FindByNameAsync(c.Nome?.Trim() ?? "");
            SignInResult resultado = usuario == null
                ? SignInResult.Failed
                : await acesso.PasswordSignInAsync(usuario, c.Senha ?? "", isPersistent: true, lockoutOnFailure: true);
            if (resultado.IsLockedOut)
            {
                return Erro("Muitas tentativas. Espere alguns minutos e tente de novo.");
            }
            return resultado.Succeeded ? Results.Ok(Eu.De(usuario!)) : Erro("Nome ou senha incorretos.");
        });

        grupo.MapPost("/sair", async (SignInManager<Usuario> acesso) =>
        {
            await acesso.SignOutAsync();
            return Results.NoContent();
        });

        limitado.MapPost("/email/confirmar", async (EmailConfirmado c, UserManager<Usuario> usuarios) =>
        {
            // Não usa ChangeEmailAsync, que derrubaria as sessões abertas, talvez no meio de uma partida.
            if (await usuarios.FindByIdAsync(c.Usuario ?? "") is not { ExcluidoEm: null } usuario
                || !await usuarios.ConferirEmailAsync(usuario, c.Email, c.Codigo))
            {
                return Erro(LinkInvalido);
            }
            usuario.Email = c.Email;
            usuario.EmailConfirmed = true;
            IdentityResult resultado = await usuarios.UpdateAsync(usuario);
            return resultado.Succeeded ? Results.NoContent() : Erro(resultado);
        });

        // Responde sempre igual, para não revelar quais e-mails têm conta.
        limitado.MapPost("/senha/esqueci", async (SenhaEsquecida c, UserManager<Usuario> usuarios, Banco db,
            MensagensDaConta mensagens) =>
        {
            string? email = usuarios.NormalizeEmail(c.Email?.Trim());
            foreach (Usuario usuario in await db.Users
                .Where(u => u.NormalizedEmail == email && u.EmailConfirmed && email != null).Take(5).ToListAsync())
            {
                await mensagens.TrocarSenhaAsync(usuarios, usuario);
            }
            return Results.NoContent();
        });

        limitado.MapPost("/senha/redefinir", async (SenhaRedefinida c, UserManager<Usuario> usuarios, ConexoesAbertas conexoes,
            HttpContext http) =>
        {
            if (await usuarios.FindByIdAsync(c.Usuario ?? "") is not { ExcluidoEm: null } usuario
                || !await usuarios.ConferirSenhaAsync(usuario, c.Codigo))
            {
                return Erro(LinkInvalido);
            }
            IdentityResult resultado = await usuarios.ResetPasswordAsync(usuario,
                await usuarios.GeneratePasswordResetTokenAsync(usuario), c.Senha ?? "");
            if (!resultado.Succeeded)
            {
                return Erro(resultado);
            }
            conexoes.DerrubarAoResponder(http, usuario.Id);
            // Quem esqueceu a senha costuma ter bloqueado a conta tentando.
            await usuarios.SetLockoutEndDateAsync(usuario, null);
            await usuarios.ResetAccessFailedCountAsync(usuario);
            return Results.NoContent();
        });

        minha.MapPost("/senha", async (TrocaDeSenha c, ClaimsPrincipal eu, UserManager<Usuario> usuarios,
            SignInManager<Usuario> acesso, ConexoesAbertas conexoes, HttpContext http) =>
        {
            if (await ConfirmarAsync(eu, c.Atual, usuarios) is not { } usuario)
            {
                return Erro("Senha atual incorreta.");
            }
            IdentityResult resultado = await usuarios.ChangePasswordAsync(usuario, c.Atual!, c.Nova ?? "");
            if (!resultado.Succeeded)
            {
                return Erro(resultado);
            }
            // As outras sessões caem; esta recebe um cookie novo.
            await acesso.RefreshSignInAsync(usuario);
            conexoes.DerrubarAoResponder(http, usuario.Id);
            return Results.NoContent();
        });

        minha.MapPost("/email", async (TrocaDeEmail c, ClaimsPrincipal eu, UserManager<Usuario> usuarios,
            MensagensDaConta mensagens) =>
        {
            string email = c.Email?.Trim() ?? "";
            if (!MensagensDaConta.EnderecoValido(email))
            {
                return Erro("Confira o e-mail digitado.");
            }
            if (await ConfirmarAsync(eu, c.Senha, usuarios) is not { } usuario)
            {
                return Erro("Senha incorreta.");
            }
            await mensagens.ConfirmarEmailAsync(usuarios, usuario, email);
            return Results.NoContent();
        });

        minha.MapPost("/excluir", async (Exclusao c, ClaimsPrincipal eu, UserManager<Usuario> usuarios,
            SignInManager<Usuario> acesso, DadosPessoais dados, ConexoesAbertas conexoes, HttpContext http) =>
        {
            if (await ConfirmarAsync(eu, c.Senha, usuarios) is not { } usuario)
            {
                return Erro("Senha incorreta.");
            }
            try
            {
                await dados.ExcluirAsync(usuario.Id);
            }
            catch (XadrezException e)
            {
                return Erro(e.Message);
            }
            await acesso.SignOutAsync();
            conexoes.DerrubarAoResponder(http, usuario.Id);
            return Results.NoContent();
        });

        minha.MapGet("/dados", async (ClaimsPrincipal eu, DadosPessoais dados, HttpContext http) =>
        {
            http.Response.Headers.ContentDisposition = "attachment; filename=\"xadrez-meus-dados.json\"";
            return Results.Json(await dados.ReunirAsync(eu.FindFirstValue(ClaimTypes.NameIdentifier)!));
        });
    }

    /// <summary>Pede a senha de novo antes de mudanças sérias, contando os erros como no login.</summary>
    private static async Task<Usuario?> ConfirmarAsync(ClaimsPrincipal eu, string? senha, UserManager<Usuario> usuarios)
    {
        if (await usuarios.GetUserAsync(eu) is not { ExcluidoEm: null } usuario || await usuarios.IsLockedOutAsync(usuario))
        {
            return null;
        }
        if (await usuarios.CheckPasswordAsync(usuario, senha ?? ""))
        {
            return usuario;
        }
        await usuarios.AccessFailedAsync(usuario);
        return null;
    }

    private static IResult Erro(IdentityResult resultado) => Erro(resultado.Errors.First().Description);

    private static IResult Erro(string mensagem) =>
        Results.Problem(title: mensagem, statusCode: StatusCodes.Status400BadRequest);
}
