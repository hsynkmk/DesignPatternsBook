using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Patterns.OptionsPattern;

public class ReminderOptions
{
    public const string Section = "Reminders";

    [Range(1, 60)]
    public int GraceDays { get; set; } = 7;

    [Required, EmailAddress]
    public string Sender { get; set; } = "";
}

public class Reminders(IOptions<ReminderOptions> options)
{
    private readonly ReminderOptions _options = options.Value;

    public bool IsDue(int daysOverdue) => daysOverdue > _options.GraceDays;
}

public static class ReminderRegistration
{
    public static IServiceCollection AddReminders(this IServiceCollection services)
    {
        services.AddOptions<ReminderOptions>()
            .BindConfiguration(ReminderOptions.Section)
            .ValidateDataAnnotations()
            .Validate(options => !options.Sender.EndsWith("@example.com"), "Set a real sender address.")
            .ValidateOnStart();
        services.AddSingleton<Reminders>();
        return services;
    }
}

public class OptionsTests
{
    private static IHost BuildHost(params (string Key, string Value)[] settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration.AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => (string?)s.Value));
        builder.Services.AddReminders();
        return builder.Build();
    }

    [Fact]
    public async Task Settings_are_bound_and_defaults_stay()
    {
        using var host = BuildHost(("Reminders:Sender", "billing@shop.test"));
        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.True(host.Services.GetRequiredService<Reminders>().IsDue(8));
    }

    [Fact]
    public async Task A_wrong_setting_stops_the_start()
    {
        using var host = BuildHost(("Reminders:Sender", "nobody"), ("Reminders:GraceDays", "0"));

        var error = await Assert.ThrowsAsync<OptionsValidationException>(
            () => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Equal(2, error.Failures.Count());
    }

    [Fact]
    public void A_unit_test_needs_no_configuration()
    {
        var reminders = new Reminders(Options.Create(new ReminderOptions { GraceDays = 3 }));

        Assert.True(reminders.IsDue(4));
    }

    [Fact]
    public void Named_options_hold_several_sets_of_the_same_kind()
    {
        var services = new ServiceCollection();
        services.Configure<ReminderOptions>("private", options => options.GraceDays = 7);
        services.Configure<ReminderOptions>("business", options => options.GraceDays = 30);
        var monitor = services.BuildServiceProvider().GetRequiredService<IOptionsMonitor<ReminderOptions>>();

        Assert.Equal(30, monitor.Get("business").GraceDays);
    }
}
