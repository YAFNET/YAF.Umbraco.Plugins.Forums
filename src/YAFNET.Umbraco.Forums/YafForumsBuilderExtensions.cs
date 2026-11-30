using Autofac;
using Autofac.Extensions.DependencyInjection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Umbraco.Cms.Web.Common.ApplicationBuilder;

using YAF.Core.Extensions;
using YAF.RazorPages;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

using YAF.Umbraco.Forums.Identity;
using YAF.Umbraco.Forums.Middleware;

namespace YAF.Umbraco.Forums;

/// <summary>
/// Adds YAF.NET to an Umbraco site.
/// </summary>
public static class YafForumsBuilderExtensions
{
    /// <summary>
    /// Adds the YAF.NET forum (under <c>/Forums</c>) to the Umbraco site, with single sign-on through Umbraco Members.
    /// Call it in <c>Program.cs</c> before <c>builder.Build()</c>.
    /// </summary>
    /// <remarks>
    /// YAF needs Autofac as the service provider, this replaces the default service provider of the host.
    /// </remarks>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The builder.</returns>
    public static WebApplicationBuilder AddYafForums(this WebApplicationBuilder builder)
    {
        builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder => containerBuilder.RegisterYafModules());
        builder.Host.ConfigureYafLogging();

        builder.Services.AddYafForums(builder.Configuration, builder.Environment);

        return builder;
    }

    /// <summary>
    /// Adds the YAF.NET services with Umbraco Members as the accounts: YAF's <c>AddYafCore</c> with the identity of
    /// the host (no YAF cookie, the member cookie is the login), without YAF's global request localization.
    /// </summary>
    private static IServiceCollection AddYafForums(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.Configure<YafForumsOptions>(configuration.GetSection(YafForumsOptions.SectionName));

        services.AddRazorPages(
            options => options.Conventions.AddAreaPageRoute(YafForumsOptions.Area, "/SiteMap", $"/{YafForumsOptions.Area}/Sitemap.xml"))
            .AddYafRazorPages((Microsoft.AspNetCore.Hosting.IWebHostEnvironment)environment);

        // the identity of the YAF users without a cookie scheme, Umbraco's member cookie is the login;
        // before AddYafCore, which keeps the services that are registered already (the sign-in manager of the bridge)
        services.AddIdentityCore<AspNetUsers>(options => options.Stores.MaxLengthForKeys = 128)
            .AddUserManager<AspNetUserManager<AspNetUsers>>()
            .AddRoles<AspNetRoles>()
            .AddSignInManager<MemberBridgeSignInManager>()
            .AddDefaultTokenProviders();

        AddYafCoreWithoutGlobalLocalization(services, configuration);

        services.PostConfigure<BoardConfiguration>(
            options =>
            {
                options.Area = YafForumsOptions.Area;

                // Umbraco Members are the accounts: YAF links its login to Account/Login (redirected to the member
                // login page by AccountRedirectMiddleware) instead of its login box, and hides its own password,
                // two-factor, email, account deletion and user creation/import features. It also does not register
                // its service worker and web manifest, so they don't take over the Umbraco site.
                options.HostManagesAccounts = true;
            });

        services.Configure<UmbracoPipelineOptions>(
            options => options.AddFilter(
                new UmbracoPipelineFilter("YAF.NET Forums")
                {
                    PrePipeline = YafPipeline.PrePipeline,
                    PostPipeline = YafPipeline.PostPipeline,
                    PostMapEndpoints = YafPipeline.MapEndpoints
                }));

        return services;
    }

    /// <summary>
    /// <c>AddYafCore</c> sets YAF's languages as the request cultures of the whole application. Umbraco keeps its own:
    /// YAF's languages are only used for the forum requests (<c>UseYafCoreForArea</c>).
    /// </summary>
    private static void AddYafCoreWithoutGlobalLocalization(IServiceCollection services, IConfiguration configuration)
    {
        var localizationOptions = services.Where(IsRequestLocalizationOptions).ToHashSet();

        services.AddYafCore(configuration, $"/{YafForumsOptions.Area}", useHostIdentity: true);

        foreach (var descriptor in services.Where(d => IsRequestLocalizationOptions(d) && !localizationOptions.Contains(d)).ToList())
        {
            services.Remove(descriptor);
        }
    }

    private static bool IsRequestLocalizationOptions(ServiceDescriptor descriptor) =>
        descriptor.ServiceType == typeof(IConfigureOptions<RequestLocalizationOptions>);
}
