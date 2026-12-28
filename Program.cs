using semillero_catalogo_api.Features.Health;
using semillero_catalogo_api.Shared;
using semillero_catalogo_api.Shared.Middleware;
using Optiplant.Core.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddNewtonsoftJson();
builder.Services.AddEndpointsApiExplorer();
builder.AddOptiplantCoreWithUrls();
builder.Services.AddCustomServices();

WebApplication app = builder.Build();

app.UseOptiplantCore();
// ServidoPorMiddleware va antes que ReglaNegocioMiddleware: así también las respuestas de error (404, 409, 422) llevan servedBy.
app.UseMiddleware<ServidoPorMiddleware>();
app.UseMiddleware<ReglaNegocioMiddleware>();

app.UseHttpsRedirection();
// Explicit and AFTER UseOptiplantCore: the core relies on this order (with PATH_BASE an implicit one breaks [Authorize]).
app.UseAuthorization();
app.MapControllers();
app.MapHealthFeature();

app.Run();
