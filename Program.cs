using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Game.Data;
using Microsoft.EntityFrameworkCore;
using Game.Extensions;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// ----------------------------------------------------
// NOUVELLE SECTION : CONFIGURATION ENTITY FRAMEWORK CORE
// ----------------------------------------------------
builder.Services.AddDbContext<GameDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    
    // NOTE : Assurez-vous que cette version corresponde à votre serveur MySQL (par exemple 8.0.21, 5.7.0, etc.)
    var serverVersion = new MySqlServerVersion(new Version(8, 0, 32)); 

    options.UseMySql(connectionString, serverVersion, mySqlOptions =>
        mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 10, 
            maxRetryDelay: TimeSpan.FromSeconds(30), 
            errorNumbersToAdd: null)
    );
});
// ----------------------------------------------------


// 1. Activation de la Session
builder.Services.AddDistributedMemoryCache(); // Requis pour stocker la session en mémoire
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Définir le temps d'inactivité de la session
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// 2. Ajouter les services utilitaires (pour stocker des objets complexes en session)
builder.Services.AddSingleton<ISessionSerializer, SessionSerializer>();


var app = builder.Build();

// --- LOGIQUE D'INITIALISATION DE LA BASE DE DONNÉES AJOUTÉE ICI ---
// Assurez-vous que l'initialisation se produit après la construction de l'application (app.Build())
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<GameDbContext>();
        // Appelez l'initialiseur pour ajouter des questions si la table est vide
        // Ceci gère également l'application des migrations si nécessaire (EnsureCreated/Migrate)
        DbInitializer.Initialize(context); 
    }
    catch (Exception ex)
    {
        // En cas d'erreur lors de l'initialisation (ex: problème de connexion DB), on log l'erreur.
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database or applying migrations.");
    }
}
// ------------------------------------------------------------------


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 3. Utilisation de la Session (doit être après app.UseRouting() et avant app.UseEndpoints() ou app.UseAuthorization())
app.UseSession();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
