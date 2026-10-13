using WorkSync.Api.Data;
using WorkSync.Contracts;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=worksync-server.db"));

var app = builder.Build();

app.MapGet("/", () => "WorkSync API running");

// Week 1 stub. Week 2 adds operation type and saves to the database.
app.MapPost("/pushChanges", (List<WorkOrderDto> changes) =>
    Results.Ok(new { received = changes.Count }));

app.MapGet("/changes", async (DateTime? since, AppDbContext db) =>
{
    var cutoff = since ?? DateTime.MinValue;
    var items = await db.WorkOrders
        .Where(w => w.ServerUpdatedUtc > cutoff)
        .Select(w => new WorkOrderDto
        {
            Id = w.Id,
            Title = w.Title,
            Description = w.Description,
            Status = w.Status,
            AssignedTo = w.AssignedTo,
            LastModifiedUtc = w.LastModifiedUtc,
            ModifiedBy = w.ModifiedBy,
            IsDeleted = w.IsDeleted
        })
        .ToListAsync();

    return Results.Ok(items);
});

app.Run();