using Microsoft.EntityFrameworkCore;
using StudentManagementApp.Models;

var builder = WebApplication.CreateBuilder(args);



// Add controllers
builder.Services.AddControllers();

// Enable Swagger (API testing UI)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//  Configure Entity Framework Core with SQL Server
builder.Services.AddDbContext<StudentContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

//  Allow React frontend (running on localhost:3000)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp",
        policy =>
        {
            policy.WithOrigins("http://localhost:3000") // React default dev port
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});


var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Enable CORS for React
app.UseCors("AllowReactApp");

app.UseAuthorization();

app.MapControllers();


app.Run();
