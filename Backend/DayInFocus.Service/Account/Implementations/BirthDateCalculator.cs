using DayInFocus.Domain.Enum;

namespace DayInFocus.Service.Account.Implementations
{
    /// <summary>
    /// Общие расчеты по дате рождения для профиля и гороскопа.
    /// </summary>
    public static class BirthDateCalculator
    {
        /// <summary>
        /// Определяет знак зодиака по месяцу и дню даты рождения.
        /// </summary>
        /// <param name="birthDate">Дата рождения без времени.</param>
        /// <returns>Знак зодиака, соответствующий месяцу и дню даты рождения.</returns>
        public static ZodiacSign GetZodiacSign(DateOnly birthDate)
        {
            var month = birthDate.Month;
            var day = birthDate.Day;

            if ((month == 1 && day >= 20) || (month == 2 && day <= 18))
                return ZodiacSign.Aquarius;

            if ((month == 2 && day >= 19) || (month == 3 && day <= 20))
                return ZodiacSign.Pisces;

            if ((month == 3 && day >= 21) || (month == 4 && day <= 19))
                return ZodiacSign.Aries;

            if ((month == 4 && day >= 20) || (month == 5 && day <= 20))
                return ZodiacSign.Taurus;

            if ((month == 5 && day >= 21) || (month == 6 && day <= 20))
                return ZodiacSign.Gemini;

            if ((month == 6 && day >= 21) || (month == 7 && day <= 22))
                return ZodiacSign.Cancer;

            if ((month == 7 && day >= 23) || (month == 8 && day <= 22))
                return ZodiacSign.Leo;

            if ((month == 8 && day >= 23) || (month == 9 && day <= 22))
                return ZodiacSign.Virgo;

            if ((month == 9 && day >= 23) || (month == 10 && day <= 22))
                return ZodiacSign.Libra;

            if ((month == 10 && day >= 23) || (month == 11 && day <= 21))
                return ZodiacSign.Scorpio;

            if ((month == 11 && day >= 22) || (month == 12 && day <= 21))
                return ZodiacSign.Sagittarius;

            return ZodiacSign.Capricorn;
        }

        /// <summary>
        /// Рассчитывает число полных лет на указанную календарную дату.
        /// </summary>
        /// <remarks>
        /// Для родившихся 29 февраля полный год наступает 1 марта невисокосного года.
        /// Расчет согласован с проверкой минимального возраста: дата рождения не позже
        /// текущей даты минус шесть лет соответствует возрасту не меньше шести лет.
        /// </remarks>
        /// <param name="birthDate">Дата рождения без времени.</param>
        /// <param name="today">Календарная дата расчета.</param>
        /// <returns>Количество полных лет, не меньше нуля.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="birthDate"/> позже <paramref name="today"/>.
        /// </exception>
        public static int GetAge(
            DateOnly birthDate,
            DateOnly today)
        {
            if (birthDate > today)
                throw new ArgumentOutOfRangeException(
                    nameof(birthDate),
                    birthDate,
                    "Дата рождения не может быть позже текущей даты"
                );

            var age = today.Year - birthDate.Year;

            if (today.Month < birthDate.Month
                || (today.Month == birthDate.Month && today.Day < birthDate.Day))
                age--;

            return age;
        }
    }
}