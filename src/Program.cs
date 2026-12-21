using OledStats;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<OledStatsOptions>(builder.Configuration.GetSection("OledStats"));
builder.Services.Configure<FastClockOptions>(builder.Configuration.GetSection("OledStats:FastClock"));
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(5) });
builder.Services.AddSingleton<FastClockClient>();
builder.Services.AddSingleton<SystemStatsCollector>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
