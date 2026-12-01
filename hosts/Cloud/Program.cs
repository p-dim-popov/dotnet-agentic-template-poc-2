using Platform.Http;
using Platform.Kernel;

var builder = WebApplication.CreateBuilder(args);
builder.AddModules(typeof(Program).Assembly);

var app = builder.Build();
app.MapModules();
app.Run();

namespace Cloud
{
    /// <summary>Names this host's assembly for the host tests.</summary>
    public sealed class CloudHost;
}
