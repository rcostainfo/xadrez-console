using Microsoft.AspNetCore.Identity;

namespace Xadrez.Servidor.Contas;

public class Usuario : IdentityUser
{
    public DateTimeOffset CriadoEm { get; set; }
}
