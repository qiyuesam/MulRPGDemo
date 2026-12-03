using System;
using XLua;

internal sealed class QuestUiLua : IDisposable
{
    private const string Loader = @"
local function over_budget()
    error('Quest UI Lua instruction limit exceeded', 0)
end

local function run(fn, ...)
    debug.sethook(over_budget, '', 10000)
    local ok, result = pcall(fn, ...)
    debug.sethook()
    if not ok then error(result, 0) end
    return result
end

return function(source)
    local scope = {}
    local chunk, reason = load(source, 'quest UI', 't', scope)
    if not chunk then error(reason, 0) end
    run(chunk)
    local priority = scope.sort_priority
    if type(priority) ~= 'function' then error('sort_priority is required', 0) end

    return function(id, status)
        local value = run(priority, id, status)
        if type(value) ~= 'number' or value % 1 ~= 0 or value < -1000000 or value > 1000000 then
            error('sort_priority must return an integer from -1000000 to 1000000', 0)
        end
        return value
    end
end";

    private readonly LuaEnv environment;
    private LuaFunction priority;

    public QuestUiLua(string source)
    {
        environment = new LuaEnv();
        try
        {
            using (var load = (LuaFunction)environment.DoString(Loader, "QuestUiLua")[0])
                priority = load.Func<string, LuaFunction>(source);

            GetPriority(1, null);
            foreach (QuestStatus status in Enum.GetValues(typeof(QuestStatus)))
                GetPriority(1, status);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public int GetPriority(int id, QuestStatus? status) =>
        priority.Func<int, string, int>(id, status?.ToString() ?? "Available");

    public void Dispose()
    {
        priority?.Dispose();
        environment.Dispose();
    }
}
