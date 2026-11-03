using WorkSync.Api.Data;
using WorkSync.Contracts;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=worksync-server.db"));

var app = builder.Build();

app.MapGet("/", () => "WorkSync API running");

app.MapPost("/pushChanges", async (List<WorkOrderDto> changes, AppDbContext db) =>
{
    var now = DateTime.UtcNow;
    var applied = new List<string>();
    var rejected = new List<string>();
    foreach (var dto in changes)
    {
        var existing = await db.WorkOrders.FindAsync(dto.Id);
        if (existing is null)
        {
            existing = new WorkOrderEntity { Id = dto.Id };
            db.WorkOrders.Add(existing);
        }
        else if (existing.LastModifiedUtc > dto.LastModifiedUtc)
        {
            rejected.Add(dto.Id);
            continue;
        }
        existing.Title = dto.Title;
        existing.Description = dto.Description;
        existing.Status = dto.Status;
        existing.AssignedTo = dto.AssignedTo;
        existing.LastModifiedUtc = dto.LastModifiedUtc;
        existing.ModifiedBy = dto.ModifiedBy;
        existing.IsDeleted = dto.IsDeleted;
        existing.ServerUpdatedUtc = now;
        applied.Add(dto.Id);
    }
    await db.SaveChangesAsync();
    return Results.Ok(new PushResult(applied, rejected, now));
});

app.MapGet("/changes", async (DateTime? since, AppDbContext db) =>
{
    // Query-string dates bind as local time, so convert back to UTC before comparing.
    var cutoff = since?.ToUniversalTime() ?? DateTime.MinValue;
    var now = DateTime.UtcNow;
    var items = await db.WorkOrders
        .Where(w => w.ServerUpdatedUtc > cutoff && w.ServerUpdatedUtc <= now)
        .OrderBy(w => w.ServerUpdatedUtc)
        .Select(w => new WorkOrderDto
        {
            Id = w.Id,
            Title = w.Title,
            Description = w.Description,
            Status = w.Status,
            AssignedTo = w.AssignedTo,
            LastModifiedUtc = DateTime.SpecifyKind(w.LastModifiedUtc, DateTimeKind.Utc),
            ModifiedBy = w.ModifiedBy,
            IsDeleted = w.IsDeleted
        })
        .ToListAsync();

    return Results.Ok(new PullResult(items, now));
});

app.Run();