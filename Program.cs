using NewsRecapPortal.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<ISPService, SPService>();
builder.Services.AddScoped<PdfService>();
builder.Services.AddScoped<PlaywrightService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// For .NET 8, use this instead of app.MapStaticAssets()
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=AdminNewsRecap}/{action=Index}/{id?}");

app.Run();