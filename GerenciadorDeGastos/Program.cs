using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using GerenciadorDeGastos.Data;

var builder = WebApplication.CreateBuilder(args);

// ------------------- 1. CONFIGURAÇÃO DE SERVIÇOS -------------------

// Configuração do DbContext para usar SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// Configuração do Serviço de Autenticação por Cookie
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.Cookie.Name = "GerenciadorDeGastosCookie";
        options.LoginPath = "/Usuario/Login"; // Rota padrão de login
        options.AccessDeniedPath = "/Usuario/AcessoNegado";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });

// Adiciona suporte a Controllers e Views
builder.Services.AddControllersWithViews();

// ------------------- 2. PIPELINE DE REQUISIÇÕES -------------------

var app = builder.Build();

// Configuração do pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Para servir CSS, JS e imagens (wwwroot)

app.UseRouting();

// Habilita a autenticação e autorização (DEVE vir antes de MapControllerRoute)
app.UseAuthentication();
app.UseAuthorization();

// Rota padrão: aponta para Usuario/Login (a tela inicial)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Usuario}/{action=Login}/{id?}");

app.Run();