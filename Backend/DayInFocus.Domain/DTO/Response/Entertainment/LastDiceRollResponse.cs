namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Последний бросок кубика пользователя.
    /// </summary>
    public sealed record LastDiceRollResponse
    {
        /// <summary>
        /// Последний бросок; <c>null</c>, если бросков еще не было.
        /// </summary>
        public DiceRollResponse? Roll { get; init; }
    }
}