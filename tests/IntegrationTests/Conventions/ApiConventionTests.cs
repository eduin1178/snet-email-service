using System.Net;
using System.Text.Json;
using Core.Shared.Http;
using IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Conventions;

public sealed class ApiConventionTests(ApiFactory factory) : IntegrationTest(factory)
{
    // Regla del proyecto: todo endpoint declara un permiso (RequirePermission) o AllowAnonymous explícito.
    [Fact]
    public void EveryEndpoint_DeclaresAuthorizationOrAllowAnonymous()
    {
        var endpoints = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        var undeclared = endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null
                        && e.Metadata.GetOrderedMetadata<IAuthorizeData>().Count == 0)
            .Select(e => e.DisplayName ?? e.RoutePattern.RawText)
            .ToList();

        undeclared.ShouldBeEmpty("todo endpoint debe declarar RequirePermission o AllowAnonymous");
    }

    [Fact]
    public async Task UnknownApiRoute_Returns404InsteadOfSpa()
    {
        var response = await Client.GetAsync("/api/v1/does-not-exist", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_Returns200()
    {
        var response = await Client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ExceptionHandler_MapsConcurrencyConflictTo409Problem()
    {
        var (status, problem) = await HandleAsync(new DbUpdateConcurrencyException("conflicto"));

        status.ShouldBe(StatusCodes.Status409Conflict);
        problem.RootElement.GetProperty("code").GetString().ShouldBe("common.concurrency_conflict");
        problem.RootElement.TryGetProperty("traceId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ExceptionHandler_HidesDetailsOfUnexpectedErrors()
    {
        var (status, problem) = await HandleAsync(new InvalidOperationException("secreto interno"));

        status.ShouldBe(StatusCodes.Status500InternalServerError);
        problem.RootElement.GetRawText().ShouldNotContain("secreto interno");
        problem.RootElement.GetProperty("code").GetString().ShouldBe("common.unexpected");
    }

    private async Task<(int Status, JsonDocument Problem)> HandleAsync(Exception exception)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Response.Body = new MemoryStream();
        var handler = scope.ServiceProvider.GetServices<IExceptionHandler>().Single(h => h.GetType().Name == "ApiExceptionHandler");

        (await handler.TryHandleAsync(context, exception, Ct)).ShouldBeTrue();

        context.Response.Body.Position = 0;
        return (context.Response.StatusCode, await JsonDocument.ParseAsync(context.Response.Body, cancellationToken: Ct));
    }
}
