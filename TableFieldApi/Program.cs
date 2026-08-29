using TableFieldApi.Infrastructure;
using TableFieldApi.Options;
using TableFieldApi.Repositories;
using TableFieldApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.Configure<DataFileOptions>(builder.Configuration.GetSection(DataFileOptions.SectionName));

builder.Services.AddSingleton<ITableRepository, TableRepository>();
builder.Services.AddSingleton<IFieldRepository, FieldRepository>();

builder.Services.AddScoped<ITableService, TableService>();
builder.Services.AddScoped<IFieldService, FieldService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    options.IncludeXmlComments(xmlPath);
});

var app = builder.Build();

// Force eager construction so a missing/malformed data file fails startup instead of the first request.
app.Services.GetRequiredService<ITableRepository>();
app.Services.GetRequiredService<IFieldRepository>();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Exposes the implicit top-level Program class to WebApplicationFactory<Program> in the test project.
public partial class Program { }
