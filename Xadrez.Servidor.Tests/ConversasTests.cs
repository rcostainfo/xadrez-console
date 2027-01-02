using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xadrez.Core;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Dados;
using Xadrez.Servidor.Moderacao;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

public sealed class ConversasTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private async Task<(Cliente Ana, Cliente Beto)> AmigosAsync()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        await ana.Http.PostAsJsonAsync("/api/amigos/pedir", new { beto.Nome });
        (await beto.Http.PostAsJsonAsync("/api/amigos/aceitar", new { ana.Nome })).EnsureSuccessStatusCode();
        return (ana, beto);
    }

    private static Task<HttpResponseMessage> EnviarAsync(Cliente de, Cliente para, string texto) =>
        de.Http.PostAsJsonAsync($"/api/conversas/{para.Nome}", new { texto });

    private static async Task<string[]> LerAsync(Cliente de, Cliente com, string filtro = "") =>
        [.. (await de.Http.GetFromJsonAsync<MensagemPublica[]>($"/api/conversas/{com.Nome}{filtro}", Cliente.Json))!.Select(m => m.Texto)];

    private static async Task<int> NaoLidasAsync(Cliente cliente) =>
        (await cliente.Http.GetFromJsonAsync<ListaDeAmigos>("/api/amigos", Cliente.Json))!.Amigos.Single().NaoLidas;

    private static async Task<string?> ErroDe(Task<HttpResponseMessage> pedido)
    {
        HttpResponseMessage resposta = await pedido;
        return resposta.IsSuccessStatusCode
            ? null
            : (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
    }

    [Fact]
    public async Task MensagemChegaNaHoraEFicaGuardada()
    {
        var (ana, beto) = await AmigosAsync();
        await using NosAvisos daAna = await ana.OuvirAvisosAsync();
        await using NosAvisos doBeto = await beto.OuvirAvisosAsync();
        Assert.Null(await ErroDe(EnviarAsync(ana, beto, "  oi, <b>beto</b>\u0000\n\ntudo bem? ")));

        MensagemPublica recebida = await doBeto.MensagemAsync();
        Assert.Equal((ana.Nome, beto.Nome, "oi, <b>beto</b>\n\ntudo bem?"), (recebida.De, recebida.Para, recebida.Texto));
        // As outras janelas de quem enviou também recebem.
        Assert.Equal(recebida, await daAna.MensagemAsync());

        Assert.Equal((1, 0), (await NaoLidasAsync(beto), await NaoLidasAsync(ana)));
        (await beto.Http.PostAsJsonAsync($"/api/conversas/{ana.Nome}/lida", new { })).EnsureSuccessStatusCode();
        Assert.Equal(0, await NaoLidasAsync(beto));

        await EnviarAsync(beto, ana, "tudo!");
        string[] conversa = await LerAsync(ana, beto);
        Assert.Equal([recebida.Texto, "tudo!"], conversa);
        Assert.Empty(await LerAsync(ana, beto, $"?antes={recebida.Id}"));
    }

    [Fact]
    public async Task SoAmigosConversam()
    {
        var (ana, beto) = await AmigosAsync();
        Cliente caio = await ambiente.RegistrarAsync(Unico("caio"));
        Assert.Contains("amigo", await ErroDe(EnviarAsync(caio, ana, "oi")));
        Assert.Equal(HttpStatusCode.BadRequest, (await caio.Http.GetAsync($"/api/conversas/{ana.Nome}")).StatusCode);
        await caio.Http.PostAsJsonAsync("/api/amigos/pedir", new { ana.Nome });
        Assert.Contains("amigo", await ErroDe(EnviarAsync(caio, ana, "aceita!")));

        await EnviarAsync(ana, beto, "oi");
        await beto.Http.PostAsJsonAsync("/api/amigos/bloquear", new { ana.Nome });
        Assert.Contains("amigo", await ErroDe(EnviarAsync(ana, beto, "por quê?")));
        Assert.Equal(HttpStatusCode.BadRequest, (await ana.Http.GetAsync($"/api/conversas/{beto.Nome}")).StatusCode);
    }

    [Fact]
    public async Task LimitaTamanhoERitmo()
    {
        var (ana, beto) = await AmigosAsync();
        Assert.Contains("caracteres", await ErroDe(EnviarAsync(ana, beto, " \n ")));
        Assert.Contains("caracteres", await ErroDe(EnviarAsync(ana, beto, new string('a', 501))));
        for (int i = 0; i < 20; i++)
        {
            Assert.Null(await ErroDe(EnviarAsync(ana, beto, $"{i}")));
        }
        Assert.Contains("rápido demais", await ErroDe(EnviarAsync(ana, beto, "mais uma")));
    }

    [Fact]
    public async Task DenunciaLevaSoOFimDaConversa()
    {
        var (ana, beto) = await AmigosAsync();
        Task<HttpResponseMessage> Denunciar() =>
            ana.Http.PostAsJsonAsync("/api/denuncias", new { conversa = beto.Nome, motivo = "ofensa", detalhe = "xingou" });
        await EnviarAsync(ana, beto, "oi");
        Assert.Contains("não mandou", await ErroDe(Denunciar()));

        for (int i = 0; i < 20; i++)
        {
            await EnviarAsync(beto, ana, $"ofensa {i}");
        }
        Assert.Null(await ErroDe(Denunciar()));
        Assert.Contains("já denunciou", await ErroDe(Denunciar()));

        Cliente moderador = await ambiente.RegistrarAsync(Unico("mod"));
        await using Banco db = await ambiente.Servidor.Services.GetRequiredService<IDbContextFactory<Banco>>().CreateDbContextAsync();
        await db.Users.Where(u => u.UserName == moderador.Nome).ExecuteUpdateAsync(s => s.SetProperty(u => u.Moderador, true));
        var painel = (await moderador.Http.GetFromJsonAsync<PainelDaModeracao>("/api/moderacao", Cliente.Json))!;
        DenunciaDoCaso denuncia = Assert.Single(painel.Casos.Single(c => c.Nome == beto.Nome).Denuncias);
        Assert.Null(denuncia.Partida);
        IReadOnlyList<FalaDenunciada> falas = denuncia.Trecho!;
        Assert.Equal((20, new(beto.Nome, "ofensa 0"), new(beto.Nome, "ofensa 19")), (falas.Count, falas[0], falas[^1]));

        // Quem está suspenso não escreve; excluir a conta apaga a conversa dos dois lados.
        await moderador.Http.PostAsJsonAsync("/api/moderacao/decidir", new { beto.Nome, suspender = true, motivo = "Ofensas" });
        Assert.Contains("suspensa", await ErroDe(EnviarAsync(beto, ana, "injusto")));
        Assert.Contains("ofensa 3", await ana.Http.GetStringAsync("/api/conta/dados"));
        (await ana.Http.PostAsJsonAsync("/api/conta/excluir", new { senha = "senha-segura" })).EnsureSuccessStatusCode();
        Assert.DoesNotContain("ofensa 3", await beto.Http.GetStringAsync("/api/conta/dados"));
        Assert.False(await db.Denuncias.AnyAsync(d => d.Trecho != null));
    }

    [Fact]
    public async Task NaPartidaSoExistemFrasesProntas()
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        Cliente caio = await ambiente.RegistrarAsync(Unico("caio"));
        string id = await ana.CriarPartidaAsync("branca");
        await using Mesa daAna = await ana.AcompanharAsync(id);
        await Assert.ThrowsAsync<HubException>(() => daAna.ChamarAsync("Dizer", "ola"));
        await using Mesa doBeto = await beto.AcompanharAsync(id);
        await doBeto.ChamarAsync("Entrar");
        await daAna.ChamarAsync("Dizer", "boaSorte");
        Assert.Equal((Cor.Branca, Frase.BoaSorte), await doBeto.FraseAsync());

        Assert.Contains("Espere", (await Assert.ThrowsAsync<HubException>(() => daAna.ChamarAsync("Dizer", "ola"))).Message);
        await doBeto.ChamarAsync("Dizer", "valeu");
        await Assert.ThrowsAsync<HubException>(() => doBeto.ChamarAsync("Dizer", "texto livre"));
        await using Mesa doCaio = await caio.AcompanharAsync(id);
        await Assert.ThrowsAsync<HubException>(() => doCaio.ChamarAsync("Dizer", "ola"));
    }
}
