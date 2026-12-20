using Microsoft.EntityFrameworkCore;
using NAZARAH_SHOP.Data;
using NAZARAH_SHOP.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var provider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var sqlServerConn = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("SqlServerConnection")
    ?? "Server=localhost\\SQLEXPRESS01;Database=NazarahCafeDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";
var sqliteConn = builder.Configuration.GetConnectionString("SqliteConnection")
    ?? "Data Source=NazarahCafe.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(BuildPostgresConnectionString(builder.Configuration));
    }
    else if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(sqliteConn);
    }
    else
    {
        options.UseSqlServer(sqlServerConn);
    }
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(12);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".NazarahCafe.Session";
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<INotificationService, NotificationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        if (context.Database.IsRelational())
        {
            context.Database.EnsureCreated();
        }
        await DbInitializer.SeedAsync(context);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while initializing or seeding NazarahCafeDB.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static string BuildPostgresConnectionString(IConfiguration config)
{
    var url = config["DATABASE_URL"] ?? config.GetConnectionString("PostgresConnection")
        ?? throw new InvalidOperationException("Set DATABASE_URL for the Postgres provider.");
    if (!url.StartsWith("postgres", StringComparison.OrdinalIgnoreCase))
    {
        return url;
    }
    var uri = new Uri(url);
    var userInfo = uri.UserInfo.Split(':', 2);
    return new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : null,
        Database = uri.AbsolutePath.TrimStart('/')
    }.ConnectionString;
}
