using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Api.Data;
using OnlineShop.Api.Interfaces;
using OnlineShop.Api.Services;
using OnlineShop.Api.Helpers;
using OnlineShop.Api.Middleware;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(o =>
{
    o.ModelBindingMessageProvider.SetValueIsInvalidAccessor(v => $"مقدار «{v}» معتبر نیست.");
    o.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(f => $"مقدار {f} باید عدد باشد.");
    o.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(() => "بدنه درخواست الزامی است.");
    o.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(f => $"مقدار {f} نامعتبر است.");
    o.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(f => $"مقدار {f} الزامی است.");
})

.AddJsonOptions(o =>
{
    o.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter());
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter());
    o.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeConverter());
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste only the JWT token. Swagger adds the 'Bearer ' prefix."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });

    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Online Shop API",
        Version = "v1",
        Description = "Backend for the online shop"
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static string Ip(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    options.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        Ip(ctx), _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

    options.AddPolicy("register", ctx => RateLimitPartition.GetFixedWindowLimiter(
        Ip(ctx), _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 5, Window = TimeSpan.FromHours(1), QueueLimit = 0 }));

    options.AddPolicy("mail", ctx => RateLimitPartition.GetFixedWindowLimiter(
        Ip(ctx), _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 3, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            context.HttpContext.Response.Headers.RetryAfter = ((int)retry.TotalSeconds).ToString();

        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "تعداد درخواست‌ها زیاد است. کمی بعد دوباره تلاش کنید." }, token);
    };
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.AddScoped<IPasswordService, PasswordService>();

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

builder.Services.AddScoped<ITokenService, TokenService>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
    options.AddPolicy("frontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()));

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("Missing 'Jwt' section in configuration.");

if ( string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32) 
    throw new InvalidOperationException
        ("Jwt:Key is missing or shorter than 32 characters. Set it with dotnet user-secrets.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),

            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,

            ValidateAudience = true,
            ValidAudience = jwt.Audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(idText, out var userId))
                {
                    context.Fail("invalid user id");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                var user = await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.IsActive, u.Role, u.PasswordChangedAt, u.SessionsValidAfter })
                    .FirstOrDefaultAsync();

                if (user is null || !user.IsActive)
                {
                    context.Fail("user disabled or missing");
                    return;
                }

                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll(ClaimTypes.Role).ToList())
                        identity.RemoveClaim(claim);

                    identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.ToString()));
                }
                
                var iatText = context.Principal?.FindFirst("iat")?.Value;

                if (long.TryParse(iatText, out var issuedAt))
                {
                    long Seconds(DateTime? date) => date is null
                        ? 0
                        : new DateTimeOffset(
                            DateTime.SpecifyKind(date.Value, DateTimeKind.Utc)
                        ).ToUnixTimeSeconds();

                    var cutoff = Math.Max(
                        Seconds(user.PasswordChangedAt),
                        Seconds(user.SessionsValidAfter)
                    );

                    if (issuedAt < cutoff)
                    {
                        context.Fail("session ended");
                        return;
                    }
                }
            }
        };
    });    

builder.Services.AddAuthorization();

builder.Services.AddScoped<IPaymentService, FakePaymentService>();

builder.Services.Configure<CheckoutSettings>(builder.Configuration.GetSection("Checkout"));

builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));

if (string.Equals(builder.Configuration["Email:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else
    builder.Services.AddScoped<IEmailSender, LogEmailSender>();

builder.Services.AddScoped<IAccountTokenService, AccountTokenService>();

builder.Services.AddScoped<IAccountMailService, AccountMailService>();

builder.Services.AddScoped<IOrderLifecycleService, OrderLifecycleService>();

builder.Services.AddHostedService<PendingOrderExpiryService>();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    await DbSeeder.SeedAsync(db, app.Configuration);
}
    
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("frontend");

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/swagger"));

app.MapControllers();

app.Run();