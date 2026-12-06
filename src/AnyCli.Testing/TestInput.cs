// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;

using AnyCli.Console;

namespace AnyCli.Testing;

/// <summary>
/// Provides queued standard input for tests.
/// </summary>
public sealed class TestInput : IInputReader, IDisposable
{
    private readonly ConcurrentQueue<string> _lines = new();
    private readonly SemaphoreSlim _signal = new(0);
    private volatile bool _completed;
    private int _readCount;

    /// <summary>
    /// Gets or sets whether reading input should fail immediately.
    /// </summary>
    public bool FailOnInputRead { get; set; }

    /// <summary>
    /// Gets the number of attempted input reads.
    /// </summary>
    public int ReadCount => Volatile.Read(ref _readCount);

    /// <inheritdoc/>
    public string? ReadLine() => ReadLineAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult();

    /// <inheritdoc/>
    public async ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _readCount);
        if (FailOnInputRead) throw new InvalidOperationException("Input was read while FailOnInputRead is enabled.");

        while (true)
        {
            if (_lines.TryDequeue(out var line)) return line;
            if (_completed) return null;

            await _signal.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Pushes a line of standard input.
    /// </summary>
    /// <param name="line">The line to push.</param>
    public void PushLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (_completed) throw new InvalidOperationException("The test input has already been completed.");

        _lines.Enqueue(line);
        _signal.Release();
    }

    /// <summary>
    /// Completes the input queue.
    /// </summary>
    /// <remarks>
    /// Pending lines are still returned before reads start returning <see langword="null"/>.
    /// </remarks>
    public void Complete()
    {
        if (_completed) return;

        _completed = true;
        _signal.Release();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Complete();
        _signal.Dispose();
    }
}
