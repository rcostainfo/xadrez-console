using Microsoft.AspNetCore.Identity;
using Xadrez.Core;

namespace Xadrez.Servidor.Contas;

public class Usuario : IdentityUser
{
    /// <summary>Começo do nome das contas excluídas. Ninguém pode se registrar com ele.</summary>
    public const string PrefixoDeExcluido = "excluido-";

    public DateTimeOffset CriadoEm { get; set; }

    /// <summary>A linha continua, sem dados pessoais, porque as partidas também são dos adversários.</summary>
    public DateTimeOffset? ExcluidoEm { get; set; }

    public bool Moderador { get; set; }

    public DateTimeOffset? SuspensoEm { get; set; }
    public string? MotivoDaSuspensao { get; set; }

    /// <summary>Última decisão da moderação; as partidas anteriores não levantam suspeita de novo.</summary>
    public DateTimeOffset? RevisadoEm { get; set; }

    /// <summary>A suspensão impede jogar, mas não entrar na conta, baixar os dados ou excluí-la.</summary>
    public void ExigirLiberado()
    {
        if (ExcluidoEm != null)
        {
            throw new XadrezException("Esta conta foi excluída.");
        }
        if (SuspensoEm != null)
        {
            throw new XadrezException($"Sua conta está suspensa: {MotivoDaSuspensao}");
        }
    }
}
