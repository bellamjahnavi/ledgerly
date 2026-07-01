using FluentValidation;
using Ledgerly.Api.DTOs.Categories;

namespace Ledgerly.Api.Validators;

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryDto>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
