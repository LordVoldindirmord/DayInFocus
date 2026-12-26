namespace DayInFocus.Service.Auth.Attributes
{
    /// <summary>
    /// Вход по независимому подтверждению личности. Cookie из запроса не используется
    /// для входа, предыдущая сессия заменяется только после создания новой.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class NewSessionAttribute : Attribute;
}