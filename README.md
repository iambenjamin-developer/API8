# API8

BenjAPI/
├── Controllers/
│   ├── AccountController.cs          ✅ NUEVO - Maneja Identity
│   └── WeatherForecastController.cs  ✅ Ya existe
├── Data/
│   └── ApplicationDbContext.cs       ✅ NUEVO - DbContext con Identity
├── DTOs/
│   ├── LoginRequest.cs               ✅ NUEVO
│   ├── RegisterRequest.cs            ✅ NUEVO
│   └── UserResponse.cs               ✅ NUEVO
├── Models/
│   ├── ApplicationUser.cs            ✅ NUEVO - Usuario personalizado
│   └── WeatherForecast.cs            ✅ Ya existe
├── Services/
│   ├── IIdentityService.cs           ✅ NUEVO - Interfaz
│   └── IdentityService.cs            ✅ NUEVO - Implementación
├── appsettings.json                  ✅ MODIFICADO - Con ConnectionString
├── BenjAPI.csproj                    ✅ MODIFICADO - Con paquetes NuGet
└── Program.cs                        ✅ MODIFICADO - Con Identity configurado