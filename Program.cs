using YoPagoBackEnd.Data;
using YoPagoBackEnd.Services;

var builder = WebApplication.CreateBuilder(args);

// Backend en 0.0.0.0:5100 (máquina 10.43.98.199). El frontend y SSO lo consumen por HTTP.
builder.WebHost.ConfigureKestrel(o => o.ListenAnyIP(builder.Configuration.GetValue("Puerto", 5100)));

builder.Services.AddSingleton<ReposTransacciones>();
builder.Services.AddSingleton<SrvAutenticacion>();
builder.Services.AddSingleton<SrvProcesarPago>();
builder.Services.AddSingleton<SrvConsultarPendientes>();
builder.Services.AddControllers();

var app = builder.Build();

app.Services.GetRequiredService<ReposTransacciones>().Inicializar();   // crea tablas y usuarios de prueba

app.MapControllers();
app.Run();
