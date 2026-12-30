using System.Reflection;

namespace VishwakarmaKaushal.Application.Tests.Infrastructure;

/// <summary>
/// A stand-in for a port (repository, sender…). A test sets the answers it needs; plain Task calls succeed on their
/// own, and a call that returns a value nobody set throws, so an unexpected question is never answered by accident.
/// Every call is recorded.
/// </summary>
public sealed class Stub<T> where T : class
{
    private readonly Dictionary<string, Func<object?[], object?>> _answers = [];

    public Stub()
    {
        Port = DispatchProxy.Create<T, StubProxy>();
        ((StubProxy)(object)Port).Handler = Handle;
    }

    public T Port { get; }

    public List<(string Method, object?[] Args)> Calls { get; } = [];

    /// <summary>Answers an async method.</summary>
    public Stub<T> Returns<TResult>(string method, Func<object?[], TResult> answer)
    {
        _answers[method] = args => Task.FromResult(answer(args));
        return this;
    }

    public Stub<T> Returns<TResult>(string method, TResult value) => Returns(method, _ => value);

    /// <summary>Answers a method that is not async.</summary>
    public Stub<T> ReturnsNow(string method, Func<object?[], object?> answer)
    {
        _answers[method] = answer;
        return this;
    }

    public IReadOnlyList<object?[]> CallsTo(string method) => Calls.Where(c => c.Method == method).Select(c => c.Args).ToList();

    private object? Handle(MethodInfo method, object?[] args)
    {
        Calls.Add((method.Name, args));
        if (_answers.TryGetValue(method.Name, out var answer)) return answer(args);
        if (method.ReturnType == typeof(Task)) return Task.CompletedTask;
        throw new InvalidOperationException($"{typeof(T).Name}.{method.Name} was called, but the test set no answer.");
    }
}

/// <summary>Used by <see cref="Stub{T}"/>; DispatchProxy needs a class it can inherit from.</summary>
public class StubProxy : DispatchProxy
{
    internal Func<MethodInfo, object?[], object?> Handler { get; set; } = (_, _) => null;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args ?? []);
}
