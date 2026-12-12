using System.Net;
using CompanyScorecard.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Architecture.Tests;

/// <summary>Varsayılan ret: her uç nokta bir yetki politikası ya da açık AllowAnonymous taşır (docs/security.md).</summary>
public sealed class EndpointAuthorizationTests
{
    [Fact]
    public void Endpoints_EachHaveAPolicyOrExplicitAllowAnonymous()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Testing"));
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        Assert.NotEmpty(endpoints);
        var unguarded = endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null
                && !e.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(a => a.Policy is not null || a.Roles is not null))
            .Select(e => e.RoutePattern.RawText)
            .ToList();

        Assert.True(unguarded.Count == 0, $"Politikasız uç nokta: {string.Join(", ", unguarded)}");
    }

    [Fact]
    public void StateChangingEndpoints_RequireAntiforgery()
    {
        // spec 0002, AC-12: durum değiştiren (GET/HEAD dışı) her uç nokta CSRF denetimi taşır.
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Testing"));
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        var stateChanging = endpoints
            .Where(e => e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Any(m => m is not "GET" and not "HEAD") ?? false)
            .ToList();
        Assert.NotEmpty(stateChanging);
        var unprotected = stateChanging
            .Where(e => e.Metadata.GetMetadata<CsrfProtectedMetadata>() is null)
            .Select(e => e.RoutePattern.RawText)
            .ToList();

        Assert.True(unprotected.Count == 0, $"CSRF denetimi olmayan uç nokta: {string.Join(", ", unprotected)}");
    }

    [Fact]
    public async Task UnauthenticatedRequest_Returns401_NotARedirect()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Testing"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/api/anything", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
