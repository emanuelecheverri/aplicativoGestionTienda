using aplicativoGestionTienda.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using aplicativoGestionTienda.Helpers;

namespace aplicativoGestionTienda
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            builder.Services.AddDbContext<TechNovaDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("conexion")));

            // Configurar Identity con roles
            builder.Services.AddDefaultIdentity<IdentityUser>(options => 
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<TechNovaDbContext>();

            var app = builder.Build();

            // Asegurar que la base de datos esté creada y actualizada
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var logger = services.GetRequiredService<ILogger<Program>>();
                
                try
                {
                    var context = services.GetRequiredService<TechNovaDbContext>();
                    
                    // Verificar si la base de datos puede conectarse
                    if (!await context.Database.CanConnectAsync())
                    {
                        logger.LogInformation("Creando la base de datos...");
                        await context.Database.EnsureCreatedAsync();
                    }
                    else
                    {
                        // Aplicar migraciones pendientes
                        logger.LogInformation("Aplicando migraciones...");
                        try
                        {
                            await context.Database.MigrateAsync();
                        }
                        catch
                        {
                            logger.LogWarning("No se pudieron aplicar todas las migraciones, continuando...");
                        }
                        
                        // Verificar y crear las tablas de negocio si no existen
                        logger.LogInformation("Verificando existencia de tablas de negocio...");
                        await DatabaseHelper.EnsureTablesExistAsync(context);
                    }
                    
                    logger.LogInformation("Base de datos lista.");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Ocurrió un error al crear o actualizar la base de datos. Intentando crear tablas directamente...");
                    
                    // Último recurso: intentar crear las tablas directamente usando SQL
                    try
                    {
                        var context = services.GetRequiredService<TechNovaDbContext>();
                        await DatabaseHelper.EnsureTablesExistAsync(context);
                        logger.LogInformation("Tablas creadas exitosamente usando SQL directo.");
                    }
                    catch (Exception ex2)
                    {
                        logger.LogError(ex2, "No se pudieron crear las tablas. Por favor, ejecute el script SQL manualmente desde CreateTables.sql");
                    }
                }

                // Crear roles si no existen
                try
                {
                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    var roles = new[] { "Administrador" };

                    foreach (var role in roles)
                    {
                        if (!await roleManager.RoleExistsAsync(role))
                        {
                            await roleManager.CreateAsync(new IdentityRole(role));
                            logger.LogInformation($"Rol '{role}' creado.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error al crear roles.");
                }
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
            }
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.MapRazorPages();

            app.Run();
        }
    }
}
