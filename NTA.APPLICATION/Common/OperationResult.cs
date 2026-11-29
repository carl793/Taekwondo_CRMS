namespace NTA.APPLICATION.Common;

/// <summary>
/// Outcome of a service call. Services never throw for validation or permission
/// problems — they return the reasons so the UI can show them next to the form.
/// </summary>
public class OperationResult
{
    public List<string> Errors { get; } = new();
    public bool Succeeded => Errors.Count == 0;
    public string ErrorText => string.Join(Environment.NewLine, Errors);

    public static OperationResult Ok() => new();

    public static OperationResult Fail(params string[] errors)
    {
        var result = new OperationResult();
        result.Errors.AddRange(errors);
        return result;
    }

    public static OperationResult Fail(IEnumerable<string> errors)
    {
        var result = new OperationResult();
        result.Errors.AddRange(errors);
        return result;
    }
}

/// <summary>
/// Outcome of an all-or-nothing change over many athletes: when any row is refused nothing is
/// saved, and <see cref="Problems"/> says which row and why, so the grid can show it.
/// </summary>
public sealed class BulkResult : OperationResult
{
    public Dictionary<Guid, string> Problems { get; } = new();
    /// <summary>What happened, in words, when it succeeded.</summary>
    public string Message { get; private init; } = "";
    /// <summary>The record created, when there is one.</summary>
    public Guid Id { get; private init; }

    public static BulkResult Done(string message, Guid id = default) => new() { Message = message, Id = id };

    public new static BulkResult Fail(params string[] errors)
    {
        var result = new BulkResult();
        result.Errors.AddRange(errors);
        return result;
    }

    public new static BulkResult Fail(IEnumerable<string> errors) => Fail(errors.ToArray());

    /// <summary>One line per refused row ("Name: why").</summary>
    public static BulkResult Refuse(IEnumerable<(Guid Id, string Name, string Problem)> rows, string heading)
    {
        var result = new BulkResult();
        foreach (var (id, name, problem) in rows)
        {
            result.Problems.TryAdd(id, problem);
            result.Errors.Add($"{name}: {problem}");
        }
        if (result.Errors.Count > 0) result.Errors.Insert(0, heading);
        return result;
    }
}

public sealed class OperationResult<T> : OperationResult
{
    public T? Value { get; private init; }

    public static OperationResult<T> Ok(T value) => new() { Value = value };

    public new static OperationResult<T> Fail(params string[] errors)
    {
        var result = new OperationResult<T>();
        result.Errors.AddRange(errors);
        return result;
    }

    public new static OperationResult<T> Fail(IEnumerable<string> errors)
    {
        var result = new OperationResult<T>();
        result.Errors.AddRange(errors);
        return result;
    }
}
