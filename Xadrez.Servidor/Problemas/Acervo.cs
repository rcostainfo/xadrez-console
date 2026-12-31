using System.Globalization;
using System.IO.Compression;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xadrez.Servidor.Dados;

namespace Xadrez.Servidor.Problemas;

/// <summary>Os problemas que acompanham o servidor (problemas.csv.gz, feito por gerar.mjs).</summary>
public static class Acervo
{
    public static IEnumerable<Problema> Ler()
    {
        using Stream recurso = typeof(Acervo).Assembly.GetManifestResourceStream("problemas.csv.gz")!;
        using var leitor = new StreamReader(new GZipStream(recurso, CompressionMode.Decompress));
        while (leitor.ReadLine() is { } linha)
        {
            string[] campos = linha.Split(',');
            yield return new Problema
            {
                Id = campos[0],
                Fen = campos[1],
                Lances = campos[2],
                Valor = int.Parse(campos[3], CultureInfo.InvariantCulture),
                Desvio = int.Parse(campos[4], CultureInfo.InvariantCulture),
                Temas = campos[5]
            };
        }
    }

    /// <summary>Preenche a tabela na primeira vez.</summary>
    public static async Task CarregarAsync(Banco db, CancellationToken cancelamento)
    {
        if (await db.Problemas.AnyAsync(cancelamento))
        {
            return;
        }
        await db.Database.OpenConnectionAsync(cancelamento);
        var conexao = (NpgsqlConnection)db.Database.GetDbConnection();
        // COPY grava os milhares de linhas de uma vez, e tudo ou nada.
        await using NpgsqlBinaryImporter copia = await conexao.BeginBinaryImportAsync(
            """COPY "Problemas" ("Id", "Fen", "Lances", "Valor", "Desvio", "Temas") FROM STDIN (FORMAT BINARY)""", cancelamento);
        foreach (Problema p in Ler())
        {
            await copia.WriteRowAsync(cancelamento, p.Id, p.Fen, p.Lances, p.Valor, p.Desvio, p.Temas);
        }
        await copia.CompleteAsync(cancelamento);
    }
}
