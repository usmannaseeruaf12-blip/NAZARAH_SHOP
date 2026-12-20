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

// Npgsql: keep DateTime.Now-style values working with timestamptz columns
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// Railway provides DATABASE_URL (postgresql://user:pass@host:port/db) for Postgres
static string NpgsqlFromUrl(string url)
{
    var uri = new Uri(url);
    var info = uri.UserInfo.Split(':', 2);
    return $"Host={uri.Host};Port={uri.Port};Database={uri.AbsolutePath.TrimStart('/')};" +
           $"Username={Uri.UnescapeDataString(info[0])};Password={Uri.UnescapeDataString(info.Length > 1 ? info[1] : "")};" +
           "SSL Mode=Prefer;Trust Server Certificate=true";
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
    {
        var pg = builder.Configuration.GetConnectionString("PostgresConnection")
                 ?? builder.Configuration["DATABASE_URL"]
                 ?? throw new InvalidOperationException("Set DATABASE_URL or ConnectionStrings:PostgresConnection for the Postgres provider.");
        options.UseNpgsql(pg.StartsWith("postgres", StringComparison.OrdinalIgnoreCase) ? NpgsqlFromUrl(pg) : pg);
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