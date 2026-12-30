namespace Xadrez.Core;

/// <summary>Violação de regra ou texto (casa, lance, FEN, PGN) inválido.</summary>
public class XadrezException(string mensagem) : Exception(mensagem);
