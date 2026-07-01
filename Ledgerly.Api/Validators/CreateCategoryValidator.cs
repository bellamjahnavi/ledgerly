using FluentValidation;
using Ledgerly.Api.DTOs.Categories;

namespace Ledgerly.Api.Validators;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryDto>
{
    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
