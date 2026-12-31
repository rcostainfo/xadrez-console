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
