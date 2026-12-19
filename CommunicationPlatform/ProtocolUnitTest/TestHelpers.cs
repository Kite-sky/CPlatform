namespace ProtocolUnitTest;

/// <summary>测试辅助：统一的异常断言，避免依赖特定版本 MSTest 的 Assert.ThrowsException 解析。</summary>
internal static class TestAssert
{
    public static void Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return; // 预期异常类型
        }
        catch (Exception ex)
        {
            Assert.Fail($"预期抛出 {typeof(T).Name}，实际抛出 {ex.GetType().Name}");
            return;
        }
        Assert.Fail($"预期抛出 {typeof(T).Name}，但未抛出任何异常");
    }

    public static async Task ThrowsAsync<T>(Func<Task> action) where T : Exception
    {
        try
        {
            await action();
        }
        catch (T)
        {
            return;
        }
        catch (Exception ex)
        {
            Assert.Fail($"预期抛出 {typeof(T).Name}，实际抛出 {ex.GetType().Name}");
            return;
        }
        Assert.Fail($"预期抛出 {typeof(T).Name}，但未抛出任何异常");
    }
}
