using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QuanYouLiao.Api.Infrastructure;
using QuanYouLiao.Api.Modules.Admin;
using QuanYouLiao.Api.Modules.Commerce;
using QuanYouLiao.Api.Modules.Content;
using QuanYouLiao.Api.Modules.Identity;
using QuanYouLiao.Api.Modules.Operations;
using QuanYouLiao.Api.Modules.Promotion;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHttpClient();
builder.Services.AddDataProtection().SetApplicationName("QuanYouLiao");
builder.Services.AddSingleton<ChannelConfigurationProtector>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy
        .AllowAnyHeader()
        .AllowAnyMethod()
        .SetIsOriginAllowed(_ => builder.Environment.IsDevelopment())
        .AllowCredentials());
});

var useInMemory = builder.Configuration.GetValue("Database:UseInMemory", builder.Environment.IsDevelopment());
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemory)
    {
        options.UseInMemoryDatabase("QuanYouLiao");
    }
    else
    {
        var connectionString = builder.Configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default 未配置。");
        options.UseMySQL(connectionString);
    }
});

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<JwtService>();
builder.Services.AddScoped<IPaymentProvider, ConfigurablePaymentProvider>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles();

app.MapOpenApi();
app.MapGet("/", () => Results.Ok(new
{
    name = "全有料 API",
    version = "v1",
    openApi = "/openapi/v1.json",
    utcNow = DateTime.UtcNow
}));
app.MapGet("/health", () => Results.Ok(new { status = "healthy", utcNow = DateTime.UtcNow }));

app.MapIdentityEndpoints();
app.MapAdminIdentityEndpoints();
app.MapContentEndpoints();
app.MapCommerceEndpoints();
app.MapPromotionEndpoints();
app.MapOperationsEndpoints();
app.MapAdminEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var channelConfigurationProtector = scope.ServiceProvider.GetRequiredService<ChannelConfigurationProtector>();
    await SeedData.InitializeAsync(db, channelConfigurationProtector);
}

app.Run();

public partial class Program;
