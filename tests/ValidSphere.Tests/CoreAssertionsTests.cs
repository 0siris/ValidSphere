using ValidSphere;

namespace ValidSphere.Tests;

public sealed class CoreAssertionsTests {
    [Fact]
    public void Eq_accepts_equal() {
        5.Is().Eq(5);
    }

    [Fact]
    public void Eq_rejects_unequal() {
        Assert.Throws<AssertException>(() => { 5.Is().Eq(6); });
    }

    [Fact]
    public void Eq_guard_rejects_unequal() {
        Assert.ThrowsAny<ArgumentException>(() => { 5.Guard().Eq(6); });
    }

    [Fact]
    public void NotEq_accepts_unequal() {
        5.Is().NotEq(6);
    }

    [Fact]
    public void NotEq_rejects_equal() {
        Assert.Throws<AssertException>(() => { 5.Is().NotEq(5); });
    }

    [Fact]
    public void NotEq_guard_rejects_equal() {
        Assert.ThrowsAny<ArgumentException>(() => { 5.Guard().NotEq(5); });
    }

    [Fact]
    public void True_accepts_true() {
        true.Is().True();
    }

    [Fact]
    public void True_rejects_false() {
        Assert.Throws<AssertException>(() => { false.Is().True(); });
    }

    [Fact]
    public void True_guard_rejects_false() {
        Assert.ThrowsAny<ArgumentException>(() => { false.Guard().True(); });
    }

    [Fact]
    public void False_accepts_false() {
        false.Is().False();
    }

    [Fact]
    public void False_rejects_true() {
        Assert.Throws<AssertException>(() => { true.Is().False(); });
    }

    [Fact]
    public void False_guard_rejects_true() {
        Assert.ThrowsAny<ArgumentException>(() => { true.Guard().False(); });
    }

    [Fact]
    public void Satisfy_condition_accepts_true() {
        5.Is().Satisfy(true);
    }

    [Fact]
    public void Satisfy_condition_rejects_false() {
        Assert.Throws<AssertException>(() => { 5.Is().Satisfy(false); });
    }

    [Fact]
    public void Satisfy_condition_guard_rejects_false() {
        Assert.ThrowsAny<ArgumentException>(() => { 5.Guard().Satisfy(false); });
    }

    [Fact]
    public void Satisfy_condition_skips_interpolated_message_when_true() {
        var calls = 0;
        5.Is().Satisfy(true, $"evaluated {++calls}");
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Satisfy_condition_builds_interpolated_message_when_false() {
        var value = 42;
        var ex = Assert.Throws<AssertException>(() => { 5.Is().Satisfy(false, $"value {value:D4}"); });
        Assert.Contains("value 0042", ex.Message);
    }

    [Fact]
    public void Satisfy_condition_formats_interpolated_message_like_string_interpolation() {
        var number = 7;
        var text = "ab";
        var expected = $"[{number,4}][{number,-4:D2}][{text.AsSpan()}][{null}][{text,3}]";

        var ex = Assert.Throws<AssertException>(() => {
            5.Is().Satisfy(false, $"[{number,4}][{number,-4:D2}][{text.AsSpan()}][{null}][{text,3}]");
        });

        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void True_skips_interpolated_message_when_true() {
        var calls = 0;
        true.Is().True($"evaluated {++calls}");
        Assert.Equal(0, calls);
    }

    [Fact]
    public void True_builds_interpolated_message_when_false() {
        var value = 42;
        var ex = Assert.Throws<AssertException>(() => { false.Is().True($"value {value}"); });
        Assert.Contains("value 42", ex.Message);
    }

    [Fact]
    public void False_skips_interpolated_message_when_false() {
        var calls = 0;
        false.Is().False($"evaluated {++calls}");
        Assert.Equal(0, calls);
    }

    [Fact]
    public void False_builds_interpolated_message_when_true() {
        var value = 42;
        var ex = Assert.Throws<AssertException>(() => { true.Is().False($"value {value}"); });
        Assert.Contains("value 42", ex.Message);
    }

    [Fact]
    public void Satisfy_predicate_accepts_match() {
        5.Is().Satisfy(x => x > 0);
    }

    [Fact]
    public void Satisfy_predicate_rejects_mismatch() {
        Assert.Throws<AssertException>(() => { 5.Is().Satisfy(x => x < 0); });
    }

    [Fact]
    public void Satisfy_predicate_guard_rejects_mismatch() {
        Assert.ThrowsAny<ArgumentException>(() => { 5.Guard().Satisfy(x => x < 0); });
    }

    [Fact]
    public void MessageFactory_builds_message_lazily() {
        var ex = Assert.Throws<AssertException>(() => { 5.Is().Eq(6, _ => "lazy"); });
        Assert.Contains("lazy", ex.Message);

        var invoked = false;
        5.Is().Eq(5, _ => { invoked = true; return "lazy"; });
        Assert.False(invoked);
    }

    [Fact]
    public void Custom_message_surfaces() {
        var ex = Assert.Throws<AssertException>(() => { 5.Is().Eq(6, "custom"); });
        Assert.Contains("custom", ex.Message);
    }
}
