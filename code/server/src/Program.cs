using UCB_Hold.Server.Bootstrap;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args).AddServer();
var app = builder.Build();
await app.EnsureRowLevelSecurityAsync();
app.UseServerPipeline();

await app.RunAsync();
