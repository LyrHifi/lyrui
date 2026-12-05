using LyrHifi.Ui.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;

namespace LyrHifi.Ui.Services;

/// <summary>Registers the services of the interface.</summary>
public static class UiServiceCollectionExtensions
{
    /// <summary>
    /// Registers FluentUI, the texts and the services of the interface. The host registers in addition the
    /// <see cref="HttpClient"/> of the server API with its cookies, an <see cref="ILiveChannel"/> with its
    /// <see cref="IPlayerChannel"/>, an <see cref="IUiLanguage"/> and an <see cref="IFileSaver"/>. A host that drives the
    /// volume of its own player registers its <see cref="IPlayerVolumes"/> after this call.
    /// </summary>
    /// <param name="services">The services of the host.</param>
    /// <returns><paramref name="services"/>.</returns>
    public static IServiceCollection AddLyrUi(this IServiceCollection services)
    {
        services.AddFluentUIComponents(configuration =>
        {
            configuration.Toast.Position = ToastPosition.TopEnd;
            configuration.Toast.PauseOnHover = false;
            configuration.Toast.PauseOnWindowBlur = false;
            configuration.Toast.HorizontalOffset = 16;
            // The layout spaces the fields, and a message bar stays as long as what it reports.
            configuration.DefaultStyles.FluentFieldClass = null;
            configuration.DefaultValues.For<FluentMessageBar>().Set(bar => bar.AllowDismiss, false);
            configuration.Localizer = new FluentTexts();
        });
        services.AddLocalization();
        services.AddScoped<AuthState>();
        services.AddScoped<LyrDspApi>();
        services.AddScoped<IPlayerControlApi>(provider => provider.GetRequiredService<LyrDspApi>());
        services.AddScoped<ServerPlayerVolumes>();
        services.AddScoped<IPlayerVolumes>(provider => provider.GetRequiredService<ServerPlayerVolumes>());
        services.AddScoped<LiveState>();
        services.AddScoped<ProfileDraft>();
        services.AddScoped<PageScript>();
        services.AddScoped<LanguageChoice>();
        services.AddScoped<Toasts>();
        services.AddScoped<Formats>();
        return services;
    }
}
