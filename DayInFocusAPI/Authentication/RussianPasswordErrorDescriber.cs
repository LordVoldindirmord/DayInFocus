using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DayInFocusAPI.Authentication
{
    public sealed class RussianPasswordErrorDescriber : IdentityErrorDescriber
    {
        private readonly PasswordOptions _passwordOptions;

        public RussianPasswordErrorDescriber(IOptions<IdentityOptions> options)
        {
            _passwordOptions = options.Value.Password;
        }

        /// <inheritdoc/>
        public override IdentityError PasswordTooShort(int length) =>
            DescribePasswordRequirements(
                base.PasswordTooShort(length),
                length
            );

        /// <inheritdoc/>
        public override IdentityError PasswordRequiresNonAlphanumeric() =>
            DescribePasswordRequirements(base.PasswordRequiresNonAlphanumeric());

        /// <inheritdoc/>
        public override IdentityError PasswordRequiresDigit() =>
            DescribePasswordRequirements(base.PasswordRequiresDigit());

        /// <inheritdoc/>
        public override IdentityError PasswordRequiresLower() =>
            DescribePasswordRequirements(base.PasswordRequiresLower());

        /// <inheritdoc/>
        public override IdentityError PasswordRequiresUpper() =>
            DescribePasswordRequirements(base.PasswordRequiresUpper());

        /// <inheritdoc/>
        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        {
            var error = base.PasswordRequiresUniqueChars(uniqueChars);
            error.Description = $"Количество разных символов в пароле должно быть не меньше {uniqueChars}.";

            return error;
        }

        /// <summary>
        /// Заменить описание ошибки пароля общими требованиями и примерами, сохранив код Identity.
        /// </summary>
        /// <param name="error">Ошибка, созданная базовым IdentityErrorDescriber.</param>
        /// <param name="requiredLength">Минимальная длина; null означает текущее значение PasswordOptions.</param>
        /// <returns>Та же ошибка с русским описанием. Проверка пароля не выполняется и ее правила не меняются.</returns>
        private IdentityError DescribePasswordRequirements(
            IdentityError error,
            int? requiredLength = null)
        {
            var length = requiredLength ?? _passwordOptions.RequiredLength;
            error.Description = $"Минимум {length} символов: строчная и прописная латинские буквы, цифра и специальный символ. "
                + "Например: строчная – L, прописная – l, цифра – 7, специальный символ – .!,?#";

            return error;
        }
    }
}