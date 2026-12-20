using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Offer;

namespace NursingMarketplace.Tests;

public sealed class OfferAuthorizationTests
{
    [Fact]
    public void NurseOfferActions_RequireApprovedNursePolicy()
    {
        AssertPolicy(typeof(OffersController), nameof(OffersController.Submit));
        AssertPolicy(typeof(OffersController), nameof(OffersController.Update));
        AssertPolicy(typeof(OffersController), nameof(OffersController.Withdraw));
    }

    [Fact]
    public void ClientOfferActions_RequireClientRole()
    {
        AssertRole(
            typeof(OffersController),
            nameof(OffersController.GetForRequest));
        AssertRole(typeof(OffersController), nameof(OffersController.Reject));
    }

    [Fact]
    public void NurseOffersController_RequiresApprovedNursePolicy()
    {
        var classAttribute = typeof(NurseOffersController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(classAttribute);
        Assert.Equal(AppPolicies.ApprovedNurse, classAttribute.Policy);
    }

    [Fact]
    public void OfferResponses_DoNotExposePatientOrAddressData()
    {
        var nurseProperties = typeof(NurseOfferResponse)
            .GetProperties()
            .Select(p => p.Name)
            .ToList();

        var clientProperties = typeof(ClientOfferResponse)
            .GetProperties()
            .Select(p => p.Name)
            .ToList();

        AssertPatientAndAddressFieldsHidden(nurseProperties);
        AssertPatientAndAddressFieldsHidden(clientProperties);

        Assert.Contains("NurseAverageRating", clientProperties);
        Assert.Contains("NurseRatingCount", clientProperties);
        Assert.Contains("NurseExperienceYears", clientProperties);
    }

    [Fact]
    public void OfferEndpoints_DocumentPerOperationErrorCodes()
    {
        AssertExampleCodes(
            nameof(OffersController.Submit),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "GENDER_MISMATCH",
            "AREA_NOT_COVERED",
            "NOT_QUALIFIED",
            "REQUEST_NOT_FOUND",
            "OFFER_DUPLICATE",
            "QUOTA_EXCEEDED",
            "REQUEST_CLOSED",
            "NOT_AVAILABLE");

        AssertExampleCodes(
            nameof(OffersController.Update),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "OFFER_NOT_FOUND",
            "OFFER_NOT_ACTIVE");

        AssertExampleCodes(
            nameof(OffersController.Withdraw),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "OFFER_NOT_FOUND",
            "OFFER_NOT_ACTIVE");

        AssertExampleCodes(
            nameof(OffersController.GetForRequest),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "REQUEST_NOT_FOUND");

        AssertExampleCodes(
            nameof(OffersController.Reject),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "OFFER_NOT_FOUND",
            "OFFER_NOT_ACTIVE");

        var examples = typeof(NurseOffersController)
            .GetMethod(nameof(NurseOffersController.GetMine))!
            .GetCustomAttributes<ProblemResponseExampleAttribute>()
            .Select(a => a.Code)
            .ToList();

        Assert.Contains("VALIDATION_ERROR", examples);
        Assert.Contains("UNAUTHORIZED", examples);
        Assert.Contains("FORBIDDEN", examples);
    }

    private static void AssertPolicy(Type controller, string actionName)
    {
        var attribute = controller
            .GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.ApprovedNurse, attribute.Policy);
    }

    private static void AssertRole(Type controller, string actionName)
    {
        var attribute = controller
            .GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppRoles.Client, attribute.Roles);
    }

    private static void AssertPatientAndAddressFieldsHidden(
        IReadOnlyCollection<string> properties)
    {
        Assert.DoesNotContain("AddressLine", properties);
        Assert.DoesNotContain("PatientFullName", properties);
        Assert.DoesNotContain("Latitude", properties);
        Assert.DoesNotContain("Longitude", properties);
    }

    private static void AssertExampleCodes(
        string actionName,
        params string[] expectedCodes)
    {
        var examples = typeof(OffersController)
            .GetMethod(actionName)!
            .GetCustomAttributes<ProblemResponseExampleAttribute>()
            .Select(a => a.Code)
            .ToList();

        foreach (var code in expectedCodes)
        {
            Assert.Contains(code, examples);
        }
    }
}
