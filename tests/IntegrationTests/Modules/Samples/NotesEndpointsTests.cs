using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Modules.Samples;
using Core.Shared.Pagination;
using IntegrationTests.Infrastructure;
using JasperFx.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Tracking;

namespace IntegrationTests.Modules.Samples;

public sealed class NotesEndpointsTests(ApiFactory factory) : IntegrationTest(factory)
{
    private const string Notes = "/api/v1/samples/notes";

    [Fact]
    public async Task Create_WithValidTitle_Returns201WithLocationAndAuditDate()
    {
        var response = await Client.PostAsJsonAsync(Notes, new CreateNote.Request("Mi nota"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateNote.Response>(Ct);
        body!.Title.ShouldBe("Mi nota");
        body.CreatedAt.ShouldBe(Factory.Clock.GetUtcNow());
        response.Headers.Location!.ToString().ShouldBe($"{Notes}/{body.Id}");
    }

    [Fact]
    public async Task Create_WithEmptyTitle_Returns400WithTitleField()
    {
        var response = await Client.PostAsJsonAsync(Notes, new CreateNote.Request(""), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var problem = await ReadJsonAsync(response);
        problem.RootElement.GetProperty("errors").TryGetProperty("title", out _).ShouldBeTrue();
        problem.RootElement.TryGetProperty("traceId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Create_PublishesEventThatTheWorkerQueueProcesses()
    {
        IHost host = Factory.Services.GetRequiredService<IHost>();
        HttpResponseMessage? response = null;

        var session = await host.TrackActivity()
            .IncludeExternalTransports()
            .Timeout(30.Seconds())
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await Client.PostAsJsonAsync(Notes, new CreateNote.Request("Para el worker"), Ct)));

        response!.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreateNote.Response>(Ct);
        // La cola puede traer eventos de tests anteriores: se busca el de esta nota.
        session.Executed.MessagesOf<NoteCreatedDomainEvent>().ShouldContain(e => e.NoteId == created!.Id);

        await using var db = Factory.CreateDbContext();
        var note = await db.Set<Note>().SingleAsync(n => n.Id == created!.Id, Ct);
        note.ProcessedAt.ShouldBe(Factory.Clock.GetUtcNow());
    }

    [Fact]
    public async Task Get_ExistingNote_Returns200()
    {
        var created = await CreateNoteAsync("Existente");

        var note = await Client.GetFromJsonAsync<GetNote.Response>($"{Notes}/{created.Id}", Ct);

        note!.Id.ShouldBe(created.Id);
        note.Title.ShouldBe("Existente");
    }

    [Fact]
    public async Task Get_UnknownNote_Returns404ProblemWithCodeAndTraceId()
    {
        var response = await Client.GetAsync($"{Notes}/{Guid.CreateVersion7()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        using var problem = await ReadJsonAsync(response);
        problem.RootElement.GetProperty("code").GetString().ShouldBe(NoteErrors.NotFound.Code);
        problem.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task List_PaginatesByCursorFromNewestToOldest()
    {
        var first = await CreateNoteAsync("Primera");
        var second = await CreateNoteAsync("Segunda");
        var third = await CreateNoteAsync("Tercera");

        var page1 = await Client.GetFromJsonAsync<CursorPage<ListNotes.Item>>($"{Notes}?pageSize=2", Ct);
        var page2 = await Client.GetFromJsonAsync<CursorPage<ListNotes.Item>>(
            $"{Notes}?pageSize=2&cursor={page1!.NextCursor}", Ct);

        page1.Items.Select(i => i.Id).ShouldBe([third.Id, second.Id]);
        page1.NextCursor.ShouldBe(second.Id);
        page2!.Items.Select(i => i.Id).ShouldBe([first.Id]);
        page2.NextCursor.ShouldBeNull();
    }

    [Fact]
    public async Task List_WithPageSizeOutOfRange_Returns400WithPageSizeField()
    {
        var response = await Client.GetAsync($"{Notes}?pageSize=0", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var problem = await ReadJsonAsync(response);
        problem.RootElement.GetProperty("errors").TryGetProperty("pageSize", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ConcurrentUpdates_SecondSaveFailsByXmin()
    {
        var created = await CreateNoteAsync("Concurrente");
        await using var db1 = Factory.CreateDbContext();
        await using var db2 = Factory.CreateDbContext();
        var copy1 = await db1.Set<Note>().SingleAsync(n => n.Id == created.Id, Ct);
        var copy2 = await db2.Set<Note>().SingleAsync(n => n.Id == created.Id, Ct);

        db1.Entry(copy1).Property(n => n.Title).CurrentValue = "Cambio 1";
        await db1.SaveChangesAsync(Ct);
        db2.Entry(copy2).Property(n => n.Title).CurrentValue = "Cambio 2";

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync(Ct));
    }

    private async Task<CreateNote.Response> CreateNoteAsync(string title)
    {
        // Avanza el reloj para que cada nota tenga una fecha distinta y el orden sea estable.
        Factory.Clock.Advance(TimeSpan.FromSeconds(1));
        var response = await Client.PostAsJsonAsync(Notes, new CreateNote.Request(title), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateNote.Response>(Ct))!;
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(Ct), cancellationToken: Ct);
}
