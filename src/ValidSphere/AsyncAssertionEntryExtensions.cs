using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace ValidSphere;

/// <summary>
///     Provides entry points that assert the result of an asynchronous operation once it completes.
/// </summary>
/// <remarks>
///     Each entry point awaits the operation, starts an assertion on its result with the call-site context of
///     the awaited expression, runs the assertion chain from <c>assert</c> synchronously and returns the asserted
///     value. The chain itself stays allocation-free; the only allocations are those of the asynchronous wait.
/// </remarks>
public static class AsyncAssertionEntryExtensions {
    /// <summary>
    ///     Awaits <paramref name="pending" /> and runs a runtime assertion chain on its result.
    /// </summary>
    /// <typeparam name="T">The result type of the awaited operation.</typeparam>
    /// <typeparam name="TResult">The type of the asserted value after optional refinement, for example by <c>NotNull()</c>.</typeparam>
    /// <param name="pending">The operation whose result is asserted.</param>
    /// <param name="assert">The assertion chain applied to the result.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="pending" />, supplied automatically by the compiler.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>A task that completes with the asserted value or faults with <see cref="AssertException" />.</returns>
    /// <remarks>
    ///     Exceptions and cancellation of <paramref name="pending" /> propagate unchanged.
    /// </remarks>
    [DebuggerStepThrough]
    public static Task<TResult> IsAsync<T, TResult>(
        this Task<T> pending,
        Func<Assertion<T, IsPolicy>, Assertion<TResult, IsPolicy>> assert,
        [CallerArgumentExpression("pending")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    ) {
        ThrowHelper.ThrowIfNull(pending, nameof(pending));
        ThrowHelper.ThrowIfNull(assert, nameof(assert));

        return AssertAsync(pending, assert, new AssertionContext(expression, memberName, filePath, lineNumber));
    }

    /// <summary>
    ///     Awaits <paramref name="pending" /> and runs a runtime assertion chain on its result.
    /// </summary>
    /// <typeparam name="T">The result type of the awaited operation.</typeparam>
    /// <typeparam name="TResult">The type of the asserted value after optional refinement, for example by <c>NotNull()</c>.</typeparam>
    /// <param name="pending">The operation whose result is asserted.</param>
    /// <param name="assert">The assertion chain applied to the result.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="pending" />, supplied automatically by the compiler.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>
    ///     A value task that completes with the asserted value or faults with <see cref="AssertException" />.
    ///     It completes without allocation when <paramref name="pending" /> has already completed.
    /// </returns>
    /// <remarks>
    ///     Exceptions and cancellation of <paramref name="pending" /> propagate unchanged.
    /// </remarks>
    [DebuggerStepThrough]
    public static ValueTask<TResult> IsAsync<T, TResult>(
        this ValueTask<T> pending,
        Func<Assertion<T, IsPolicy>, Assertion<TResult, IsPolicy>> assert,
        [CallerArgumentExpression("pending")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    ) {
        ThrowHelper.ThrowIfNull(assert, nameof(assert));

        return AssertAsync(pending, assert, new AssertionContext(expression, memberName, filePath, lineNumber));
    }

    /// <summary>
    ///     Awaits <paramref name="pending" /> and runs a guard chain on its result.
    /// </summary>
    /// <typeparam name="T">The result type of the awaited operation.</typeparam>
    /// <typeparam name="TResult">The type of the guarded value after optional refinement, for example by <c>NotNull()</c>.</typeparam>
    /// <param name="pending">The operation whose result is guarded.</param>
    /// <param name="assert">The guard chain applied to the result.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="pending" />, supplied automatically by the compiler
    ///     and used as the argument name when possible.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>A task that completes with the guarded value or faults with a standard argument exception.</returns>
    /// <remarks>
    ///     Exceptions and cancellation of <paramref name="pending" /> propagate unchanged.
    /// </remarks>
    [DebuggerStepThrough]
    public static Task<TResult> GuardAsync<T, TResult>(
        this Task<T> pending,
        Func<Assertion<T, GuardPolicy>, Assertion<TResult, GuardPolicy>> assert,
        [CallerArgumentExpression("pending")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    ) {
        ThrowHelper.ThrowIfNull(pending, nameof(pending));
        ThrowHelper.ThrowIfNull(assert, nameof(assert));

        return AssertAsync(pending, assert, new AssertionContext(expression, memberName, filePath, lineNumber));
    }

    /// <summary>
    ///     Awaits <paramref name="pending" /> and runs a guard chain on its result.
    /// </summary>
    /// <typeparam name="T">The result type of the awaited operation.</typeparam>
    /// <typeparam name="TResult">The type of the guarded value after optional refinement, for example by <c>NotNull()</c>.</typeparam>
    /// <param name="pending">The operation whose result is guarded.</param>
    /// <param name="assert">The guard chain applied to the result.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="pending" />, supplied automatically by the compiler
    ///     and used as the argument name when possible.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>
    ///     A value task that completes with the guarded value or faults with a standard argument exception.
    ///     It completes without allocation when <paramref name="pending" /> has already completed.
    /// </returns>
    /// <remarks>
    ///     Exceptions and cancellation of <paramref name="pending" /> propagate unchanged.
    /// </remarks>
    [DebuggerStepThrough]
    public static ValueTask<TResult> GuardAsync<T, TResult>(
        this ValueTask<T> pending,
        Func<Assertion<T, GuardPolicy>, Assertion<TResult, GuardPolicy>> assert,
        [CallerArgumentExpression("pending")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    ) {
        ThrowHelper.ThrowIfNull(assert, nameof(assert));

        return AssertAsync(pending, assert, new AssertionContext(expression, memberName, filePath, lineNumber));
    }

    private static async Task<TResult> AssertAsync<T, TResult, TPolicy>(
        Task<T> pending,
        Func<Assertion<T, TPolicy>, Assertion<TResult, TPolicy>> assert,
        AssertionContext context
    )
        where TPolicy : struct, IAssertionPolicy {
        var value = await pending.ConfigureAwait(false);

        return assert(new Assertion<T, TPolicy>(value, context)).Value;
    }

    private static async ValueTask<TResult> AssertAsync<T, TResult, TPolicy>(
        ValueTask<T> pending,
        Func<Assertion<T, TPolicy>, Assertion<TResult, TPolicy>> assert,
        AssertionContext context
    )
        where TPolicy : struct, IAssertionPolicy {
        var value = await pending.ConfigureAwait(false);

        return assert(new Assertion<T, TPolicy>(value, context)).Value;
    }
}
