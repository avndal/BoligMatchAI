using BoligLibary;
using BoligLibary.Chatbot;
using BoligLibary.Scraping;
using System;
using System.Net.Http.Headers;
using BoligLibary.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Add services to the container.
builder.Services.Configure<BoligsidenScraperOptions>(configuration.GetSection("BoligsidenScraper"));
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<PropertyRepository>();
builder.Services.AddScoped<AuthenticateUser>();
builder.Services.AddSingleton<IBoligsidenScraperOptionsStore>(sp =>
{
    var options = sp.GetRequiredService<IOptions<BoligsidenScraperOptions>>().Value;
    return new InMemoryBoligsidenScraperOptionsStore(options);
});

builder.Services.AddHttpClient<ChatbotService>(client =>
{
    client.BaseAddress = new Uri("https://api.openai.com/");

    var apiKey = builder.Configuration["OpenAI:ApiKey"]
                 ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");


    if (string.IsNullOrEmpty(apiKey))
        throw new InvalidOperationException("OpenAI:ApiKey is not configured.");

    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", apiKey);
    client.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});





builder.Services.AddDbContext<BoligMatchDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("BoligAPI")));


builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "AllowAll",
                      policy =>
                      {
                          policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
                      });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
