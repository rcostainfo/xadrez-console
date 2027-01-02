using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace Xadrez.Servidor.Contas;

/// <summary>O nome aparece para os adversários e faz parte da identificação na partida.</summary>
public sealed partial class ValidadorDeNome : IUserValidator<Usuario>
{
    public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user) =>
        Task.FromResult(Formato().IsMatch(user.UserName ?? "")
            && !user.UserName!.StartsWith(Usuario.PrefixoDeExcluido, StringComparison.OrdinalIgnoreCase)
            ? IdentityResult.Success
            : IdentityResult.Failed(manager.ErrorDescriber.InvalidUserName(user.UserName)));

    [GeneratedRegex(@"^[A-Za-z0-9_-]{3,20}\z")]
    private static partial Regex Formato();
}

/// <summary>Nomes que passariam por alguém da equipe. Vale só para contas novas.</summary>
public static class NomesReservados
{
    private static readonly string[] Comecos = ["admin", "moderador", "moderacao", "suporte", "support"];

    private static readonly HashSet<string> Inteiros =
        ["adm", "mod", "mods", "ajuda", "contato", "equipe", "oficial", "official", "root", "sistema", "staff", "system", "xadrez", "xadrezd"];

    public static bool Contem(string? nome)
    {
        string semSinais = (nome ?? "").ToLowerInvariant().Replace("_", "").Replace("-", "").TrimEnd([.. "0123456789"]);
        string letras = string.Concat(semSinais.Select(c => c switch
        {
            '0' => "o",
            '1' => "i",
            '3' => "e",
            '4' => "a",
            '5' => "s",
            _ => char.IsAsciiDigit(c) ? "" : $"{c}"
        }));
        return Inteiros.Contains(letras) || Inteiros.Contains(string.Concat(semSinais.Where(char.IsLetter)))
            || Array.Exists(Comecos, c => letras.StartsWith(c, StringComparison.Ordinal));
    }
}

/// <summary>Recusa as primeiras senhas que um invasor tentaria.</summary>
public sealed class ValidadorDeSenha : IPasswordValidator<Usuario>
{
    private static readonly Lazy<HashSet<string>> Comuns = new(Ler);

    // A lista pública é quase toda em inglês.
    private static readonly string[] Brasileiras =
    [
        "senha123", "senha1234", "senha12345", "senhasenha", "minhasenha", "mudar123", "brasil123", "flamengo",
        "corinthians", "palmeiras", "saopaulo", "fluminense", "botafogo", "cruzeiro", "internacional", "gabriel123",
        "jesuscristo", "deusefiel", "teamo123", "euteamo123", "familia123", "xadrez123", "xadrez1234", "xequemate"
    ];

    public Task<IdentityResult> ValidateAsync(UserManager<Usuario> manager, Usuario user, string? password)
    {
        string senha = (password ?? "").ToLowerInvariant();
        string semNome = user.UserName is { Length: > 0 } nome ? senha.Replace(nome.ToLowerInvariant(), "") : senha;
        bool fraca = Comuns.Value.Contains(senha) || senha.Distinct().Count() < 4 || (semNome != senha && semNome.Length < 4);
        return Task.FromResult(fraca && senha.Length >= manager.Options.Password.RequiredLength
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "SenhaComum",
                Description = "Essa senha é fácil de adivinhar. Escolha outra, como uma frase curta."
            })
            : IdentityResult.Success);
    }

    private static HashSet<string> Ler()
    {
        using Stream recurso = typeof(ValidadorDeSenha).Assembly.GetManifestResourceStream("senhas-comuns.txt")!;
        using var leitor = new StreamReader(recurso);
        HashSet<string> senhas = [.. Brasileiras];
        while (leitor.ReadLine() is { } linha)
        {
            if (!linha.StartsWith('#'))
            {
                senhas.Add(linha);
            }
        }
        return senhas;
    }
}

public sealed class ErrosEmPortugues : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = "Esse nome já está em uso." };

    public override IdentityError InvalidUserName(string? userName) =>
        new()
        {
            Code = nameof(InvalidUserName),
            Description = "O nome deve ter de 3 a 20 caracteres: letras sem acento, números, _ ou -."
        };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"A senha deve ter pelo menos {length} caracteres." };
}
