using VendaERP.Core;
using VendaERP.Core.Security;

var builder = WebApplication.CreateBuilder(args);


// Conexão usada só no seu computador (appsettings.json). No servidor ela vem da licença de quem abriu o app.
builder.Services.Configure<DBSettings>(builder.Configuration.GetSection("MongoConnection"));

// Uma conexão por licença. O DBAccess de cada requisição recebe o banco da licença que está na sessão.
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ConexoesPorLicenca>();
builder.Services.AddScoped(servicos => new DBAccess(LicencaMiddleware.BancoAtual(servicos.GetRequiredService<IHttpContextAccessor>().HttpContext)));

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Precisa ficar antes do UseRouting: é aqui que a requisição ganha a licença, ou vira a tela de aviso.
app.UseMiddleware<LicencaMiddleware>();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

await app.RunAsync();
