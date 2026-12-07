using FluentValidation;
using MongoDB.Bson;
using Restful_API.Models;

namespace Restful_API.Validators
{
    public class ValidatorReserve
    {
        public class CourtReservationValidator : AbstractValidator<CourtReservationDocument>
        {
            public CourtReservationValidator()
            {
                RuleFor(res => res.SportCourtId)
                    .NotEmpty().WithMessage("ID корту є обов'язковим.")
                    .Must(id => ObjectId.TryParse(id, out _)).WithMessage("Некоректний формат ObjectId для корту.");

                RuleFor(res => res.AthleteClientId)
                    .NotEmpty().WithMessage("ID клієнта є обов'язковим.")
                    .Must(id => ObjectId.TryParse(id, out _)).WithMessage("Некоректний формат ObjectId для клієнта.");

                RuleFor(res => res.StartTime)
                    .NotNull().WithMessage("Час початку є обов'язковим.")
                    .GreaterThan(DateTime.Now).WithMessage("Час бронювання має бути в майбутньому.");

                RuleFor(res => res.DurationMinute)
                    .NotNull().WithMessage("Тривалість є обов'язковою.")
                    .GreaterThan(0).WithMessage("Тривалість має бути більшою за 0.")
                    .Must(d => d % 30 == 0).WithMessage("Тривалість бронювання має бути кратною 30 хвилинам.");

                RuleFor(res => res.RentedRockets)
                    .GreaterThanOrEqualTo(0).When(res => res.RentedRockets.HasValue)
                    .WithMessage("Кількість ракеток не може бути від'ємною.");

                RuleFor(res => res.RentedBalls)
                    .GreaterThanOrEqualTo(0).When(res => res.RentedBalls.HasValue)
                    .WithMessage("Кількість м'ячів не може бути від'ємною.");
            }
        }
    }
}