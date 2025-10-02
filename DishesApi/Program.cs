using AutoMapper;
using DishesAPI.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Annotations;

var builder = WebApplication.CreateBuilder(args);

// connection string from appSettings   
builder.Services.AddDbContext<DishesDbContext>(o => o.UseSqlite(
    builder.Configuration["ConnectionStrings:DishesDBConnectionString"]));
    
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "Dishes API",
        Description = "An ASP.NET Core Minimal API for managing Dishes",
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSwaggerUI", policy =>
    {
        policy.WithOrigins("https://glowing-system-g5v469jvgrq29545-5001.app.github.dev/") // Swagger UI origin
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options => // UseSwaggerUI is called only in Development.
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.InjectStylesheet("/swagger-ui/custom.css");
        options.RoutePrefix = string.Empty;
    });
}
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseCors("AllowSwaggerUI");


var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", [EndpointDescription("Get Weather Forecast")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")] () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapGet("/dishes", [EndpointDescription("Get All Dishes")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper) =>
{
    return mapper.Map<IEnumerable<DishDto>>(await dbContext.Dishes.ToListAsync());
})
.WithName("GetAllDishes");

// app.MapGet("/dishes", [EndpointDescription("Get All Dishes")]
// [SwaggerResponse(200, "success")]
// [SwaggerResponse(500, "some failure")]
// async (DishesDbContext dbContext, IMapper mapper) =>
// {
//     //Console.WriteLine($"User Authenticated?{claimsPrincipal.Identity?.IsAuthenticated}");

//     return mapper.Map<IEnumerable<DishDto>>(await dbContext.Dishes.ToListAsync());
//     //return TypedResults.Ok(mapper.Map<IEnumerable<DishDto>>(await dbContext.Dishes.Where(d => name == null || d.Name.Contains(name)).ToListAsync()));
// })
// .WithName("GetAllDishes");

app.MapGet("/dishes/{dishId:guid}", [EndpointDescription("Get the specific dish")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper, Guid dishId) =>
{
    return mapper.Map<DishDto>(await dbContext.Dishes.FirstOrDefaultAsync(d => d.Id == dishId));
})
.WithName("GetTheSpecificDish");

app.MapGet("/dishes/{dishName}", [EndpointDescription("Get the specific dish by Name")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper, string dishName) =>
{
    return mapper.Map<DishDto>(await dbContext.Dishes.FirstOrDefaultAsync(d => d.Name == dishName));
})
.WithName("GetTheSpecificDishWithName");

app.MapGet("/dishes/{dishId}/Ingredients", [EndpointDescription("Get the ingredients of the dish")] 
        [SwaggerResponse(200, "success")]
        [SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper, Guid dishId) =>
{
    return mapper.Map<IEnumerable<IngredientDto>>((await dbContext.Dishes.Include(d => d.Ingredients).FirstOrDefaultAsync(d => d.Id == dishId))?.Ingredients);
})
.WithName("GetTheIngredeints");

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
