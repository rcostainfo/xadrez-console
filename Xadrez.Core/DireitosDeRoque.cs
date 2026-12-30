namespace Xadrez.Core;

[Flags]
public enum DireitosDeRoque
{
    Nenhum = 0,
    BrancasPequeno = 1,
    BrancasGrande = 2,
    PretasPequeno = 4,
    PretasGrande = 8,
    Todos = BrancasPequeno | BrancasGrande | PretasPequeno | PretasGrande
}
