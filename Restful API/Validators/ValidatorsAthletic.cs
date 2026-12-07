using FluentValidation;
using Restful_API.Models;

namespace Restful_API.Validators
{
    public class ValidatorsAthletic
    {
        public class AthleteClientValidator : AbstractValidator<AthleteClientDocument>
        {
            public AthleteClientValidator()
            {
                RuleFor(client => client.FullName)
                    .NotEmpty().WithMessage("Ім'я не може бути порожнім.")
                    .Length(3, 50).WithMessage("Ім'я має містити від 3 до 50 символів.");

                RuleFor(client => client.Email)
                    .NotEmpty().WithMessage("Email є обов'язковим.")
                    .EmailAddress().WithMessage("Неправильний формат Email.");

                RuleFor(client => client.PhoneNumber)
                    .NotEmpty().WithMessage("Номер телефону є обов'язковим.")
                    .Matches(@"^\+380\d{9}$").WithMessage("Телефон має бути у форматі +380XXXXXXXXX.");

                RuleFor(client => client.AccountBalance)
                    .GreaterThanOrEqualTo(0).When(client => client.AccountBalance.HasValue)
                    .WithMessage("Баланс не може бути від'ємним.");
            }
        }
    }
}