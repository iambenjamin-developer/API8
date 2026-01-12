
using API8.Data;
using API8.Models;
using API8.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace API8
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            // ====== CONFIGURACIÓN DE SERVICIOS ======

            // 1. Configurar DbContext con SQL Server LocalDB
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // 2. Configurar Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Configuración de contraseñas
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;

                // Configuración de usuario
                options.User.RequireUniqueEmail = true;

                // Configuración de inicio de sesión
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // 3. Configurar autenticación con cookies (para API tradicional)
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(24);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

            // 4. Registrar servicios personalizados
            builder.Services.AddScoped<IIdentityService, IdentityService>();

            // 5. Agregar Controllers
            builder.Services.AddControllers();

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            // 6. Configurar Swagger/OpenAPI
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new() { Title = "BenjAPI", Version = "v1" });

                // Configurar para mostrar comentarios XML en Swagger
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }
            });

            // 7. Configurar CORS (opcional, para frontend)
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            var app = builder.Build();

            // ====== CONFIGURACIÓN DEL PIPELINE HTTP ======

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                // 1. Swagger en desarrollo
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // 2. HTTPS redirection
            app.UseHttpsRedirection();

            // 3. CORS (si lo configuraste)
            app.UseCors("AllowAll");

            // 4. Autenticación y Autorización (⚠️ EN ESTE ORDEN)
            app.UseAuthentication();  // 👈 Primero autenticación
            app.UseAuthorization();   // 👈 Luego autorización

            // 5. Mapear Controllers
            app.MapControllers();

            // 6. Inicializar base de datos (opcional, crea BD automáticamente)
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<ApplicationDbContext>();
                    context.Database.EnsureCreated(); // ⚠️ Solo para desarrollo, usar Migrations en producción

                    app.Logger.LogInformation("Base de datos benjaDB inicializada correctamente");
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Error al inicializar la base de datos");
                }
            }

            app.Run();
        }
    }
}
