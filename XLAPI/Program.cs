using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Add Swagger Services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "XLAPI", Version = "v1" });
});

var app = builder.Build(); // Fixed line

// Configure the HTTP request pipeline.
app.UseHttpsRedirection(); // Restored from your original code
app.UseRouting();
app.UseAuthorization();
app.MapControllers();

// Enable Swagger UI on the cloud (Note: This exposes Swagger in Production)
app.UseSwagger();
app.UseSwaggerUI(c => 
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "XLAPI v1");
    // This makes Swagger open directly on your base URL
    c.RoutePrefix = string.Empty; 
});

app.Run();
