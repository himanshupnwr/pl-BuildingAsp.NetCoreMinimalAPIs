using AutoMapper;
using DishesApi.Models;
using DishesAPI.DbContexts;
using DishesAPI.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Security.Claims;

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

var dishesEndpoint = app.MapGroup("/dishes").WithTags("Dishes");
var dishesWithGuidEndpoints = dishesEndpoint.MapGroup("/{dishId:guid}").WithTags("Dishes with Guid");
var ingredientsEndpoint = dishesWithGuidEndpoints.MapGroup("/ingredients").WithTags("Ingredients");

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

//app.MapGet("/dishes", [EndpointDescription("Get All Dishes")]
//[SwaggerResponse(200, "success")]
//[SwaggerResponse(500, "some failure")]
//async (DishesDbContext dbContext, IMapper mapper) =>
//{
//    return mapper.Map<IEnumerable<DishDto>>(await dbContext.Dishes.ToListAsync());
//})
//.WithName("GetAllDishes");

dishesEndpoint.MapGet("", [EndpointDescription("Get All Dishes")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async Task<Ok<IEnumerable<DishDto>>> (DishesDbContext dbContext, ClaimsPrincipal claimsPrincipal, IMapper mapper, string? name) =>
{
    Console.WriteLine($"User: {claimsPrincipal.Identity?.Name ?? "Anonymous"}");

    return TypedResults.Ok(mapper.Map<IEnumerable<DishDto>>(await dbContext.Dishes.Where(d => name == null || d.Name.Contains(name)).ToListAsync()));
})
.WithName("GetAllDishes");

dishesWithGuidEndpoints.MapGet("", [EndpointDescription("Get the specific dish")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async Task<Results<NotFound, Ok<DishDto>>> (DishesDbContext dbContext, IMapper mapper, Guid dishId) =>
{
    var dishEntity = await dbContext.Dishes.FirstOrDefaultAsync(d => d.Id == dishId);
    if (dishEntity == null)
    {
        return TypedResults.NotFound();
    }
    return TypedResults.Ok(mapper.Map<DishDto>(dishEntity));
})
.WithName("GetTheSpecificDish");

dishesEndpoint.MapGet("/{dishName}", [EndpointDescription("Get the specific dish by Name")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper, string dishName) =>
{
    return mapper.Map<DishDto>(await dbContext.Dishes.FirstOrDefaultAsync(d => d.Name == dishName));
})
.WithName("GetTheSpecificDishWithName");

ingredientsEndpoint.MapGet("", [EndpointDescription("Get the ingredients of the dish")]
[SwaggerResponse(200, "success")]
[SwaggerResponse(500, "some failure")]
async (DishesDbContext dbContext, IMapper mapper, Guid dishId) =>
{
    return mapper.Map<IEnumerable<IngredientDto>>((await dbContext.Dishes.Include(d => d.Ingredients).FirstOrDefaultAsync(d => d.Id == dishId))?.Ingredients);
})
.WithName("GetTheIngredeints");

// POST creation of New Dishes
dishesWithGuidEndpoints.MapPost("", async Task<CreatedAtRoute<DishDto>> (DishesDbContext dbContext, IMapper mapper, 
    DishForCreationDto dish) =>
    /*LinkGenerator linkGenerator, HttpContent httpContext*/
    //=>
    {
    var dishEntity = mapper.Map<Dish>(dish);
    await dbContext.Dishes.AddAsync(dishEntity);
    await dbContext.SaveChangesAsync();
    var dishToReturn = mapper.Map<DishDto>(dishEntity);

    //var linkToDish = linkGenerator.GetPathByName("GetTheSpecificDish", new { dishId = dishToReturn.Id });

    //return TypedResults.Created(linkToDish!, dishToReturn);

    //return Results.Created($"/dishes/{dishToReturn.Id}", dishToReturn);

    return TypedResults.CreatedAtRoute(dishToReturn, "GetTheSpecificDish", new { dishId = dishToReturn.Id });
}).WithName("Create a New Dish");

dishesWithGuidEndpoints.MapPut("", async Task<Results<NotFound, NoContent>> (DishesDbContext dbContext, IMapper mapper, 
    Guid dishId, DishForUpdateDto dish) =>
{
    var dishEntity = await dbContext.Dishes.FirstOrDefaultAsync(d => d.Id == dishId);
    if (dishEntity == null)
    {
        return TypedResults.NotFound();
    }
    mapper.Map(dish, dishEntity);
    await dbContext.SaveChangesAsync();
    return TypedResults.NoContent();
}).WithName("Update the Dish");

dishesWithGuidEndpoints.MapDelete("", async Task<Results<NotFound, NoContent>> (DishesDbContext dbContext, 
    Guid dishId) =>
{
    var dishEntity = await dbContext.Dishes.FirstOrDefaultAsync(d => d.Id == dishId);
    if (dishEntity == null)
    {
        return TypedResults.NotFound();
    }
    dbContext.Dishes.Remove(dishEntity);
    await dbContext.SaveChangesAsync();
    return TypedResults.NoContent();
}).WithName("Delete the Dish");


await app.RunAsync();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
