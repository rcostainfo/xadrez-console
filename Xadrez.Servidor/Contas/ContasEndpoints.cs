using Microsoft.AspNetCore.Identity;

namespace Xadrez.Servidor.Contas;

public sealed record Credenciais(string? Nome, string? Senha);

public sealed record Eu(string Nome);

public static class ContasEndpoints
{
    public const string LimiteDeTentativas = "contas";

    public static void MapearContas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/conta");

        grupo.MapGet("/", (HttpContext http) => http.User.Identity is { IsAuthenticated: true, Name: { } nome }
            ? Results.Ok(new Eu(nome))
            : Results.Unauthorized());

        grupo.MapPost("/registrar", async (Credenciais c, UserManager<Usuario> usuarios,
            SignInManager<Usuario> acesso, TimeProvider relogio) =>
        {
            var usuario = new Usuario { UserName = c.Nome?.Trim(), CriadoEm = relogio.GetUtcNow() };
            IdentityResult resultado = await usuarios.CreateAsync(usuario, c.Senha ?? "");
            if (!resultado.Succeeded)
            {
                return Erro(resultado.Errors.First().Description);
            }
            await acesso.SignInAsync(usuario, isPersistent: true);
            return Results.Ok(new Eu(usuario.UserName!));
        }).RequireRateLimiting(LimiteDeTentativas);

        grupo.MapPost("/entrar", async (Credenciais c, UserManager<Usuario> usuarios, SignInManager<Usuario> acesso) =>
        {
            Usuario? usuario = await usuarios.FindByNameAsync(c.Nome?.Trim() ?? "");
            SignInResult resultado = usuario == null
                ? SignInResult.Failed
                : await acesso.PasswordSignInAsync(usuario, c.Senha ?? "", isPersistent: true, lockoutOnFailure: true);
            if (resultado.IsLockedOut)
            {
                return Erro("Muitas tentativas. Espere alguns minutos e tente de novo.");
            }
            return resultado.Succeeded ? Results.Ok(new Eu(usuario!.UserName!)) : Erro("Nome ou senha incorretos.");
        }).RequireRateLimiting(LimiteDeTentativas);

        grupo.MapPost("/sair", async (SignInManager<Usuario> acesso) =>
        {
            await acesso.SignOutAsync();
            return Results.NoContent();
        });
    }

    private static IResult Erro(string mensagem) =>
        Results.Problem(title: mensagem, statusCode: StatusCodes.Status400BadRequest);
}
