using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace DiyanetNamazVakti.Api.WebCommon.Extensions;

public static class OpenApiExtension
{
    /// <summary>
    /// Registers one OpenAPI document per API version (document name == ApiExplorer GroupName, e.g. "v1", "v2").
    /// New versions are discovered automatically. Asp.Versioning.OpenApi is not used because
    /// it still targets Microsoft.OpenApi 2.x (https://github.com/dotnet/aspnet-api-versioning/issues/1239).
    /// </summary>
    public static IServiceCollection ConfigureOpenApi(this IServiceCollection services)
    {
        services.AddOpenApiCore();
        services.AddSingleton<IAdditionalOpenApiDocumentNameResolver, ApiVersionDocumentNameResolver>();

        // Applied to every document, including the ones created through the resolver above.
        services.ConfigureAll<OpenApiOptions>(options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                var provider = context.ApplicationServices.GetRequiredService<IApiVersionDescriptionProvider>();
                var description = provider.ApiVersionDescriptions.FirstOrDefault(d => d.GroupName == context.DocumentName);

                document.Info = new OpenApiInfo
                {
                    Title = "AwqatSalah - Diyanet Namaz Vakti Api",
                    Version = description?.ApiVersion.ToString() ?? context.DocumentName,
                    Description = description is { IsDeprecated: true }
                        ? "This API version has been deprecated. Please use one of the new APIs available from the explorer."
                        : null
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Description = "JWT containing userid claim",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer"
                };

                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });

                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static IEndpointRouteBuilder MapOpenApiWithVersioning(this IEndpointRouteBuilder app, IApiVersionDescriptionProvider provider)
    {
        app.MapOpenApi();

        app.MapScalarApiReference(options =>
        {
            options.WithTitle("AwqatSalah - Diyanet Namaz Vakti Api");
            foreach (var description in provider.ApiVersionDescriptions.Reverse())
            {
                options.AddDocument(description.GroupName, description.GroupName.ToUpperInvariant());
            }
        });

        return app;
    }

    private sealed class ApiVersionDocumentNameResolver(IApiVersionDescriptionProvider provider) : IAdditionalOpenApiDocumentNameResolver
    {
        public IEnumerable<string> ResolveDocumentNames() => provider.ApiVersionDescriptions.Select(d => d.GroupName);
    }
}
