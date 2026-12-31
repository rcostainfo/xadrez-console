using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Xadrez.Servidor.Amigos;
using Xadrez.Servidor.Partidas;

namespace Xadrez.Servidor.Tests;

public sealed class AmigosTests(Ambiente ambiente) : IClassFixture<Ambiente>
{
    private static string Unico(string prefixo) => $"{prefixo}_{Guid.NewGuid():N}"[..16];

    private async Task<(Cliente Ana, Cliente Beto)> DoisAsync(bool amigos = false)
    {
        Cliente ana = await ambiente.RegistrarAsync(Unico("ana"));
        Cliente beto = await ambiente.RegistrarAsync(Unico("beto"));
        if (amigos)
        {
            Assert.Null(await ErroDe(ana, "pedir", beto));
            Assert.Null(await ErroDe(beto, "aceitar", ana));
        }
        return (ana, beto);
    }

    private static async Task<ListaDeAmigos> ListaAsync(Cliente cliente) =>
        (await cliente.Http.GetFromJsonAsync<ListaDeAmigos>("/api/amigos", Cliente.Json))!;

    private static Task<string?> ErroDe(Cliente cliente, string acao, Cliente outro) => ErroDe(cliente, acao, new { outro.Nome });

    private static async Task<string?> ErroDe(Cliente cliente, string acao, object corpo)
    {
        HttpResponseMessage resposta = await cliente.Http.PostAsJsonAsync($"/api/amigos/{acao}", corpo);
        return resposta.IsSuccessStatusCode
            ? null
            : (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
    }

    private static async Task<string> DesafiarAsync(Cliente cliente, Cliente outro)
    {
        HttpResponseMessage resposta = await cliente.Http.PostAsJsonAsync("/api/amigos/desafiar",
            new { outro.Nome, minutos = 10, incremento = 5, cor = "branca" });
        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<PartidaCriada>(Cliente.Json))!.Id;
    }

    [Fact]
    public async Task PedidoAceitoViraAmizade()
    {
        var (ana, beto) = await DoisAsync();
        Assert.Null(await ErroDe(ana, "pedir", new { nome = beto.Nome.ToUpperInvariant() }));
        Assert.Null(await ErroDe(ana, "pedir", beto));
        Assert.Equal([beto.Nome], (await ListaAsync(ana)).Enviados);
        Assert.Equal([ana.Nome], (await ListaAsync(beto)).Recebidos);
        // Quem pediu não aceita por conta própria.
        Assert.NotNull(await ErroDe(ana, "aceitar", beto));

        Assert.Null(await ErroDe(beto, "aceitar", ana));
        Assert.Equal(new Amigo(beto.Nome, false, null, 0), Assert.Single((await ListaAsync(ana)).Amigos));
        ListaDeAmigos doBeto = await ListaAsync(beto);
        Assert.Equal(ana.Nome, Assert.Single(doBeto.Amigos).Nome);
        Assert.Empty(doBeto.Recebidos);

        Assert.Null(await ErroDe(ana, "remover", beto));
        Assert.Empty((await ListaAsync(beto)).Amigos);
        Assert.NotNull(await ErroDe(beto, "aceitar", ana));
    }

    [Fact]
    public async Task PedidosCruzadosViramAmizade()
    {
        var (ana, beto) = await DoisAsync();
        Assert.Null(await ErroDe(ana, "pedir", beto));
        Assert.Null(await ErroDe(beto, "pedir", ana));
        Assert.Single((await ListaAsync(ana)).Amigos);

        // No mesmo instante, sobra um só pedido ou a amizade; nunca dois registros nem um erro.
        var (caio, duda) = await DoisAsync();
        Assert.All(await Task.WhenAll(ErroDe(caio, "pedir", duda), ErroDe(duda, "pedir", caio)), Assert.Null);
        ListaDeAmigos lista = await ListaAsync(caio);
        Assert.Equal(1, lista.Amigos.Count + lista.Enviados.Count + lista.Recebidos.Count);
    }

    [Fact]
    public async Task RecusaPedidosInvalidos()
    {
        var (ana, _) = await DoisAsync();
        Assert.Contains("si mesmo", await ErroDe(ana, "pedir", ana));
        Assert.Contains("Não existe", await ErroDe(ana, "pedir", new { nome = "ninguem_aqui" }));
        Assert.Contains("Não existe", await ErroDe(ana, "pedir", new { }));
        Assert.Equal(HttpStatusCode.Unauthorized, (await new Cliente(ambiente, "x").Http.GetAsync("/api/amigos")).StatusCode);
    }

    [Fact]
    public async Task BloqueioDesfazTudoEImpedePedidos()
    {
        var (ana, beto) = await DoisAsync(amigos: true);
        string desafio = await DesafiarAsync(beto, ana);
        Assert.Null(await ErroDe(ana, "bloquear", beto));

        ListaDeAmigos daAna = await ListaAsync(ana);
        Assert.Empty(daAna.Amigos);
        Assert.Empty(daAna.Desafios);
        Assert.Equal([beto.Nome], daAna.Bloqueados);
        // O bloqueado não fica sabendo pela lista.
        Assert.Empty((await ListaAsync(beto)).Bloqueados);
        Assert.Contains("não está recebendo", await ErroDe(beto, "pedir", ana));
        Assert.Contains("Desbloqueie", await ErroDe(ana, "pedir", beto));
        await using Mesa mesa = await beto.AcompanharAsync(desafio);
        await mesa.EsperarAsync(e => e.Status == StatusDaPartida.Cancelada);

        Assert.Null(await ErroDe(ana, "desbloquear", beto));
        Assert.Null(await ErroDe(beto, "pedir", ana));
    }

    [Fact]
    public async Task DesafioSoValeParaOConvidado()
    {
        var (ana, beto) = await DoisAsync();
        Assert.Contains("amigo", await ErroDe(ana, "desafiar", new { beto.Nome, minutos = 5, incremento = 0 }));
        Assert.Null(await ErroDe(ana, "pedir", beto));
        Assert.Contains("amigo", await ErroDe(ana, "desafiar", new { beto.Nome, minutos = 5, incremento = 0 }));
        Assert.Null(await ErroDe(beto, "aceitar", ana));
        Assert.Contains("minutos", await ErroDe(ana, "desafiar", new { beto.Nome, minutos = 0, incremento = 0 }));

        string id = await DesafiarAsync(ana, beto);
        Assert.Equal(new DesafioRecebido(id, ana.Nome, 600_000, 5_000), Assert.Single((await ListaAsync(beto)).Desafios));

        Cliente caio = await ambiente.RegistrarAsync(Unico("caio"));
        await using Mesa doCaio = await caio.AcompanharAsync(id);
        Assert.Contains("outra pessoa", (await Assert.ThrowsAsync<HubException>(() => doCaio.ChamarAsync("Entrar"))).Message);
        await Assert.ThrowsAsync<HubException>(() => doCaio.ChamarAsync("CancelarConvite"));

        await using Mesa doBeto = await beto.AcompanharAsync(id);
        Assert.Equal(beto.Nome, (await doBeto.EsperarAsync(_ => true)).Convidado);
        await doBeto.ChamarAsync("Entrar");
        Assert.Empty((await ListaAsync(beto)).Desafios);
        Assert.Equal(id, Assert.Single((await ListaAsync(beto)).Amigos).Partida);

        // Recusar é cancelar do lado de quem recebeu.
        string recusado = await DesafiarAsync(ana, beto);
        await using Mesa recusa = await beto.AcompanharAsync(recusado);
        await recusa.ChamarAsync("CancelarConvite");
        Assert.Empty((await ListaAsync(beto)).Desafios);
    }

    [Fact]
    public async Task AvisaPresencaPedidosEDesafios()
    {
        var (ana, beto) = await DoisAsync(amigos: true);
        await using NosAvisos daAna = await ana.OuvirAvisosAsync();
        Assert.False(Assert.Single((await ListaAsync(ana)).Amigos).Online);

        NosAvisos doBeto = await beto.OuvirAvisosAsync();
        await daAna.EsperarAsync();
        Assert.True(Assert.Single((await ListaAsync(ana)).Amigos).Online);

        // Uma segunda aba não muda nada, nem quando é fechada.
        await (await beto.OuvirAvisosAsync()).DisposeAsync();
        await DesafiarAsync(beto, ana);
        await daAna.EsperarAsync();
        ListaDeAmigos lista = await ListaAsync(ana);
        Assert.Single(lista.Desafios);
        Assert.True(Assert.Single(lista.Amigos).Online);

        await doBeto.DisposeAsync();
        await daAna.EsperarAsync();
        Assert.False(Assert.Single((await ListaAsync(ana)).Amigos).Online);

        Cliente caio = await ambiente.RegistrarAsync(Unico("caio"));
        Assert.Null(await ErroDe(caio, "pedir", ana));
        await daAna.EsperarAsync();
        Assert.Equal([caio.Nome], (await ListaAsync(ana)).Recebidos);
    }

    [Fact]
    public async Task ExcluirAContaDesfazAsAmizades()
    {
        var (ana, beto) = await DoisAsync(amigos: true);
        await DesafiarAsync(beto, ana);
        Assert.Contains(beto.Nome, await ana.Http.GetStringAsync("/api/conta/dados"));
        await using NosAvisos doBeto = await beto.OuvirAvisosAsync();
        (await ana.Http.PostAsJsonAsync("/api/conta/excluir", new { senha = "senha-segura" })).EnsureSuccessStatusCode();
        await doBeto.EsperarAsync();
        Assert.Empty((await ListaAsync(beto)).Amigos);
    }
}
