// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Tests.Fixtures;

using Microsoft.Extensions.DependencyInjection;

namespace AnyCli.Tests;

public class ScopedLifetimeTests
{
    [Test]
    public async Task ScopedDependency_IsSharedWithinRunAndDisposedAfterRun()
    {
        var tracker = new ScopedTracker();
        using var provider = CreateProvider(services =>
        {
            services.AddSingleton(tracker);
            services.AddScoped<ScopedResource>();
            services.AddScoped<ScopedConsumer>();
            services.AddTransient<ScopedCommand>();
        });
        var app = CreateApp(
            provider,
            commands => commands.AddCommand<ScopedCommand>("run"));

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("same");
        await Assert.That(result.Error).IsEmpty();
        await Assert.That(tracker.Created).IsEqualTo(1);
        await Assert.That(tracker.Disposed).IsEqualTo(1);
    }

    [Test]
    public async Task ScopedDependency_IsRecreatedAndDisposedForEachRun()
    {
        var tracker = new ScopedTracker();
        using var provider = CreateProvider(services =>
        {
            services.AddSingleton(tracker);
            services.AddScoped<ScopedResource>();
            services.AddScoped<ScopedConsumer>();
            services.AddTransient<ScopedCommand>();
        });
        var app = CreateApp(
            provider,
            commands => commands.AddCommand<ScopedCommand>("run"));

        await TestAppHarness.RunAsync(app, ["run"]);
        await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(tracker.Created).IsEqualTo(2);
        await Assert.That(tracker.Disposed).IsEqualTo(2);
    }

    [Test]
    public async Task ScopedInterceptor_ResolvesFromSameRunScopeAsCommand()
    {
        using var provider = CreateProvider(services =>
        {
            services.AddSingleton<ScopedTracker>();
            services.AddScoped<ScopedResource>();
            services.AddScoped<ScopedConsumer>();
            services.AddScoped<ScopedInterceptor>();
            services.AddTransient<ScopedCommand>();
        });
        var app = ConsoleAppBuilder.Create()
            .UseServiceProvider(provider)
            .AddInterceptor<ScopedInterceptor>()
            .ConfigureCommands(commands => commands.AddCommand<ScopedCommand>("run"))
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("interceptor-same>same");
        await Assert.That(result.Error).IsEmpty();
    }

    [Test]
    public async Task ScopedErrorHandler_ResolvesFromRunScopeAndDisposesAfterHandling()
    {
        var tracker = new ScopedTracker();
        using var provider = CreateProvider(services =>
        {
            services.AddSingleton(tracker);
            services.AddScoped<ScopedResource>();
            services.AddScoped<ScopedErrorHandler>();
        });
        var app = ConsoleAppBuilder.Create()
            .WithName("anycli")
            .UseServiceProvider(provider)
            .ConfigureErrorHandling(errors => errors.UseHandler<ScopedErrorHandler>())
            .ConfigureCommands(_ => { })
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["nope"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(tracker.Created).IsEqualTo(1);
        await Assert.That(tracker.Disposed).IsEqualTo(1);
        await Assert.That(tracker.Handled).IsEqualTo(1);
    }

    private static ServiceProvider CreateProvider(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
    }

    private static ConsoleApp CreateApp(
        IServiceProvider serviceProvider,
        Action<CommandRegistrar> configureCommands) =>
        ConsoleAppBuilder.Create()
            .UseServiceProvider(serviceProvider)
            .ConfigureCommands(configureCommands)
            .Build();

    private sealed class ScopedTracker
    {
        public int Created { get; set; }

        public int Disposed { get; set; }

        public int Handled { get; set; }
    }

    private sealed class ScopedResource : IAsyncDisposable
    {
        private readonly ScopedTracker _tracker;

        public ScopedResource(ScopedTracker tracker)
        {
            _tracker = tracker;
            tracker.Created++;
        }

        public ValueTask DisposeAsync()
        {
            _tracker.Disposed++;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ScopedConsumer(ScopedResource resource)
    {
        public ScopedResource Resource { get; } = resource;
    }

    private sealed class ScopedCommand(
        ScopedResource resource,
        ScopedConsumer consumer) : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.Console.Output.Write(
                ReferenceEquals(resource, consumer.Resource) ? "same" : "different");
            return 0;
        }
    }

    private sealed class ScopedInterceptor(
        ScopedResource resource,
        ScopedConsumer consumer) : ICommandInterceptor
    {
        public Task<int> InterceptAsync(
            CommandInterceptorContext context,
            Func<CancellationToken, Task<int>> next,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write(
                ReferenceEquals(resource, consumer.Resource)
                    ? "interceptor-same>"
                    : "interceptor-different>");
            return next.Invoke(cancellationToken);
        }
    }

    private sealed class ScopedErrorHandler(
        ScopedResource resource,
        ScopedTracker tracker) : ICommandErrorHandler
    {
        public ValueTask HandleAsync(
            CommandErrorContext context,
            CancellationToken cancellationToken)
        {
            _ = resource;
            tracker.Handled++;
            return ValueTask.CompletedTask;
        }
    }
}
