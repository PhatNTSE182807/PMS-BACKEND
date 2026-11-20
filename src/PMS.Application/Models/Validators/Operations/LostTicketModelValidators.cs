using FluentValidation;
using PMS.Application.Models.Operations;

namespace PMS.Application.Models.Validators.Operations;

/// <summary>Lost ticket report at the gate: the reason is stored on the case (500 characters).</summary>
public class LostTicketModelValidator : AbstractValidator<LostTicketModel>
{
    public LostTicketModelValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("A reason is required.")
            .MaximumLength(500).WithMessage("The reason must not exceed 500 characters.");
    }
}

