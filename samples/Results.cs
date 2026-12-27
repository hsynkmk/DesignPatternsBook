using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Patterns.Results;

public enum ErrorKind { Invalid, NotFound, Conflict }

public record Error(ErrorKind Kind, string Code, string Message);

public class Result<T>
{
    private Result(T? value, Error? error) => (Value, Error) = (value, error);

    public T? Value { get; }
    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value, null);
    public static implicit operator Result<T>(Error error) => new(default, error);

    public Result<TNext> Then<TNext>(Func<T, Result<TNext>> next) => IsSuccess ? next(Value) : Error;
}

public record Voucher(string Code, decimal Amount, DateOnly ValidUntil, bool IsUsed);

public static class VoucherErrors
{
    public static Error Unknown(string code) => new(ErrorKind.NotFound, "voucher.unknown", $"There is no voucher {code}.");
    public static readonly Error Expired = new(ErrorKind.Invalid, "voucher.expired", "This voucher has expired.");
    public static readonly Error Used = new(ErrorKind.Conflict, "voucher.used", "This voucher was already used.");
}

public class Vouchers(IEnumerable<Voucher> vouchers, TimeProvider clock)
{
    private readonly Dictionary<string, Voucher> _vouchers = vouchers.ToDictionary(voucher => voucher.Code);

    public Result<Voucher> Redeem(string code)
    {
        if (!_vouchers.TryGetValue(code, out var voucher)) return VoucherErrors.Unknown(code);
        if (voucher.IsUsed) return VoucherErrors.Used;
        if (voucher.ValidUntil < DateOnly.FromDateTime(clock.GetUtcNow().Date)) return VoucherErrors.Expired;

        return _vouchers[code] = voucher with { IsUsed = true };
    }
}

public static class ResultHttpExtensions
{
    public static Results<Ok<T>, ProblemHttpResult> ToHttp<T>(this Result<T> result)
    {
        if (result.IsSuccess) return TypedResults.Ok(result.Value);

        var status = result.Error.Kind switch
        {
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return TypedResults.Problem(result.Error.Message, statusCode: status,
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
    }
}

public class ResultTests
{
    private static Vouchers NewVouchers() => new(
        [new("TEA10", 10m, DateOnly.MaxValue, false), new("OLD", 5m, new DateOnly(2020, 1, 1), false)], TimeProvider.System);

    [Fact]
    public void A_voucher_works_once()
    {
        var vouchers = NewVouchers();

        Assert.Equal(10m, vouchers.Redeem("TEA10").Value?.Amount);
        Assert.Equal(VoucherErrors.Used, vouchers.Redeem("TEA10").Error);
    }

    [Theory]
    [InlineData("OLD", 400)]
    [InlineData("NOPE", 404)]
    public void Errors_become_status_codes(string code, int expected)
    {
        var response = Assert.IsType<ProblemHttpResult>(NewVouchers().Redeem(code).ToHttp().Result);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public void Then_skips_the_next_step_after_an_error()
    {
        var called = false;

        var result = NewVouchers().Redeem("OLD").Then<string>(voucher => { called = true; return voucher.Code; });

        Assert.False(called);
        Assert.Equal(VoucherErrors.Expired, result.Error);
    }
}
