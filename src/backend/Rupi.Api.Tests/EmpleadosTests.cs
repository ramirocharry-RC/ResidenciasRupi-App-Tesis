using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rupi.Api.Tests.Support;

namespace Rupi.Api.Tests;

/// <summary>HU16 (ficha de empleados): un test por criterio, con los nombres del plan (docs/testing). Datos inventados.</summary>
public class EmpleadosTests : IDisposable
{
    private readonly RupiFactory _f;

    public EmpleadosTests()
    {
        RupiFactory.ReiniciarBase();
        _f = new RupiFactory();
    }

    public void Dispose() => _f.Dispose();

    private Task<HttpClient> Admin() => _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);

    private static async Task<int> Id(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

    // CA1 [normal]: Dados los datos de un empleado, cuando se guarda la ficha, entonces se puede consultar y modificar.
    [Fact]
    public async Task Robustez_ListadoEmpleados_PaginaConTotalYTopeDe100()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        for (var i = 1; i <= 3; i++)
            Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = $"Pag{i}", lastName = "Demo" })).StatusCode);
        var dos = await admin.GetFromJsonAsync<JsonElement>("/api/empleados?tamano=2");
        Assert.Equal(2, dos.GetProperty("items").GetArrayLength());
        Assert.Equal(3, dos.GetProperty("total").GetInt32());
        Assert.Equal(100, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados?tamano=100000")).GetProperty("tamano").GetInt32());
        Assert.Equal(20, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados")).GetProperty("tamano").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/empleados?pagina=0")).StatusCode);
    }

    [Fact]
    public async Task Robustez_ListadoEmpleados_BuscaEnElServidorYPaginaElResultado()
    {
        var admin = await _f.ClienteConSesion(RupiFactory.AdminUser, RupiFactory.AdminPass);
        for (var i = 1; i <= 25; i++)
            Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = $"Busca{i:00}", lastName = "Zeta", documentNumber = $"9000{i:00}" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Otro", lastName = "Distinto" })).StatusCode);

        var p1 = await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=busca");
        Assert.Equal(25, p1.GetProperty("total").GetInt32());
        Assert.Equal(20, p1.GetProperty("items").GetArrayLength());
        var p2 = await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=busca&pagina=2");
        Assert.Equal(5, p2.GetProperty("items").GetArrayLength());
        // Por documento y por "apellido nombre", sin distinguir mayúsculas.
        Assert.Equal(1, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=900007")).GetProperty("total").GetInt32());
        Assert.Equal(1, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=DISTINTO%20otro")).GetProperty("total").GetInt32());
        // Los comodines del LIKE se toman como texto.
        Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=%25")).GetProperty("total").GetInt32());
        Assert.Equal(0, (await admin.GetFromJsonAsync<JsonElement>("/api/empleados?buscar=_")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task HU16_GuardaFicha_DatosEmpleado_PuedeConsultarModificar()
    {
        var admin = await Admin();
        var alta = await admin.PostAsJsonAsync("/api/empleados", new
        {
            firstName = "Ana", lastName = "Demo", documentNumber = "30111222", phone = "351-0000000", position = "Mantenimiento"
        });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        var id = await Id(alta);

        var ficha = await admin.GetFromJsonAsync<JsonElement>($"/api/empleados/{id}");
        Assert.Equal("Ana", ficha.GetProperty("firstName").GetString());
        Assert.Equal("Demo", ficha.GetProperty("lastName").GetString());
        Assert.Equal("30111222", ficha.GetProperty("documentNumber").GetString());
        Assert.Equal("Mantenimiento", ficha.GetProperty("position").GetString());
        Assert.True(ficha.GetProperty("isActive").GetBoolean());

        var cambio = await admin.PutAsJsonAsync($"/api/empleados/{id}", new
        {
            firstName = "Ana", lastName = "Demo", documentNumber = "30111222", phone = "351-1111111", position = "Limpieza"
        });
        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);

        var modificada = await admin.GetFromJsonAsync<JsonElement>($"/api/empleados/{id}");
        Assert.Equal("Limpieza", modificada.GetProperty("position").GetString());
        Assert.Equal("351-1111111", modificada.GetProperty("phone").GetString());

        var lista = await admin.GetFromJsonAsync<JsonElement>("/api/empleados");
        Assert.Contains(lista.GetProperty("items").EnumerateArray(), e => e.GetProperty("id").GetInt32() == id);
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM employees WHERE id={id} AND position='Limpieza' AND is_active"));
    }

    // CA2 [error]: Dado un empleado repetido, cuando se guarda, entonces se rechaza.
    // Repetido = mismo DNI (único si se carga). Decisión de Ramiro 15/12: se bloquea por DNI y se permiten nombres repetidos.
    [Fact]
    public async Task HU16_Guarda_EmpleadoRepetido_Rechaza()
    {
        var admin = await Admin();
        var primero = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Demo", documentNumber = "30111222" });
        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);

        var repetido = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Otra", lastName = "Persona", documentNumber = " 30111222 " });
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Contains("Ya existe un empleado con ese DNI", await repetido.Content.ReadAsStringAsync());
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM employees WHERE document_number='30111222'"));

        // También al modificar otra ficha poniéndole un documento que ya tiene alguien.
        var otro = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Beto", lastName = "Prueba", documentNumber = "30999888" });
        var idOtro = await Id(otro);
        var cambio = await admin.PutAsJsonAsync($"/api/empleados/{idOtro}", new { firstName = "Beto", lastName = "Prueba", documentNumber = "30111222" });
        Assert.Equal(HttpStatusCode.Conflict, cambio.StatusCode);
        Assert.Equal("30999888", RupiFactory.Escalar<string>($"SELECT document_number FROM employees WHERE id={idOtro}"));

    }

    // Los nombres repetidos se permiten (Ramiro 15/12): dos personas pueden llamarse igual y solo el DNI las distingue.
    // El DNI se compara y se guarda solo con dígitos: "4.192.420", "4-192-420" y "4192420" son el mismo documento (Ramiro 15/12).
    [Fact]
    public async Task HU16_Guarda_DniConPuntosOGuiones_SeNormalizaYDetectaRepetido()
    {
        var admin = await Admin();
        var primero = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Demo", documentNumber = "4.192.420" });
        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);
        Assert.Equal("4192420", RupiFactory.Escalar<string>($"SELECT document_number FROM employees WHERE id={await Id(primero)}"));

        foreach (var variante in new[] { "4192420", "4-192-420", " 4 192 420 " })
        {
            var repetido = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Otra", lastName = "Persona", documentNumber = variante });
            Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
            Assert.Contains("Ya existe un empleado con ese DNI", await repetido.Content.ReadAsStringAsync());
        }
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM employees WHERE document_number='4192420'"));
    }

    [Fact]
    public async Task HU16_Guarda_DniSinNingunNumero_SenalaElCampo()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Demo", documentNumber = "abc.-" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var campos = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores").EnumerateArray()
            .Select(e => e.GetProperty("campo").GetString()).ToList();
        Assert.Equal(["documentNumber"], campos);
    }

    [Fact]
    public async Task HU16_Guarda_MismoNombreSinDocumento_Permite()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Sin", lastName = "Documento" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "  sin ", lastName = "DOCUMENTO" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Sin", lastName = "Documento", documentNumber = "31000111" })).StatusCode);
        Assert.Equal(3, RupiFactory.Escalar<int>("SELECT count(*) FROM employees WHERE lower(first_name)='sin'"));
    }

    [Fact]
    public async Task HU16_Guarda_MismoNombreConDocumentosDistintos_SonPersonasDistintas()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Juan", lastName = "Perez", documentNumber = "20111111" })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Juan", lastName = "Perez", documentNumber = "20222222" })).StatusCode);
    }

    [Fact]
    public async Task HU16_Modifica_PonerleElNombreDeOtraFicha_Permite()
    {
        var admin = await Admin();
        await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Sinnumero" });
        var id = await Id(await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Beto", lastName = "Otro" }));
        var r = await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "ana", lastName = "Sinnumero" });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        // Una ficha puede guardarse sin cambiar su propio nombre.
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "Beto", lastName = "Otro", position = "Limpieza" })).StatusCode);
    }

    // CA3 [borde]: Dado un campo obligatorio vacío, cuando se guarda, entonces se señala el campo.
    [Fact]
    public async Task HU16_Guarda_CampoObligatorioVacio_SenalaCampo()
    {
        var admin = await Admin();

        var sinNombre = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "", lastName = "Demo" });
        Assert.Equal(HttpStatusCode.BadRequest, sinNombre.StatusCode);
        var campos = (await sinNombre.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores").EnumerateArray()
            .Select(e => e.GetProperty("campo").GetString()).ToList();
        Assert.Equal(["firstName"], campos);

        var sinApellido = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, sinApellido.StatusCode);
        var j = await sinApellido.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("lastName", j.GetProperty("errores")[0].GetProperty("campo").GetString());
        Assert.False(string.IsNullOrEmpty(j.GetProperty("errores")[0].GetProperty("mensaje").GetString()));

        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM employees"));
        Assert.Equal(0, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='employees'"));
    }

    // CA4 [normal]: acción que agrega, edita o inactiva: cartel con lo realizado y fila en audit_log (usuario, fecha y detalle).
    [Fact]
    public async Task HU16_Completa_AccionAgregaQuitaReemplaza_MuestraCartelAccionRealizada()
    {
        var admin = await Admin();
        var adminId = RupiFactory.Escalar<int>($"SELECT id FROM users WHERE user_name='{RupiFactory.AdminUser}'");

        var alta = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Carla", lastName = "Cartel", position = "Mantenimiento" });
        var jAlta = await alta.Content.ReadFromJsonAsync<JsonElement>();
        var id = jAlta.GetProperty("id").GetInt32();
        Assert.Contains("Carla Cartel", jAlta.GetProperty("mensaje").GetString());

        var cambio = await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "Carla", lastName = "Cartel", position = "Limpieza" });
        Assert.Contains("Carla Cartel", (await cambio.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());

        var baja = await admin.PostAsync($"/api/empleados/{id}/inactivar", null);
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode);
        Assert.Contains("Carla Cartel", (await baja.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString());

        foreach (var accion in new[] { "crear", "modificar", "inactivar" })
            Assert.Equal(1, RupiFactory.Escalar<int>(
                $"SELECT count(*) FROM audit_log WHERE table_name='employees' AND record_id={id} AND action='{accion}' AND user_id={adminId} AND action_at IS NOT NULL AND detail IS NOT NULL"));

        // Se inactiva, no se borra (RNF03).
        Assert.Equal(1, RupiFactory.Escalar<int>($"SELECT count(*) FROM employees WHERE id={id} AND NOT is_active"));
    }

    // D5 (DoD): permisos del módulo empleados validados en el backend, con acceso denegado.
    [Fact]
    public async Task HU16_IntentaGuardar_UsuarioSoloVerOSinPermiso_BackendRechaza()
    {
        var admin = await Admin();
        var alta = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Demo" });
        var id = await Id(alta);

        var idVer = await _f.CrearUsuario(admin, "verempl_test", "Verempl-test-1");
        await _f.Permisos(admin, idVer, "empleados", true, false);
        var ver = await _f.ClienteConSesion("verempl_test", "Verempl-test-1");
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync("/api/empleados")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ver.GetAsync($"/api/empleados/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsJsonAsync("/api/empleados", new { firstName = "X", lastName = "Y" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = "X", lastName = "Y" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ver.PostAsync($"/api/empleados/{id}/inactivar", null)).StatusCode);

        await _f.CrearUsuario(admin, "sinempl_test", "Sinempl-test-1");
        var sin = await _f.ClienteConSesion("sinempl_test", "Sinempl-test-1");
        Assert.Equal(HttpStatusCode.Forbidden, (await sin.GetAsync("/api/empleados")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _f.CreateClient().GetAsync("/api/empleados")).StatusCode);

        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM employees WHERE first_name='Ana' AND is_active"));
    }

    // Revisión QA (PR #32): el detalle de audit_log sigue la convención {"antes": ..., "despues": ...} (como HU12 e HU17),
    // para que HU19 muestre "valor anterior → nuevo". Solo van los campos que cambiaron.
    [Fact]
    public async Task HU16_ModificaEInactiva_Auditoria_DetalleConAntesYDespues()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/empleados", new
        {
            firstName = "Dora", lastName = "Detalle", documentNumber = "28444555", phone = "351-2222222", position = "Mantenimiento"
        }));

        var cambio = await admin.PutAsJsonAsync($"/api/empleados/{id}", new
        {
            firstName = "Dora", lastName = "Detalle", documentNumber = "28444555", phone = "351-2222222", position = "Limpieza"
        });
        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);
        var detalle = JsonDocument.Parse(RupiFactory.Escalar<string>(
            $"SELECT detail FROM audit_log WHERE table_name='employees' AND record_id={id} AND action='modificar'")).RootElement;
        Assert.Equal("Mantenimiento", detalle.GetProperty("antes").GetProperty("position").GetString());
        Assert.Equal("Limpieza", detalle.GetProperty("despues").GetProperty("position").GetString());
        Assert.False(detalle.GetProperty("antes").TryGetProperty("phone", out _));
        Assert.False(detalle.GetProperty("despues").TryGetProperty("first_name", out _));

        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/empleados/{id}/inactivar", null)).StatusCode);
        var baja = JsonDocument.Parse(RupiFactory.Escalar<string>(
            $"SELECT detail FROM audit_log WHERE table_name='employees' AND record_id={id} AND action='inactivar'")).RootElement;
        Assert.True(baja.GetProperty("antes").GetProperty("is_active").GetBoolean());
        Assert.False(baja.GetProperty("despues").GetProperty("is_active").GetBoolean());
    }

    // Revisión QA (PR #32): un PUT sin cambios no escribe una fila "modificar" en audit_log (como Inactivar sobre una
    // ficha ya inactiva). Recortar espacios o dejar vacío un opcional que ya era nulo tampoco es un cambio.
    [Fact]
    public async Task HU16_Modifica_SinCambios_NoAuditaModificar()
    {
        var admin = await Admin();
        var id = await Id(await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Eva", lastName = "Igual", position = "Limpieza" }));

        var igual = await admin.PutAsJsonAsync($"/api/empleados/{id}", new { firstName = " Eva ", lastName = "Igual", phone = "  ", position = "Limpieza" });
        Assert.Equal(HttpStatusCode.OK, igual.StatusCode);
        Assert.False(string.IsNullOrEmpty((await igual.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()));
        Assert.Equal(0, RupiFactory.Escalar<int>($"SELECT count(*) FROM audit_log WHERE table_name='employees' AND record_id={id} AND action='modificar'"));
    }

    [Fact]
    public async Task HU16_ModificaOInactiva_EmpleadoInexistente_Devuelve404()
    {
        var admin = await Admin();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/empleados/99999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/empleados/99999", new { firstName = "X", lastName = "Y" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/empleados/99999/inactivar", null)).StatusCode);
    }

    [Fact]
    public async Task HU16_Guarda_CampoMasLargoQueLaBase_SenalaCampo()
    {
        var admin = await Admin();
        var r = await admin.PostAsJsonAsync("/api/empleados", new { firstName = "Ana", lastName = "Demo", documentNumber = new string('1', 21) });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("documentNumber", (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errores")[0].GetProperty("campo").GetString());
    }
    [Fact]
    public async Task HU16_GuardaSimultaneo_MismoDocumento_QuedaUnaSolaFicha()
    {
        var admin = await Admin();
        var rs = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            admin.PostAsJsonAsync("/api/empleados", new { firstName = $"Doble{i}", lastName = "Clic", documentNumber = "27555666" })));

        Assert.Equal(1, rs.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(rs.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM employees WHERE document_number='27555666'"));
        Assert.Equal(1, RupiFactory.Escalar<int>("SELECT count(*) FROM audit_log WHERE table_name='employees'"));
    }
}
