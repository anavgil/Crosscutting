using Crosscutting.Application.Dtos;
using Crosscutting.Application.Messages.Base;
using Crosscutting.Application.Validations;
using FluentValidation.TestHelper;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ApiConventionsTests
{
    [TestMethod]
    public void PagedResult_create_computes_metadata_and_bounds()
    {
        var first = PagedResult<string>.Create(["a", "b"], pageNumber: 1, pageSize: 2, totalCount: 5);
        var last = PagedResult<string>.Create(["e"], pageNumber: 3, pageSize: 2, totalCount: 5);
        var empty = PagedResult<string>.Create([], pageNumber: 1, pageSize: 20, totalCount: 0);

        Assert.AreEqual(1, first.PageNumber);
        Assert.AreEqual(3, first.TotalPages);
        Assert.IsTrue(first.IsFirstPage);
        Assert.IsFalse(first.IsLastPage);
        Assert.AreEqual(2, first.Count);

        Assert.IsFalse(last.IsFirstPage);
        Assert.IsTrue(last.IsLastPage);
        Assert.AreEqual(1, last.Count);

        Assert.AreEqual(0, empty.TotalPages);
        Assert.AreEqual(0, empty.Count);
        Assert.IsTrue(empty.IsLastPage);
    }

    [TestMethod]
    public void PagedResult_create_rejects_invalid_arguments()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            PagedResult<string>.Create(null!, 1, 10, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            PagedResult<string>.Create([], 0, 10, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            PagedResult<string>.Create([], 1, 0, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            PagedResult<string>.Create([], 1, 10, -1));
    }

    [TestMethod]
    public void ApiResponses_build_success_and_failure_envelopes()
    {
        var success = ApiResponses.Success("value");
        var successNull = ApiResponses.Success<string>(null);
        var scalar = ApiResponses.SuccessScalar<int>(42);
        var failure = ApiResponses.Failure<string>(new ApiError("code", "description"));
        var failureScalar = ApiResponses.FailureScalar<int>(new ApiError("code", "description"));

        Assert.IsTrue(success.IsSuccess);
        Assert.AreEqual("value", success.Data);
        Assert.IsTrue(successNull.IsSuccess);
        Assert.IsNull(successNull.Data);
        Assert.IsTrue(scalar.IsSuccess);
        Assert.AreEqual((int?)42, scalar.Data);

        Assert.IsFalse(failure.IsSuccess);
        Assert.IsNull(failure.Data);
        Assert.AreEqual(1, failure.ErrorMessages!.Count);
        Assert.AreEqual("code", failure.ErrorMessages[0].Code);

        Assert.IsFalse(failureScalar.IsSuccess);
        Assert.AreEqual(1, failureScalar.ErrorMessages!.Count);
    }

    [TestMethod]
    public void ApiResponses_build_paged_and_failure_paged_envelopes()
    {
        var paged = ApiResponses.Paged(new[] { "a", "b" }, pageNumber: 1, pageSize: 2, totalCount: 5);
        var fromExisting = ApiResponses.FromPaged(new PagedResult<string>
        {
            PageNumber = 2,
            TotalPages = 4,
            IsFirstPage = false,
            IsLastPage = false,
            Count = 2,
            Items = ["c", "d"]
        });
        var failure = ApiResponses.FailurePaged<string>(new ApiError("code", "description"));

        Assert.IsTrue(paged.IsSuccess);
        Assert.AreEqual(1, paged.PageNumber);
        Assert.AreEqual(3, paged.TotalPages);
        Assert.AreEqual(2, paged.Count);
        CollectionAssert.AreEqual(new[] { "a", "b" }, paged.Data!.ToArray());

        Assert.AreEqual(2, fromExisting.PageNumber);
        Assert.AreEqual(4, fromExisting.TotalPages);
        Assert.AreEqual(2, fromExisting.Count);
        CollectionAssert.AreEqual(new[] { "c", "d" }, fromExisting.Data!.ToArray());

        Assert.IsFalse(failure.IsSuccess);
        Assert.AreEqual(0, failure.Data!.Count);
        Assert.AreEqual(1, failure.ErrorMessages!.Count);
    }

    [TestMethod]
    public void ApiQueryConventions_parse_and_validate_sort_fields()
    {
        var sort = ApiQueryConventions.ParseSort("name,-price, NAME", ["name", "price"]);

        Assert.AreEqual(3, sort.Count);
        Assert.AreEqual(new ApiSortField("name", false), sort[0]);
        Assert.AreEqual(new ApiSortField("price", true), sort[1]);
        Assert.AreEqual(new ApiSortField("NAME", false), sort[2]);
        Assert.AreEqual(0, ApiQueryConventions.ParseSort("  ", ["name"]).Count);

        Assert.ThrowsExactly<ArgumentException>(() =>
            ApiQueryConventions.ParseSort("unknown", ["name"]));
        Assert.ThrowsExactly<ArgumentException>(() =>
            ApiQueryConventions.ParseSort("-", ["name"]));
    }

    [TestMethod]
    public void ApiQueryConventions_parse_and_validate_filter_fields()
    {
        var filters = ApiQueryConventions.ParseFilter("name:apple, Category:fruit", ["NAME", "category"]);

        Assert.AreEqual(2, filters.Count);
        Assert.AreEqual(new ApiFilterField("name", "apple"), filters[0]);
        Assert.AreEqual(new ApiFilterField("Category", "fruit"), filters[1]);
        Assert.AreEqual(0, ApiQueryConventions.ParseFilter(null, ["name"]).Count);

        Assert.ThrowsExactly<ArgumentException>(() =>
            ApiQueryConventions.ParseFilter("invalid", ["name"]));
        Assert.ThrowsExactly<ArgumentException>(() =>
            ApiQueryConventions.ParseFilter("name:", ["name"]));
        Assert.ThrowsExactly<ArgumentException>(() =>
            ApiQueryConventions.ParseFilter("other:value", ["name"]));
    }

    [TestMethod]
    public void Validators_accept_valid_paging_and_reject_invalid_values()
    {
        var defaults = new ApiPagingOptions();
        var validator = new ApiPagedRequestValidator(defaults);

        validator.TestValidate(new ApiPagedRequest(1, defaults.MaxPageSize)).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(new ApiPagedRequest(0, 10)).ShouldHaveValidationErrorFor(request => request.Index);
        validator.TestValidate(new ApiPagedRequest(1, 0)).ShouldHaveValidationErrorFor(request => request.PageSize);
        validator.TestValidate(new ApiPagedRequest(1, defaults.MaxPageSize + 1))
            .ShouldHaveValidationErrorFor(request => request.PageSize);

        var optionsValidator = new ApiPagingOptionsValidator();
        Assert.IsTrue(optionsValidator.Validate(null, defaults).Succeeded);
        Assert.IsTrue(optionsValidator.Validate(null, new ApiPagingOptions { DefaultPageSize = 10, MaxPageSize = 10 }).Succeeded);
        Assert.IsFalse(optionsValidator.Validate(null, new ApiPagingOptions { DefaultPageSize = 0 }).Succeeded);
        Assert.IsFalse(optionsValidator.Validate(null, new ApiPagingOptions { MaxPageSize = 1001 }).Succeeded);
        Assert.IsFalse(optionsValidator.Validate(null, new ApiPagingOptions { DefaultPageSize = 50, MaxPageSize = 10 }).Succeeded);
    }

    [TestMethod]
    public async Task Endpoint_handler_pattern_combines_paging_query_parsing_and_paged_response()
    {
        var options = new ApiPagingOptions();
        var paging = new ApiPagedRequest(1, 2);
        var validation = await new ApiPagedRequestValidator(options).ValidateAsync(paging);

        Assert.IsTrue(validation.IsValid);

        var sort = ApiQueryConventions.ParseSort("name,-price", ["name", "price"]);
        var filters = ApiQueryConventions.ParseFilter("category:fruit", ["category"]);
        var paged = PagedResult<string>.Create(["apple", "apricot"], paging.Index, paging.PageSize, totalCount: 5);
        var response = ApiResponses.FromPaged(paged);

        Assert.AreEqual(2, sort.Count);
        Assert.AreEqual(1, filters.Count);
        Assert.IsTrue(response.IsSuccess);
        Assert.AreEqual(1, response.PageNumber);
        Assert.AreEqual(3, response.TotalPages);
        Assert.IsTrue(response.IsFirstPage);
        Assert.IsFalse(response.IsLastPage);
        Assert.AreEqual(2, response.Count);
    }
}
