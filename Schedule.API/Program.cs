using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Schedule.API.Infrastructure;
using Schedule.API.Mapping;
using Schedule.BLL.Extensions;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// BLL (включає DAL, UoW, AutoMapper BLL-профіль, сервіси)
builder.Services.AddBusinessLayer(
    builder.Configuration.GetConnectionString("ScheduleDb")!
);

// AutoMapper — PL профіль окремо від BLL профілю
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<ApiMappingProfile>());

// JwtHelper як singleton — не залежить від запиту
builder.Services.AddSingleton<JwtHelper>();

// JWT автентифікація
var jwtSecret = builder.Configuration["JwtSettings:Secret"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();