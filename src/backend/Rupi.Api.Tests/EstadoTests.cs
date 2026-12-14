using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Rupi.Api.Tests;

public class EstadoTests : IClassFixture<Support.RupiFactory>
{
    private readonly Support.RupiFactory _factory;
    public EstadoTests(Support.RupiFactory factory)
    {
        Support.RupiFactory.ReiniciarBase();
        _factory = factory;
    }

    [Fact]
    public async Task Estado_Consulta_DevuelveOk()
    {
        var respuesta = await _factory.CreateClient().GetAsync("/api/estado");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("ok", await respuesta.Content.ReadAsStringAsync());
    }
}
