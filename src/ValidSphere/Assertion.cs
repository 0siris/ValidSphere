using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ValidSphere;

/// <summary>
///     Represents a lightweight fluent assertion for a value.
/// </summary>
/// <typeparam name="T">The type of the asserted value.</typeparam>
/// <typeparam name="TPolicy">
///     The failure policy that determines which exception type is thrown when an assertion fails.
/// </typeparam>
/// <remarks>
///     This type is implemented as a <see langword="readonly struct" /> to avoid heap allocations
///     on the successful assertion path. Its public constructor and properties also form the minimal
///     extension surface for custom assertion libraries.
/// </remarks>
public readonly struct Assertion<T, TPolicy>
    where TPolicy : struct, IAssertionPolicy {

    private readonly T subject;
    private readonly AssertionContext context;
    private readonly Func<AssertionFailure, Exception>? exceptionFactory;

    /// <summary>
    ///     Initializes a new assertion for the specified subject and call-site context.
    /// </summary>
    /// <param name="subject">The value to assert.</param>
    /// <param name="context">The compiler-provided assertion call-site context.</param>
    /// <remarks>
    ///     This constructor is public so custom assertion extensions can refine an assertion to another type
    ///     while preserving the original call-site information.
    /// </remarks>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Assertion(T subject, AssertionContext context) {
        this.subject = subject;
        this.context = context;
        this.exceptionFactory = null;
    }

    /// <summary>
    ///     Initializes a new assertion carrying a custom exception factory.
    /// </summary>
    /// <param name="subject">The value to assert.</param>
    /// <param name="context">The compiler-provided assertion call-site context.</param>
    /// <param name="exceptionFactory">The custom exception factory for this chain.</param>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Assertion(T subject, AssertionContext context, Func<AssertionFailure, Exception>? exceptionFactory) {
        this.subject = subject;
        this.context = context;
        this.exceptionFactory = exceptionFactory;
    }

    /// <summary>
    ///     Gets the asserted value.
    /// </summary>
    public T Value {
        [DebuggerStepThrough]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => subject;
    }

    /// <summary>
    ///     Gets the compiler-provided call-site context captured by <c>Is()</c> or <c>Guard()</c>.
    /// </summary>
    public AssertionContext Context {
        [DebuggerStepThrough]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => context;
    }

    /// <summary>
    ///     Gets the source expression that produced the asserted value.
    /// </summary>
    public string? Expression {
        [DebuggerStepThrough]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => context.Expression;
    }

    /// <summary>
    ///     Asserts that the subject is compatible with <typeparamref name="TExpected" /> and refines
    ///     the assertion to that type.
    /// </summary>
    /// <typeparam name="TExpected">The required runtime type.</typeparam>
    /// <param name="message">
    ///     An optional custom failure message. When <see langword="null" />, the default assertion message is used.
    /// </param>
    /// <returns>An assertion whose subject is typed as <typeparamref name="TExpected" />.</returns>
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Assertion<TExpected, TPolicy> OfType<TExpected>(string? message = null) {
        if (subject is TExpected typed)
            return Refine(typed);

        Fail(message ?? $"Value must be of type '{typeof(TExpected).Name}'.");

        return default;
    }

    /// <summary>
    ///     Asserts that the subject is compatible with <typeparamref name="TExpected" /> and refines
    ///     the assertion to that type, building the failure message lazily.
    /// </summary>
    /// <remarks>
    ///     <paramref name="messageFactory" /> is required, receives the call-site context, and is invoked only in the failure branch.
    /// </remarks>
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Assertion<TExpected, TPolicy> OfType<TExpected>(Func<AssertionContext, string> messageFactory) {
        if (subject is TExpected typed)
            return Refine(typed);

        Fail(messageFactory(context));

        return default;
    }

    /// <summary>
    ///     Implicitly extracts the asserted value.
    /// </summary>
    /// <param name="assertion">The assertion whose value is returned.</param>
    /// <returns>The asserted value.</returns>
    /// <remarks>
    ///     This allows assertions to be embedded directly into expressions, for example:
    ///     <c>Use(value.Guard().Greater(0))</c>.
    /// </remarks>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator T(Assertion<T, TPolicy> assertion)
        => assertion.subject;

    /// <summary>
    ///     Attaches a custom exception factory to this assertion chain.
    /// </summary>
    /// <param name="exceptionFactory">The factory invoked with failure metadata when a chained assertion fails.</param>
    /// <returns>A new assertion carrying the factory, with the same subject, context, and policy.</returns>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Assertion<T, TPolicy> OnFailure(
        Func<AssertionFailure, Exception> exceptionFactory
    ) {
        ThrowHelper.ThrowIfNull(exceptionFactory, nameof(exceptionFactory));

        return new Assertion<T, TPolicy>(subject, context, exceptionFactory);
    }

    /// <summary>
    ///     Refines the assertion to another type, preserving context, policy, and the custom exception factory.
    /// </summary>
    /// <typeparam name="TNew">The refined type.</typeparam>
    /// <param name="value">The refined value.</param>
    /// <returns>An assertion over the refined value.</returns>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Assertion<TNew, TPolicy> Refine<TNew>(TNew value)
        => new(value, context, exceptionFactory);

    /// <summary>
    ///     Reports a general assertion failure, honoring the custom exception factory when present.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <remarks>
    ///     Custom assertion extensions call this helper instead of <c>TPolicy</c> directly so <c>OnFailure</c> is preserved.
    /// </remarks>
    [DoesNotReturn]
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Fail(string message) {
        if (exceptionFactory is not null) {
            throw exceptionFactory(new AssertionFailure(AssertionFailureKind.General, message, context));
        }

        TPolicy.Fail(context, message);
    }

    /// <summary>
    ///     Reports an unexpected null, honoring the custom exception factory when present.
    /// </summary>
    /// <param name="message">The failure message.</param>
    /// <remarks>
    ///     Custom assertion extensions call this helper instead of <c>TPolicy</c> directly so <c>OnFailure</c> is preserved.
    /// </remarks>
    [DoesNotReturn]
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void FailNull(string message) {
        if (exceptionFactory is not null) {
            throw exceptionFactory(new AssertionFailure(AssertionFailureKind.Null, message, context));
        }

        TPolicy.FailNull(context, message);
    }

    /// <summary>
    ///     Reports an out-of-range value, honoring the custom exception factory when present.
    /// </summary>
    /// <typeparam name="TActual">The type of the offending value.</typeparam>
    /// <param name="actualValue">The value that violated the range constraint.</param>
    /// <param name="message">The failure message.</param>
    /// <remarks>
    ///     Custom assertion extensions call this helper instead of <c>TPolicy</c> directly so <c>OnFailure</c> is preserved.
    /// </remarks>
    [DoesNotReturn]
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public void FailOutOfRange<TActual>(TActual actualValue, string message) {
        if (exceptionFactory is not null) {
            throw exceptionFactory(new AssertionFailure(AssertionFailureKind.OutOfRange, message, context, actualValue));
        }

        TPolicy.FailOutOfRange(context, actualValue, message);
    }
}


/// <summary>
///     Provides entry points for fluent assertions and argument guards.
/// </summary>
public static class AssertionEntryExtensions {
    /// <summary>
    ///     Starts a fluent runtime assertion for the specified value.
    /// </summary>
    /// <typeparam name="T">The type of the asserted value.</typeparam>
    /// <param name="subject">The value to assert.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="subject" />, supplied automatically by the compiler.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>
    ///     An assertion using <see cref="IsPolicy" />, which throws <see cref="AssertException" />
    ///     when a constraint fails.
    /// </returns>
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Assertion<T?, IsPolicy> Is<T>(
        this T? subject,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        => new(subject, new AssertionContext(expression, memberName, filePath, lineNumber));

    /// <summary>
    ///     Starts a fluent argument or precondition guard for the specified value.
    /// </summary>
    /// <typeparam name="T">The type of the guarded argument.</typeparam>
    /// <param name="subject">The argument value to validate.</param>
    /// <param name="expression">
    ///     The source expression for <paramref name="subject" />, supplied automatically by the compiler
    ///     and used as the argument name when possible.
    /// </param>
    /// <param name="memberName">The caller member name, supplied automatically by the compiler.</param>
    /// <param name="filePath">The caller source file path, supplied automatically by the compiler.</param>
    /// <param name="lineNumber">The caller source line number, supplied automatically by the compiler.</param>
    /// <returns>
    ///     An assertion using <see cref="GuardPolicy" />, which throws standard argument exceptions
    ///     when a constraint fails.
    /// </returns>
    [DebuggerStepThrough]
    [StackTraceHidden]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Assertion<T?, GuardPolicy> Guard<T>(
        this T? subject,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        => new(subject, new AssertionContext(expression, memberName, filePath, lineNumber));


    /// <summary>
    ///     Asserts that the specified reference is not <see langword="null" />.
    /// </summary>
    /// <typeparam name="T">The reference type of the asserted value.</typeparam>
    /// <param name="subject">
    ///     The reference to validate. When this method returns normally, the compiler
    ///     considers the reference to be non-null.
    /// </param>
    /// <param name="message">
    ///     An optional custom failure message. When <see langword="null" />,
    ///     a default assertion message is used.
    /// </param>
    /// <param name="expression">
    ///     The source expression that produced <paramref name="subject" />,
    ///     supplied automatically by the compiler.
    /// </param>
    /// <param name="memberName">
    ///     The name of the calling member, supplied automatically by the compiler.
    /// </param>
    /// <param name="filePath">
    ///     The source file path of the caller, supplied automatically by the compiler.
    /// </param>
    /// <param name="lineNumber">
    ///     The source line number of the caller, supplied automatically by the compiler.
    /// </param>
    /// <returns>
    ///     The validated non-null value.
    /// </returns>
    /// <exception cref="AssertException">
    ///     <paramref name="subject"/> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Unlike <c>Is().NotNull()</c>, this direct assertion participates in nullable
    ///     flow analysis through <see cref="NotNullAttribute"/> and therefore refines the
    ///     original reference to non-null after a successful call.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsNotNull<T>(
        [NotNull] this T? subject,
        string? message = null,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : class
    {
        var context = new AssertionContext(expression, memberName, filePath, lineNumber);
        if (subject is null)
            IsPolicy.FailNull(context, message ?? "Value must not be null");

        return subject;
    }

    /// <summary>
    ///     Asserts that the specified reference is not <see langword="null" />, building the failure message lazily.
    /// </summary>
    /// <remarks>
    ///     <paramref name="messageFactory" /> is required, receives the call-site context, and is invoked only in the failure branch.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsNotNull<T>(
        [NotNull] this T? subject,
        Func<AssertionContext, string> messageFactory,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : class
    {
        var context = new AssertionContext(expression, memberName, filePath, lineNumber);
        if (subject is null)
            IsPolicy.FailNull(context, messageFactory(context));

        return subject;
    }

    /// <summary>
    ///     Asserts that the specified nullable value type contains a value.
    /// </summary>
    /// <typeparam name="T">The underlying value type.</typeparam>
    /// <param name="subject">
    ///     The nullable value to validate. When this method returns normally,
    ///     the compiler considers the value to be non-null.
    /// </param>
    /// <param name="message">
    ///     An optional custom failure message. When <see langword="null" />,
    ///     a default assertion message is used.
    /// </param>
    /// <param name="expression">
    ///     The source expression that produced <paramref name="subject" />,
    ///     supplied automatically by the compiler.
    /// </param>
    /// <param name="memberName">
    ///     The name of the calling member, supplied automatically by the compiler.
    /// </param>
    /// <param name="filePath">
    ///     The source file path of the caller, supplied automatically by the compiler.
    /// </param>
    /// <param name="lineNumber">
    ///     The source line number of the caller, supplied automatically by the compiler.
    /// </param>
    /// <returns>
    ///     The underlying non-null value.
    /// </returns>
    /// <exception cref="AssertException">
    ///     <paramref name="subject"/> has no value.
    /// </exception>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsNotNull<T>(
        [NotNull] this T? subject,
        string? message = null,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : struct {
        var context = new AssertionContext(
                                           expression,
                                           memberName,
                                           filePath,
                                           lineNumber);

        if (!subject.HasValue)
            IsPolicy.FailNull(
                                  context,
                                  message ?? "Value must have a value.");

        return subject.GetValueOrDefault();
    }

    /// <summary>
    ///     Asserts that the specified nullable value type contains a value, building the failure message lazily.
    /// </summary>
    /// <remarks>
    ///     <paramref name="messageFactory" /> is required, receives the call-site context, and is invoked only in the failure branch.
    /// </remarks>
    [DebuggerStepThrough]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsNotNull<T>(
        [NotNull] this T? subject,
        Func<AssertionContext, string> messageFactory,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : struct {
        var context = new AssertionContext(
                                           expression,
                                           memberName,
                                           filePath,
                                           lineNumber);

        if (!subject.HasValue)
            IsPolicy.FailNull(
                                  context,
                                  messageFactory(context));

        return subject.GetValueOrDefault();
    }


    /// <summary>
    ///     Validates that the specified argument or precondition value is not
    ///     <see langword="null" />.
    /// </summary>
    /// <typeparam name="T">The reference type of the guarded value.</typeparam>
    /// <param name="subject">
    ///     The reference to validate. When this method returns normally, the compiler
    ///     considers the reference to be non-null.
    /// </param>
    /// <param name="message">
    ///     An optional custom failure message. When <see langword="null" />,
    ///     a default guard message is used.
    /// </param>
    /// <param name="expression">
    ///     The source expression that produced <paramref name="subject" />,
    ///     supplied automatically by the compiler and used as the argument name.
    /// </param>
    /// <param name="memberName">
    ///     The name of the calling member, supplied automatically by the compiler.
    /// </param>
    /// <param name="filePath">
    ///     The source file path of the caller, supplied automatically by the compiler.
    /// </param>
    /// <param name="lineNumber">
    ///     The source line number of the caller, supplied automatically by the compiler.
    /// </param>
    /// <returns>
    ///     The validated non-null value.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="subject"/> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     This is the flow-analysis-aware counterpart to <c>Guard().NotNull()</c>.
    ///     The <see cref="NotNullAttribute"/> informs nullable flow analysis that
    ///     <paramref name="subject"/> is non-null after a successful call.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsGuardNotNull<T>(
        [NotNull] this T? subject,
        string? message = null,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : class {
        var context = new AssertionContext(expression, memberName, filePath, lineNumber);
        if (subject is null)
            GuardPolicy.FailNull(context, message ?? "Value must not be null");

        return subject;
    }

    /// <summary>
    ///     Validates that the specified argument or precondition value is not
    ///     <see langword="null" />, building the failure message lazily.
    /// </summary>
    /// <remarks>
    ///     <paramref name="messageFactory" /> is required, receives the call-site context, and is invoked only in the failure branch.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T AsGuardNotNull<T>(
        [NotNull] this T? subject,
        Func<AssertionContext, string> messageFactory,
        [CallerArgumentExpression("subject")] string? expression = null,
        [CallerMemberName] string? memberName = null,
        [CallerFilePath] string? filePath = null,
        [CallerLineNumber] int lineNumber = 0
    )
        where T : class {
        var context = new AssertionContext(expression, memberName, filePath, lineNumber);
        if (subject is null)
            GuardPolicy.FailNull(context, messageFactory(context));

        return subject;
    }

    /// <summary>
///     Validates that the specified nullable value-type argument contains a value.
/// </summary>
/// <typeparam name="T">The underlying value type.</typeparam>
/// <param name="subject">
///     The nullable value to validate. When this method returns normally,
///     the compiler considers the value to be non-null.
/// </param>
/// <param name="message">
///     An optional custom failure message. When <see langword="null" />,
///     a default guard message is used.
/// </param>
/// <param name="expression">
///     The source expression that produced <paramref name="subject" />,
///     supplied automatically by the compiler and used as the argument name.
/// </param>
/// <param name="memberName">
///     The name of the calling member, supplied automatically by the compiler.
/// </param>
/// <param name="filePath">
///     The source file path of the caller, supplied automatically by the compiler.
/// </param>
/// <param name="lineNumber">
///     The source line number of the caller, supplied automatically by the compiler.
/// </param>
/// <returns>
///     The underlying non-null value.
/// </returns>
/// <exception cref="ArgumentNullException">
///     <paramref name="subject"/> has no value.
/// </exception>
[DebuggerStepThrough]
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public static T AsGuardNotNull<T>(
    [NotNull] this T? subject,
    string? message = null,
    [CallerArgumentExpression("subject")] string? expression = null,
    [CallerMemberName] string? memberName = null,
    [CallerFilePath] string? filePath = null,
    [CallerLineNumber] int lineNumber = 0
)
    where T : struct {
    var context = new AssertionContext(
        expression,
        memberName,
        filePath,
        lineNumber);

    if (!subject.HasValue)
        GuardPolicy.FailNull(
            context,
            message ?? "Value must have a value.");

    return subject.GetValueOrDefault();
}

/// <summary>
///     Validates that the specified nullable value-type argument contains a value, building the failure message lazily.
/// </summary>
/// <remarks>
///     <paramref name="messageFactory" /> is required, receives the call-site context, and is invoked only in the failure branch.
/// </remarks>
[DebuggerStepThrough]
[MethodImpl(MethodImplOptions.AggressiveInlining)]
public static T AsGuardNotNull<T>(
    [NotNull] this T? subject,
    Func<AssertionContext, string> messageFactory,
    [CallerArgumentExpression("subject")] string? expression = null,
    [CallerMemberName] string? memberName = null,
    [CallerFilePath] string? filePath = null,
    [CallerLineNumber] int lineNumber = 0
)
    where T : struct {
    var context = new AssertionContext(
        expression,
        memberName,
        filePath,
        lineNumber);

    if (!subject.HasValue)
        GuardPolicy.FailNull(
            context,
            messageFactory(context));

    return subject.GetValueOrDefault();
}
}