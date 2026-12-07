using FluentValidation;
using Restful_API.Models;

namespace Restful_API.Validators
{
    public class ValidatorCourt
    {
        public class SportCourtValidator : AbstractValidator<SportCourtDocument>
        {
            public SportCourtValidator()
            {
                RuleFor(court => court.Name)
                    .NotEmpty().WithMessage("Назва корту є обов'язковою.")
                    .Length(3, 50).WithMessage("Назва має містити від 3 до 50 символів.");

                RuleFor(court => court.PriceForHour)
                    .GreaterThan(0).WithMessage("Ціна за годину має бути більшою за нуль.")
                    .LessThanOrEqualTo(10000).WithMessage("Ціна за годину виглядає нереалістично великою.");
            }
        }
    }
}