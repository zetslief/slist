using System.Diagnostics.CodeAnalysis;

namespace Serv.Methods;

public readonly union Result<TValue, TError>(TValue, TError)
{
    public Result<TValue, TError> AndThen(Func<TValue, Result<TValue, TError>> func) => this switch
    {
        TValue value => func(value),
        TError error => error,
        null => throw new InvalidOperationException($"{GetType()} has no value."),
    };

    public Result<TNewValue, TError> Map<TNewValue>(Func<TValue, Result<TNewValue, TError>> func) => this switch
    {
        TValue value => func(value),
        TError error => error,
        null => throw new InvalidOperationException($"{GetType()} has no value."),
    };

    public bool Try([NotNullWhen(true)] out TValue? value, [NotNullWhen(false)] out TError? error)
    {
        switch (this)
        {
            case TValue v:
                value = v;
                error = default; // Why null cannot be used here?
                return true;
            case TError e:
                value = default; // Why null cannot be used here?
                error = e;
                return false;
            default:
                throw new InvalidOperationException($"{GetType()} has no value or error.");
        }
    }

    public bool TryError([NotNullWhen(false)] out TValue? value, [NotNullWhen(true)] out TError? error)
    {
        switch (this)
        {
            case TValue v:
                value = v;
                error = default; // Why null cannot be used here?
                return false;
            case TError e:
                value = default; // Why null cannot be used here?
                error = e;
                return true;
            default:
                throw new InvalidOperationException($"{GetType()} has no value or error.");
        }
    }
}