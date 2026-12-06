// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;

using Spectre.Console;

namespace AnyCli.SpectreConsole.Testing;

/// <summary>
/// Provides queued input for Spectre.Console prompts in tests.
/// </summary>
/// <remarks>
/// Reads wait until input is pushed, which allows tests to coordinate input with output.
/// </remarks>
public sealed class TestAnsiConsoleInput : IAnsiConsoleInput, IDisposable
{
    private readonly ConcurrentQueue<ConsoleKeyInfo> _keys = new();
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

    /// <summary>
    /// Gets a value indicating whether a key is available.
    /// </summary>
    /// <returns><see langword="true"/> when at least one key is queued.</returns>
    public bool IsKeyAvailable() => !_keys.IsEmpty;

    /// <summary>
    /// Reads a key from the queue, waiting until one is available.
    /// </summary>
    /// <param name="intercept">Whether to intercept the key.</param>
    /// <returns>The key, or <see langword="null"/> when input is completed.</returns>
    public ConsoleKeyInfo? ReadKey(bool intercept) => ReadKeyAsync(intercept, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>
    /// Reads a key from the queue, waiting until one is available.
    /// </summary>
    /// <param name="intercept">Whether to intercept the key.</param>
    /// <param name="cancellationToken">The cancellation token for the read operation.</param>
    /// <returns>The key, or <see langword="null"/> when input is completed.</returns>
    public async Task<ConsoleKeyInfo?> ReadKeyAsync(bool intercept, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _readCount);
        if (FailOnInputRead)
        {
            throw new InvalidOperationException(
                "Spectre.Console input was read while FailOnInputRead is enabled.");
        }

        while (true)
        {
            if (_keys.TryDequeue(out var key)) return key;
            if (_completed) return null;

            await _signal.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Pushes text as individual characters.
    /// </summary>
    /// <param name="text">The text to push.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The input has been completed.
    /// </exception>
    public void PushText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        foreach (var character in text) Push(ToKey(character));
    }

    /// <summary>
    /// Pushes text followed by the Enter key.
    /// </summary>
    /// <param name="text">The text to push.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="text"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The input has been completed.
    /// </exception>
    public void PushTextWithEnter(string text)
    {
        PushText(text);
        PushKey(ConsoleKey.Enter);
    }

    /// <summary>
    /// Pushes a character.
    /// </summary>
    /// <param name="character">The character to push.</param>
    /// <exception cref="InvalidOperationException">
    /// The input has been completed.
    /// </exception>
    public void PushCharacter(char character) => Push(ToKey(character));

    /// <summary>
    /// Pushes a key.
    /// </summary>
    /// <param name="key">The key to push.</param>
    /// <exception cref="InvalidOperationException">
    /// The input has been completed.
    /// </exception>
    public void PushKey(ConsoleKey key) =>
        Push(new ConsoleKeyInfo(key == ConsoleKey.Enter ? '\r' : '\0', key, shift: false, alt: false, control: false));

    /// <summary>
    /// Pushes a key.
    /// </summary>
    /// <param name="key">The key to push.</param>
    /// <exception cref="InvalidOperationException">
    /// The input has been completed.
    /// </exception>
    public void PushKey(ConsoleKeyInfo key) => Push(key);

    /// <summary>
    /// Completes the input queue.
    /// </summary>
    /// <remarks>
    /// Pending keys are still returned before reads start returning <see langword="null"/>.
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

    private void Push(ConsoleKeyInfo key)
    {
        if (_completed) throw new InvalidOperationException("The test console input has already been completed.");

        _keys.Enqueue(key);
        _signal.Release();
    }

    private static ConsoleKeyInfo ToKey(char character) =>
        new(character,
            character switch
            {
                '\r' or '\n' => ConsoleKey.Enter,
                '\b' => ConsoleKey.Backspace,
                '\t' => ConsoleKey.Tab,
                ' ' => ConsoleKey.Spacebar,
                _ => ConsoleKey.NoName,
            },
            shift: char.IsUpper(character),
            alt: false,
            control: false);
}
