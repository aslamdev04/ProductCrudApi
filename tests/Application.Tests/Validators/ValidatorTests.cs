using FluentValidation.TestHelper;
using ProductApi.Application.DTOs;
using ProductApi.Application.Validators;
using Xunit;

namespace Application.Tests.Validators;

public class CreateProductDtoValidatorTests
{
    private readonly CreateProductDtoValidator _validator = new();

    [Fact]
    public void Should_HaveError_WhenProductNameIsEmpty()
    {
        var model = new CreateProductDto { ProductName = "" };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ProductName);
    }

    [Fact]
    public void Should_HaveError_WhenProductNameExceedsMaxLength()
    {
        var model = new CreateProductDto { ProductName = new string('a', 256) };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ProductName);
    }

    [Fact]
    public void Should_NotHaveError_WhenProductNameIsValid()
    {
        var model = new CreateProductDto { ProductName = "Valid Product" };
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.ProductName);
    }
}

public class CreateItemDtoValidatorTests
{
    private readonly CreateItemDtoValidator _validator = new();

    [Fact]
    public void Should_HaveError_WhenProductIdIsZeroOrNegative()
    {
        var model = new CreateItemDto { ProductId = 0, Quantity = 1 };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.ProductId);
    }

    [Fact]
    public void Should_HaveError_WhenQuantityIsNegative()
    {
        var model = new CreateItemDto { ProductId = 1, Quantity = -5 };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Quantity);
    }

    [Fact]
    public void Should_NotHaveError_WhenModelIsValid()
    {
        var model = new CreateItemDto { ProductId = 1, Quantity = 0 };
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.ProductId);
        result.ShouldNotHaveValidationErrorFor(x => x.Quantity);
    }
}

public class RegisterDtoValidatorTests
{
    private readonly RegisterDtoValidator _validator = new();

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void Should_HaveError_WhenEmailIsInvalid(string email)
    {
        var model = new RegisterDto { Email = email, Password = "ValidPass123" };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("nouppercase123")]
    [InlineData("NOLOWERCASE123")]
    [InlineData("NoDigitsHere")]
    public void Should_HaveError_WhenPasswordDoesNotMeetComplexityRules(string password)
    {
        var model = new RegisterDto { Email = "user@example.com", Password = password };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Should_NotHaveError_WhenModelIsValid()
    {
        var model = new RegisterDto { Email = "user@example.com", Password = "ValidPass123" };
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
