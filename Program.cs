using API8.Constants;
using API8.Data;
using API8.Models;
using API8.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

namespace API8
{
    public class Program
    {
        public static async Task Main(string[] args)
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
                // Contraseñas
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;

                // Usuario
                options.User.RequireUniqueEmail = true;

                // Email
                options.SignIn.RequireConfirmedEmail = false; // Cambiar a true si quieres forzar confirmación

                // Lockout
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();


            // 3(VIEJO). Configurar autenticación con cookies (para API tradicional)
            /*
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
            */

            // 3. Configurar opciones
            builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
            builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
            builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

            var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
                ?? throw new InvalidOperationException("JWT Settings not configured.");

            // 4. Configurar autenticación JWT
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false; // ⚠️ En producción debe ser true
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                    ClockSkew = TimeSpan.Zero // Eliminar el tiempo de gracia por defecto de 5 minutos
                };
            });

            /*
                      // 👇 Eventos para debugging (opcional)
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                        logger.LogError("Autenticación falló: {Error}", context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                        logger.LogInformation("Token validado para usuario: {User}", context.Principal?.Identity?.Name);
                        return Task.CompletedTask;
                    }
                };
            });
             */

            // 5. Configurar autorización con políticas
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("CanViewReports", policy =>
                    policy.RequireClaim(AppClaims.CanViewReports, "true"));

                options.AddPolicy("CanEditUsers", policy =>
                    policy.RequireClaim(AppClaims.CanEditUsers, "true"));

                options.AddPolicy("AdminOrManager", policy =>
                    policy.RequireRole(AppRoles.Administrator, AppRoles.Manager));
            });

            // 6. Registrar servicios personalizados
            builder.Services.AddScoped<IIdentityService, IdentityService>();
            builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
            builder.Services.AddScoped<IEmailService, EmailService>();

            // 7. Controllers
            builder.Services.AddControllers();

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            // 8. Configurar Swagger/OpenAPI con soporte para JWT
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "BenjAPI",
                    Version = "v1",
                    Description = "API con JWT, Identity, Roles, Claims, Email Confirmation y Password Reset"
                });

                // Configurar seguridad JWT en Swagger
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Ingrese 'Bearer' seguido del token JWT"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });

                // Incluir comentarios XML
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }
            });

            // 9. Configurar CORS (opcional, para frontend)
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

            // ====== INICIALIZAR BASE DE DATOS Y ROLES ======
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<ApplicationDbContext>();
                    await context.Database.MigrateAsync();

                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                    // Crear roles si no existen
                    foreach (var role in AppRoles.AllRoles)
                    {
                        if (!await roleManager.RoleExistsAsync(role))
                        {
                            await roleManager.CreateAsync(new IdentityRole(role));
                            app.Logger.LogInformation("Rol {Role} creado", role);
                        }
                    }

                    // Crear usuario administrador por defecto
                    const string adminEmail = "admin@benjapi.com";
                    var adminUser = await userManager.FindByEmailAsync(adminEmail);

                    if (adminUser == null)
                    {
                        adminUser = new ApplicationUser
                        {
                            UserName = "admin",
                            Email = adminEmail,
                            FirstName = "Admin",
                            LastName = "BenjAPI",
                            EmailConfirmed = true,
                            IsActive = true
                        };

                        var result = await userManager.CreateAsync(adminUser, "Admin123!");

                        if (result.Succeeded)
                        {
                            await userManager.AddToRoleAsync(adminUser, AppRoles.Administrator);
                            await userManager.AddClaimAsync(adminUser, new System.Security.Claims.Claim(AppClaims.CanEditUsers, "true"));
                            await userManager.AddClaimAsync(adminUser, new System.Security.Claims.Claim(AppClaims.CanViewReports, "true"));
                            await userManager.AddClaimAsync(adminUser, new System.Security.Claims.Claim(AppClaims.CanManageRoles, "true"));

                            app.Logger.LogInformation("Usuario administrador creado: {Email}", adminEmail);
                        }
                    }

                    app.Logger.LogInformation("Base de datos benjaDB inicializada correctamente");
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Error al inicializar la base de datos");
                }
            }

            await app.RunAsync();
        }
    }
}
