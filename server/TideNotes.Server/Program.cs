using Tide.Asgard.AspNetCore.Authentication;
using Tide.Asgard.AspNetCore.Authentication.SetupHelpers;
using Tide.Asgard.AspNetCore.Authentication.TokenExchange;
using Tide.Asgard.Core.PolicyHelpers;
using TideNotes.Server.Notes;

// Loads the repo's gitignored .env (e.g. Agent__ApiKey) into environment variables. Real env vars win.
DotNetEnv.Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails(); // required by UseExceptionHandler
builder.AddAsgard(options => options.RequireHttpsMetadata = false) // local dev only; set true behind TLS
    .RequireTokenBinding(options => options.SupportBindings = Binding.DPoP); // only DPoP-bound tokens are accepted

// The one policy every note is locked under. Lock and unlock both need it, so it allows both.
// Tags on each note ("note") map to the realm roles _tide_note.encrypt / _tide_note.decrypt.
var vendorId = builder.Configuration["Keycloak:vendorId"]
    ?? throw new InvalidOperationException("Keycloak:vendorId is missing - see README step 2.");
var policy = new PolicyBuilder(vendorId, "SimpleTagBasedDecryption:1");
policy.BypassExplicitUserConsent();
policy.UseForEncyption();
policy.UseForDecryption();
builder.Services.AddSingleton(new NotesPolicy("tide-notes-v1", policy.BuildPolicy()));

var notesDb = builder.Configuration.GetConnectionString("Notes") ?? "Data Source=notes.db";
builder.Services.AddSqlite<NotesDbContext>(notesDb);
builder.Services.AddScoped<NotesService>();
builder.Services.AddScoped<TidecloakPolicyProvider>();
builder.Services.AddScoped<TideNoteCrypto>();
builder.Services.AddHttpContextAccessor();

// The agent's LLM: any OpenAI-compatible endpoint (Ollama, OpenAI, Azure OpenAI, Anthropic, Gemini, vLLM, ...).
// Which one is configuration only: Agent:Endpoint, Agent:Model, Agent:ApiKey.
builder.AddNotesAgent();

var app = builder.Build();

// Creates the database and its tables if they don't exist. No migrations: after changing the model, delete notes.db.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotesDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler(); // required by Asgard, which reports its errors through it
app.UseDefaultFiles();     // the frontend, built by client/ into wwwroot
app.UseStaticFiles();
app.UseTide_over_DPoP(builder.Configuration, "browser-login-page"); // public client the frontend logs in with
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("index.html"); // lets the SPA handle /auth/redirect after login

app.Run();
