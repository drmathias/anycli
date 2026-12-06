// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Text;

using AnyCli.Commands.Execution;
using AnyCli.Console;

namespace AnyCli.Testing;

/// <summary>
/// Provides a test console with observable output and coordinated input.
/// </summary>
/// <remarks>
/// Output is captured while the application runs so tests can wait for a prompt before pushing
/// input. Use <see cref="TestInput.PushLine"/> for <see cref="IInputReader"/> input.
/// </remarks>
public class CliTestHarness : IConsole, IDisposable
{
    private readonly StringBuilder _error = new();
    private readonly TestOutputWriter _errorWriter;
    private readonly Lock _gate = new();
    private readonly List<OutputWaiter> _outputWaiters = [];
    private readonly StringBuilder _output = new();
    private readonly List<OutputWaiter> _errorWaiters = [];
    private readonly TestOutputWriter _outputWriter;

    /// <summary>
    /// Initializes a new instance of the <see cref="CliTestHarness"/> class.
    /// </summary>
    public CliTestHarness()
    {
        _outputWriter = new TestOutputWriter(this, isError: false);
        _errorWriter = new TestOutputWriter(this, isError: true);
    }

    IOutputWriter IConsoleOutputWriter.Output => _outputWriter;

    IOutputWriter IConsoleErrorWriter.Error => _errorWriter;

    /// <summary>
    /// Gets the queued standard input.
    /// </summary>
    public TestInput Input { get; } = new();

    IInputReader IConsole.Input => Input;

    /// <summary>
    /// Gets or sets whether reading input should fail immediately.
    /// </summary>
    public virtual bool FailOnInputRead
    {
        get => Input.FailOnInputRead;
        set => Input.FailOnInputRead = value;
    }

    /// <summary>
    /// Gets the number of attempted input reads.
    /// </summary>
    public virtual int InputReadCount => Input.ReadCount;

    /// <summary>
    /// Gets the captured standard output.
    /// </summary>
    public string OutputText
    {
        get
        {
            lock (_gate) return _output.ToString();
        }
    }

    /// <summary>
    /// Gets the captured standard error.
    /// </summary>
    public string ErrorText
    {
        get
        {
            lock (_gate) return _error.ToString();
        }
    }

    /// <summary>
    /// Runs an application on a background task using this console.
    /// </summary>
    /// <param name="app">The application to run.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="cancellationToken">The cancellation token for the command.</param>
    /// <returns>The application exit code.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="app"/> or <paramref name="args"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    /// Running on a background task allows a synchronous prompt to block while the test waits for
    /// output and pushes input.
    /// </remarks>
    public Task<int> RunAsync(ConsoleApp app, string[] args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(args);

        return Task.Run(() => app.RunAsync(args, this, cancellationToken));
    }

    /// <summary>
    /// Waits until the captured standard output contains the specified text.
    /// </summary>
    /// <param name="text">The text to wait for.</param>
    /// <param name="cancellationToken">The cancellation token for the wait.</param>
    /// <returns>A task that completes when the text is present.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> is <see langword="null"/>.
    /// </exception>
    public Task WaitForOutputAsync(string text, CancellationToken cancellationToken = default) =>
        WaitForTextAsync(_output, _outputWaiters, text, cancellationToken);

    /// <summary>
    /// Waits until the captured standard error contains the specified text.
    /// </summary>
    /// <param name="text">The text to wait for.</param>
    /// <param name="cancellationToken">The cancellation token for the wait.</param>
    /// <returns>A task that completes when the text is present.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> is <see langword="null"/>.
    /// </exception>
    public Task WaitForErrorAsync(string text, CancellationToken cancellationToken = default) =>
        WaitForTextAsync(_error, _errorWaiters, text, cancellationToken);

    /// <summary>
    /// Completes the input queue.
    /// </summary>
    public void CompleteInput() => Input.Complete();

    /// <inheritdoc/>
    public virtual void Dispose()
    {
        CompleteInput();
        Input.Dispose();
        GC.SuppressFinalize(this);
    }

    private Task WaitForTextAsync(StringBuilder buffer, List<OutputWaiter> waiters, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);

        lock (_gate)
        {
            if (buffer.ToString().Contains(text, StringComparison.Ordinal)) return Task.CompletedTask;

            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add(new OutputWaiter(text, completion));
            return completion.Task.WaitAsync(cancellationToken);
        }
    }

    private void Append(bool isError, string value)
    {
        lock (_gate)
        {
            var buffer = isError ? _error : _output;
            var waiters = isError ? _errorWaiters : _outputWaiters;

            buffer.Append(value);

            var text = buffer.ToString();
            for (var index = waiters.Count - 1; index >= 0; index--)
            {
                if (!text.Contains(waiters[index].Text, StringComparison.Ordinal)) continue;

                waiters[index].Completion.TrySetResult();
                waiters.RemoveAt(index);
            }
        }
    }

    private sealed class TestOutputWriter(CliTestHarness console, bool isError) : IOutputWriter
    {
        public void Write(string? value)
        {
            if (value is not null) console.Append(isError, value);
        }

        public void WriteLine() => console.Append(isError, Environment.NewLine);

        public void WriteLine(string? value)
        {
            if (value is not null) console.Append(isError, value);
            console.Append(isError, Environment.NewLine);
        }
    }

    private sealed record OutputWaiter(string Text, TaskCompletionSource Completion);

}
