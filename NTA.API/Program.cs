using Microsoft.EntityFrameworkCore;
using NTA.API;
using NTA.INFRASTRUCTURE.data;

// NTA.API — the cloud door for club workstations:
//   GET  api/licence    who this branch key belongs to and what its tier unlocks (from cloud Master)
//   POST api/sync/push  one table's changed rows from a branch → the tenant's cloud database
//   POST api/email/send one approved email, sent from this server's mail account (EmailSettings)
//   POST api/photos     an athlete photo, stored on Cloudinary with this server's secret (PhotoSettings)
// Tenants, branches and keys are created in the Provider Console (local Master), then synced to
// the cloud Master this API reads (ConnectionStrings:MasterCloud).

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<MasterCrmDbContext>(options =>
    options.UseSqlServer(
            builder.Configuration.GetConnectionString("MasterCloud"),
            sql => sql.EnableRetryOnFailure(3))
        .AddInterceptors(new AuditSaveChangesInterceptor()));
builder.Services.AddScoped<BranchKeyAuthenticator>();
builder.Services.AddScoped<ClubFacts>();
builder.Services.AddSingleton<EmailSettings>();
builder.Services.AddSingleton<PhotoSettings>();
builder.Services.AddHttpClient<CloudinaryClient>(http => http.Timeout = TimeSpan.FromSeconds(40));

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Any error a controller didn't handle still answers in words, never as a bare crash.
app.UseExceptionHandler(errors => errors.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "The cloud service hit an unexpected error. Nothing was changed by it; try again, and tell the provider if it keeps happening." });
}));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => "NTA CRMS API is running.");

app.Run();
