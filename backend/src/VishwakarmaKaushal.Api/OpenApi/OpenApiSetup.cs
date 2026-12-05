using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace VishwakarmaKaushal.Api.OpenApi;

/// <summary>
/// OpenAPI document (/openapi/v1.json) and Swagger UI (/swagger), Development only.
/// Protected endpoints are marked with the Bearer scheme, so Swagger's "Authorize" button can be used with the
/// accessToken returned by POST /api/v1/auth/otp/verify.
/// </summary>
internal static class OpenApiSetup
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Vishwakarma Kaushal API",
                    Version = "v1",
                    Description =
                        "Sign in: POST /api/v1/auth/otp/request, then POST /api/v1/auth/otp/verify with code 010101 " +
                        "(development). Copy accessToken into Authorize. Dev admin: 9999999999.",
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Paste the accessToken from /api/v1/auth/otp/verify (without the word Bearer).",
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
                if (requiresAuth)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
                    });
                }

                return Task.CompletedTask;
            });
        });

    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        app.MapOpenApi();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Vishwakarma Kaushal API v1");
            options.RoutePrefix = "swagger";
            options.DocumentTitle = "Vishwakarma Kaushal API";
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
        });
        return app;
    }
}
