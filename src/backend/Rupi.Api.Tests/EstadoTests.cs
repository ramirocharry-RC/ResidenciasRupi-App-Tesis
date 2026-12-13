using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Rupi.Api.Tests;

public class EstadoTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    public EstadoTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Estado_Consulta_DevuelveOk()
    {
        var respuesta = await _factory.CreateClient().GetAsync("/api/estado");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("ok", await respuesta.Content.ReadAsStringAsync());
    }
}
