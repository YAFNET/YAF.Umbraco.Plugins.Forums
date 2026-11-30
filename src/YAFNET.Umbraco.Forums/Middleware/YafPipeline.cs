using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

using YAF.Core.Extensions;
using YAF.Types.Interfaces;

namespace YAF.Umbraco.Forums.Middleware;

/// <summary>
/// Adds YAF to the Umbraco pipeline. Umbraco already adds routing, static files, authentication and authorization;
/// YAF's <c>UseYafCoreForArea</c> runs the YAF middlewares only for forum requests.
/// </summary>
internal static class YafPipeline
{
    /// <summary>
    /// Runs before any Umbraco middleware: connects YAF to the Autofac container.
    /// </summary>
    public static void PrePipeline(IApplicationBuilder app)
    {
        app.RegisterAutofac();

        UseForumImageFallback(app);
    }

    /// <summary>
    /// The Razor Class Library ships its images below the area (<c>/Forums/images</c>), but YAF links them
    /// without the area (<c>/images/Logos/YAFLogo.svg</c>). Missing <c>/images/*</c> files are served from the area
    /// folder. Runs before the static files middleware, files of the site itself always win.
    /// </summary>
    private static void UseForumImageFallback(IApplicationBuilder app)
    {
        var fileProvider = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider;
        var imagesPath = new PathString("/images");
        var areaPath = new PathString($"/{YafForumsOptions.Area}");

        app.Use(
            (context, next) =>
            {
                var path = context.Request.Path;

                if (path.StartsWithSegments(imagesPath)
                    && !fileProvider.GetFileInfo(path.Value!).Exists
                    && fileProvider.GetFileInfo(areaPath.Add(path).Value!).Exists)
                {
                    context.Request.Path = areaPath.Add(path);
                }

                return next(context);
            });
    }

    /// <summary>
    /// Runs after authentication and authorization, before the endpoints: the YAF middlewares for forum requests,
    /// with the member login redirect and the creation of the forum users of the members.
    /// </summary>
    public static void PostPipeline(IApplicationBuilder app)
    {
        app.UseYafCoreForArea(
            app.ApplicationServices.GetRequiredService<IServiceLocator>(),
            configureForumRequests: forum =>
            {
                forum.UseMiddleware<AccountRedirectMiddleware>();

                // before anything loads the page user, so the first forum visit of a member is not shown as guest
                forum.UseMiddleware<MemberProvisioningMiddleware>();
            });
    }

    /// <summary>
    /// Maps the YAF endpoints that are not discovered automatically.
    /// </summary>
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapRazorPages();
        endpoints.MapYafHubs();
    }
}
