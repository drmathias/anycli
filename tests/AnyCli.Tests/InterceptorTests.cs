// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using AnyCli.Tests.Fixtures;
using AnyCli.Tests.Helpers;

namespace AnyCli.Tests;

public class InterceptorTests
{
    [Test]
    public async Task Interceptors_RunInRegistrationOrder()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("run"))
            .AddInterceptor<FirstInterceptor>()
            .AddInterceptor<SecondInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("A>B>command<B<A");
    }

    [Test]
    public async Task Interceptor_ReceivesCancellationToken()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("run"))
            .AddInterceptor<TokenInterceptor>()
            .Build();
        using var cancellationTokenSource = new CancellationTokenSource();

        var result = await TestAppHarness.RunAsync(
            app,
            ["run"],
            new StringReader(string.Empty),
            cancellationTokenSource.Token);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("token>command");
    }

    [Test]
    public async Task Interceptor_CanReplaceCancellationTokenForDownstream()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddAsyncCommand<TokenInspectingCommand>("run"))
            .AddInterceptor<CancelDownstreamInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("True");
    }

    [Test]
    public async Task Interceptor_CanReadTypedGlobalOptions()
    {
        var app = ConsoleAppBuilder.Create()
            .AddGlobalOptions<TestGlobalOptions>()
            .ConfigureCommands(commands => commands.AddCommand<TypedGlobalOutputCommand, TestGlobalEchoParameters>("run"))
            .AddInterceptor<GlobalOptionInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(
            app,
            ["--log-level", "debug", "run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("debug|command");
    }

    [Test]
    public async Task Interceptor_CanShortCircuitExecution()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("run"))
            .AddInterceptor<ShortCircuitInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(7);
        await Assert.That(result.Output).IsEqualTo("short-circuit");
    }

    [Test]
    public async Task Interceptor_CanModifyExitCode()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddCommand<FailCommand>("run"))
            .AddInterceptor<AddTenInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(11);
    }

    [Test]
    public async Task Interceptors_WrapAsyncCommands()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands.AddAsyncCommand<AsyncOutputCommand>("run"))
            .AddInterceptor<FirstInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("A>async-command<A");
    }

    [Test]
    public async Task Interceptor_IsResolvedFromServiceProvider()
    {
        var serviceProvider = new StubServiceProvider();
        serviceProvider.Add(() => new InterceptorService("injected"));
        serviceProvider.Add(() => new InjectedInterceptor(new InterceptorService("injected")));
        serviceProvider.Add(() => new OutputCommand());

        var app = ConsoleAppBuilder.Create()
            .UseServiceProvider(serviceProvider)
            .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("run"))
            .AddInterceptor<InjectedInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo("injected|command");
    }

    [Test]
    public async Task TypedInterceptor_ReceivesAndModifiesEnumExitCode()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands<InterceptorExitCode>(commands =>
                commands.AddCommand<EnumFailCommand>("fail"))
            .AddInterceptor<EnumInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(app, ["fail"]);

        await Assert.That(result.ExitCode).IsEqualTo((int)InterceptorExitCode.Succeeded);
        await Assert.That(result.Output).IsEqualTo("typed>after:Failed<");
    }

    [Test]
    public async Task CombinedInterceptor_ReceivesGlobalOptionsAndEnumExitCode()
    {
        var app = ConsoleAppBuilder.Create()
            .AddGlobalOptions<TestGlobalOptions>()
            .ConfigureCommands<InterceptorExitCode>(commands =>
                commands.AddCommand<GlobalEnumFailCommand, TestGlobalEchoParameters>("fail"))
            .AddInterceptor<GlobalOptionEnumInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(
            app,
            ["--log-level", "debug", "fail"]);

        await Assert.That(result.ExitCode).IsEqualTo((int)InterceptorExitCode.Succeeded);
        await Assert.That(result.Output).IsEqualTo("debug>after:Failed<");
    }

    [Test]
    public async Task Interceptor_ReceivesRawCommandAndParsedParameters()
    {
        var app = ConsoleAppBuilder.Create()
            .WithName("todo")
            .ConfigureCommands(commands => commands
                .AddCommand<InterceptorContextCommand, InterceptorContextParameters>("run"))
            .AddInterceptor<ContextCapturingInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(
            app,
            ["run", "Ada Lovelace", "--count", "3", "--tag", "docs", "--tag", "release", "--dry-run"]);

        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).IsEqualTo(
            "todo run \"Ada Lovelace\" --count 3 --tag docs --tag release --dry-run|" +
            "Ada Lovelace|3|docs,release|True|True");
    }

    [Test]
    public async Task Interceptor_DoesNotRunWhenParameterBindingFails()
    {
        var app = ConsoleAppBuilder.Create()
            .ConfigureCommands(commands => commands
                .AddCommand<InterceptorContextCommand, InterceptorContextParameters>("run"))
            .AddInterceptor<MarkerInterceptor>()
            .Build();

        var result = await TestAppHarness.RunAsync(
            app,
            ["run", "Ada Lovelace", "--count", "not-a-number"]);

        await Assert.That(result.ExitCode).IsEqualTo(2);
        await Assert.That(result.Output).DoesNotContain("intercepted");
        await Assert.That(result.Error).Contains("--count");
    }

    [Test]
    public async Task Interceptors_DoNotRunForFrameworkLevelOutcomes()
    {
        var app = ConsoleAppBuilder.Create()
            .WithVersion("1.0.0")
            .ConfigureCommands(commands => commands.AddCommand<OutputCommand>("run"))
            .ConfigureHelp(help => help.UseRenderer<NoopHelpRenderer>())
            .AddInterceptor<MarkerInterceptor>()
            .Build();

        var version = await TestAppHarness.RunAsync(app, ["--version"]);
        var help = await TestAppHarness.RunAsync(app, ["--help"]);
        var unknown = await TestAppHarness.RunAsync(app, ["nope"]);

        await Assert.That(version.Output).IsEqualTo($"1.0.0{Environment.NewLine}");
        await Assert.That(help.Output).IsEqualTo("help");
        await Assert.That(unknown.ExitCode).IsEqualTo(2);

        await Assert.That(version.Output).DoesNotContain("intercepted");
        await Assert.That(help.Output).DoesNotContain("intercepted");
        await Assert.That(unknown.Error).DoesNotContain("intercepted");
    }

    private sealed class OutputCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context)
        {
            context.Console.Output.Write("command");
            return 0;
        }
    }

    private sealed class TypedGlobalOutputCommand : ICommand<TestGlobalEchoParameters>
    {
        public int Execute(CommandContext context, TestGlobalEchoParameters parameters)
        {
            context.Console.Output.Write("command");
            return 0;
        }
    }

    private sealed class AsyncOutputCommand : NoParametersAsyncCommand
    {
        public override Task<int> ExecuteAsync(CommandContext context, CancellationToken cancellationToken)
        {
            context.Console.Output.Write("async-command");
            return Task.FromResult(0);
        }
    }

    private sealed class FailCommand : NoParametersCommand
    {
        public override int Execute(CommandContext context) => 1;
    }

    private sealed class EnumFailCommand : NoParametersCommand<InterceptorExitCode>
    {
        public override InterceptorExitCode Execute(CommandContext context) =>
            InterceptorExitCode.Failed;
    }

    private sealed class FirstInterceptor : ICommandInterceptor
    {
        public async Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken)
        {
            context.Console.Output.Write("A>");
            var exitCode = await next.Invoke(cancellationToken).ConfigureAwait(false);
            context.Console.Output.Write("<A");
            return exitCode;
        }
    }

    private sealed class SecondInterceptor : ICommandInterceptor
    {
        public async Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken)
        {
            context.Console.Output.Write("B>");
            var exitCode = await next.Invoke(cancellationToken).ConfigureAwait(false);
            context.Console.Output.Write("<B");
            return exitCode;
        }
    }

    private sealed class CancelDownstreamInterceptor : ICommandInterceptor
    {
        public Task<int> InterceptAsync(
            CommandInterceptorContext context,
            Func<CancellationToken, Task<int>> next,
            CancellationToken cancellationToken) =>
            next.Invoke(new CancellationToken(canceled: true));
    }

    private sealed class TokenInspectingCommand : NoParametersAsyncCommand
    {
        public override Task<int> ExecuteAsync(
            CommandContext context,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write(cancellationToken.IsCancellationRequested ? "True" : "False");
            return Task.FromResult(0);
        }
    }

    private sealed class TokenInterceptor : ICommandInterceptor
    {
        public Task<int> InterceptAsync(
            CommandInterceptorContext context,
            Func<CancellationToken, Task<int>> next,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write(cancellationToken.CanBeCanceled ? "token>" : "none>");
            return next.Invoke(cancellationToken);
        }
    }

    private sealed class GlobalOptionInterceptor : ICommandInterceptor<TestGlobalOptions>
    {
        public Task<int> InterceptAsync(
            CommandInterceptorContext<TestGlobalOptions> context,
            Func<CancellationToken, Task<int>> next,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write($"{context.GlobalOptions.LogLevel}|");
            return next.Invoke(cancellationToken);
        }
    }

    private sealed class ShortCircuitInterceptor : ICommandInterceptor
    {
        public Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken)
        {
            context.Console.Output.Write("short-circuit");
            return Task.FromResult(7);
        }
    }

    private sealed class AddTenInterceptor : ICommandInterceptor
    {
        public async Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken) =>
            await next.Invoke(cancellationToken).ConfigureAwait(false) + 10;
    }

    private sealed class EnumInterceptor : ICommandInterceptorWithExitCode<InterceptorExitCode>
    {
        public async Task<InterceptorExitCode> InterceptAsync(
            CommandInterceptorContext context,
            Func<CancellationToken, Task<InterceptorExitCode>> next,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write("typed>");
            var exitCode = await next.Invoke(cancellationToken).ConfigureAwait(false);
            context.Console.Output.Write($"after:{exitCode}<");
            return InterceptorExitCode.Succeeded;
        }
    }

    private sealed class GlobalEnumFailCommand
        : ICommand<TestGlobalEchoParameters, InterceptorExitCode>
    {
        public InterceptorExitCode Execute(
            CommandContext context,
            TestGlobalEchoParameters parameters) =>
            InterceptorExitCode.Failed;
    }

    private sealed class GlobalOptionEnumInterceptor
        : ICommandInterceptorWithExitCode<TestGlobalOptions, InterceptorExitCode>
    {
        public async Task<InterceptorExitCode> InterceptAsync(
            CommandInterceptorContext<TestGlobalOptions> context,
            Func<CancellationToken, Task<InterceptorExitCode>> next,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write($"{context.GlobalOptions.LogLevel}>");
            var exitCode = await next.Invoke(cancellationToken).ConfigureAwait(false);
            context.Console.Output.Write($"after:{exitCode}<");
            return InterceptorExitCode.Succeeded;
        }
    }

    private sealed class MarkerInterceptor : ICommandInterceptor
    {
        public Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken)
        {
            context.Console.Output.Write("intercepted");
            return next.Invoke(cancellationToken);
        }
    }

    private sealed record InterceptorService(string Message);

    private sealed class InjectedInterceptor(InterceptorService service) : ICommandInterceptor
    {
        public Task<int> InterceptAsync(CommandInterceptorContext context, Func<CancellationToken, Task<int>> next, CancellationToken cancellationToken)
        {
            context.Console.Output.Write($"{service.Message}|");
            return next.Invoke(cancellationToken);
        }
    }

    private enum InterceptorExitCode
    {
        None = 0,
        Succeeded = 1,
        Failed = 4,
    }

    private sealed class InterceptorContextCommand : ICommand<InterceptorContextParameters>
    {
        public int Execute(CommandContext context, InterceptorContextParameters parameters) => 0;
    }

    private sealed class ContextCapturingInterceptor : ICommandInterceptor
    {
        public Task<int> InterceptAsync(
            CommandInterceptorContext context,
            Func<CancellationToken, Task<int>> next,
            CancellationToken cancellationToken)
        {
            var tags = context.ParsedOptions.TryGetValue("--tag", out var tagValue)
                && tagValue is ParsedValue.Multiple collection
                    ? string.Join(",", collection.Values)
                    : "";
            var name = context.ParsedArguments["name"] is ParsedValue.Scalar { Value: string value }
                ? value
                : "";
            var count = context.ParsedOptions["--count"] is ParsedValue.Scalar { Value: string countValue }
                ? countValue
                : "";
            var dryRun = context.ParsedOptions.TryGetValue("--dry-run", out var dryRunValue)
                && dryRunValue is ParsedValue.Flag;
            var missingNote = context.ParsedArguments.TryGetValue("note", out var noteValue)
                && noteValue is ParsedValue.Scalar { Value: null };

            context.Console.Output.Write(
                $"{context.RawCommand}|{name}|{count}|{tags}|{dryRun}|{missingNote}");

            return next.Invoke(cancellationToken);
        }
    }

    private sealed class NoopHelpRenderer : IHelpRenderer
    {
        public ValueTask WriteRootHelpAsync(
            RootHelpContext context,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write("help");
            return ValueTask.CompletedTask;
        }

        public ValueTask WriteCommandHelpAsync(
            CommandHelpContext context,
            CancellationToken cancellationToken)
        {
            context.Console.Output.Write("help");
            return ValueTask.CompletedTask;
        }
    }
}

public sealed partial record InterceptorContextParameters
{
    [Argument(0)]
    public string Name { get; set; } = "";

    [Option("--count")]
    public int Count { get; set; }

    [Option("--tag")]
    public string[] Tags { get; set; } = [];

    [Option("--dry-run")]
    public bool DryRun { get; set; }

    [OptionalArgument(1)]
    public string? Note { get; set; }
}
