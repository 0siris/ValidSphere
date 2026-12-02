using ValidSphere;

namespace ValidSphere.Tests;

public sealed class AsyncAssertionEntryExtensionsTests {
    private enum DraftStatus {
        Draft,
        Published
    }

    private sealed record LegalDraft(int Id, DraftStatus Status);

    private static async Task<T> CompleteLater<T>(T value) {
        await Task.Yield();
        return value;
    }

    private static async ValueTask<T> CompleteLaterAsValueTask<T>(T value) {
        await Task.Yield();
        return value;
    }

    [Fact]
    public async Task IsAsync_Task_returns_value_when_chain_passes() {
        var draft = await CompleteLater(new LegalDraft(1, DraftStatus.Draft))
            .IsAsync(a => a.Satisfy(static d => d.Status != DraftStatus.Published, "Published legal drafts cannot be deleted"));

        Assert.Equal(1, draft.Id);
    }

    [Fact]
    public async Task IsAsync_Task_throws_AssertException_with_message_and_expression() {
        var exception = await Assert.ThrowsAsync<AssertException>(async () => {
            await CompleteLater(new LegalDraft(1, DraftStatus.Published))
                .IsAsync(a => a.Satisfy(static d => d.Status != DraftStatus.Published, "Published legal drafts cannot be deleted"));
        });

        Assert.Contains("Published legal drafts cannot be deleted", exception.Message);
        Assert.Equal("CompleteLater(new LegalDraft(1, DraftStatus.Published))", exception.Expression);
    }

    [Fact]
    public async Task IsAsync_Task_runs_whole_chain() {
        await Assert.ThrowsAsync<AssertException>(async () => {
            await CompleteLater(5).IsAsync(a => a.Greater(0).Less(5));
        });
    }

    [Fact]
    public async Task IsAsync_Task_refines_with_NotNull() {
        string value = await CompleteLater<string?>("text").IsAsync(a => a.NotNull());

        Assert.Equal("text", value);
    }

    [Fact]
    public async Task IsAsync_Task_NotNull_rejects_null() {
        await Assert.ThrowsAsync<AssertException>(async () => {
            await CompleteLater<string?>(null).IsAsync(a => a.NotNull());
        });
    }

    [Fact]
    public async Task IsAsync_Task_propagates_source_exception_unchanged() {
        var pending = Task.FromException<int>(new InvalidOperationException("Sequence contains no elements"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () => {
            await pending.IsAsync(a => a.Greater(0));
        });

        Assert.Equal("Sequence contains no elements", exception.Message);
    }

    [Fact]
    public async Task IsAsync_Task_propagates_cancellation_as_canceled_task() {
        var pending = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        var asserted = pending.IsAsync(a => a.Greater(0));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await asserted);
        Assert.True(asserted.IsCanceled);
    }

    [Fact]
    public void IsAsync_Task_rejects_null_arguments_synchronously() {
        Assert.Throws<ArgumentNullException>(() => { _ = ((Task<int>)null!).IsAsync(a => a.Greater(0)); });
        Assert.Throws<ArgumentNullException>(() => { _ = Task.FromResult(1).IsAsync<int, int>(null!); });
    }

    [Fact]
    public async Task IsAsync_ValueTask_returns_value_when_completed_synchronously() {
        var value = await new ValueTask<int>(5).IsAsync(a => a.Greater(0));

        Assert.Equal(5, value);
    }

    [Fact]
    public async Task IsAsync_ValueTask_returns_value_when_completed_asynchronously() {
        var value = await CompleteLaterAsValueTask(5).IsAsync(a => a.Greater(0));

        Assert.Equal(5, value);
    }

    [Fact]
    public async Task IsAsync_ValueTask_throws_AssertException() {
        await Assert.ThrowsAsync<AssertException>(async () => {
            await CompleteLaterAsValueTask(0).IsAsync(a => a.Greater(0));
        });
    }

    [Fact]
    public void IsAsync_ValueTask_rejects_null_assert_synchronously() {
        Assert.Throws<ArgumentNullException>(() => { _ = new ValueTask<int>(1).IsAsync<int, int>(null!); });
    }

    [Fact]
    public async Task GuardAsync_Task_returns_value_when_chain_passes() {
        var value = await CompleteLater(5).GuardAsync(a => a.Greater(0));

        Assert.Equal(5, value);
    }

    [Fact]
    public async Task GuardAsync_Task_throws_ArgumentException() {
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => {
            await CompleteLater(0).GuardAsync(a => a.Greater(0));
        });
    }

    [Fact]
    public async Task GuardAsync_ValueTask_throws_ArgumentException() {
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => {
            await CompleteLaterAsValueTask(0).GuardAsync(a => a.Greater(0));
        });
    }

    [Fact]
    public async Task GuardAsync_ValueTask_returns_value_when_completed_synchronously() {
        var value = await new ValueTask<int>(5).GuardAsync(a => a.Greater(0));

        Assert.Equal(5, value);
    }

    [Fact]
    public async Task IsAsync_Task_honors_OnFailure_in_chain() {
        await Assert.ThrowsAsync<TimeoutException>(async () => {
            await CompleteLater(0).IsAsync(a => a.OnFailure(static f => new TimeoutException(f.Message)).Greater(0));
        });
    }
}
