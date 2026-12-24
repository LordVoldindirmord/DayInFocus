using DayInFocus.Domain.Enum;

namespace DayInFocusAPI.RateLimiting
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class AuthRateLimitAttribute(AuthRequestKind kind) : Attribute
    {
        public AuthRequestKind Kind { get; } = kind;
    }
}