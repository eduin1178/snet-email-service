using Core.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Host delgado: solo composición. La lógica vive en Core (ver skill `background-messaging`).
builder.AddServiceDefaults();
builder.AddPersistence();

var app = builder.Build();

app.MapDefaultEndpoints();

app.Run();
