using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NursingMarketplace.Api.Controllers;
using NursingMarketplace.Api.Swagger;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Dtos.Booking;

namespace NursingMarketplace.Tests;

public sealed class BookingAuthorizationTests
{
    [Fact]
    public void BookingsActions_RequireExpectedRoles()
    {
        AssertRoles(
            nameof(BookingsController.GetMine),
            AppRoles.Client,
            AppRoles.Nurse);
        AssertRoles(nameof(BookingsController.Start), AppRoles.Nurse);
        AssertRoles(
            nameof(BookingsController.ConfirmCompletion),
            AppRoles.Client,
            AppRoles.Nurse);
        AssertRoles(
            nameof(BookingsController.Cancel),
            AppRoles.Client,
            AppRoles.Nurse,
            AppRoles.Admin);
        AssertRoles(
            nameof(BookingsController.GetPatientDocuments),
            AppRoles.Nurse);
    }

    [Fact]
    public void BookingsController_RequiresAuthentication()
    {
        var attribute = typeof(BookingsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
    }

    [Fact]
    public void AdminBookingsController_RequiresAdminPolicy()
    {
        var attribute = typeof(AdminBookingsController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppPolicies.RequireAdmin, attribute.Policy);
    }

    [Fact]
    public void AcceptOfferAction_RequiresClientRole()
    {
        var attribute = typeof(OffersController)
            .GetMethod(nameof(OffersController.Accept))!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(AppRoles.Client, attribute.Roles);
    }

    [Fact]
    public void BookingResponse_ExposesAddressAndPatientDetails()
    {
        var properties = typeof(BookingResponse)
            .GetProperties()
            .Select(p => p.Name)
            .ToList();

        Assert.Contains("AddressLine", properties);
        Assert.Contains("CityNameAr", properties);
        Assert.Contains("CityNameEn", properties);
        Assert.Contains("GovernorateNameAr", properties);
        Assert.Contains("GovernorateNameEn", properties);
        Assert.Contains("PatientFullName", properties);
        Assert.Contains("PatientGender", properties);
        Assert.Contains("PatientBirthDate", properties);
        Assert.Contains("PatientRelation", properties);
    }

    [Fact]
    public void BookingEndpoints_DocumentPerOperationErrorCodes()
    {
        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.GetMine),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN");

        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.GetById),
            "UNAUTHORIZED",
            "BOOKING_NOT_FOUND");

        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.Start),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "INVALID_BOOKING_TRANSITION",
            "BOOKING_CONFLICT");

        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.ConfirmCompletion),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "INVALID_BOOKING_TRANSITION",
            "BOOKING_CONFLICT");

        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.Cancel),
            "VALIDATION_ERROR",
            "UNAUTHORIZED",
            "FORBIDDEN",
            "BOOKING_NOT_FOUND",
            "INVALID_BOOKING_TRANSITION",
            "BOOKING_CONFLICT");

        AssertExampleCodes(
            typeof(BookingsController),
            nameof(BookingsController.GetPatientDocuments),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "BOOKING_NOT_FOUND");

        AssertExampleCodes(
            typeof(AdminBookingsController),
            nameof(AdminBookingsController.GetFlagged),
            "UNAUTHORIZED",
            "FORBIDDEN");

        AssertExampleCodes(
            typeof(OffersController),
            nameof(OffersController.Accept),
            "UNAUTHORIZED",
            "FORBIDDEN",
            "NURSE_NOT_APPROVED",
            "GENDER_MISMATCH",
            "AREA_NOT_COVERED",
            "NOT_QUALIFIED",
            "OFFER_NOT_FOUND",
            "OFFER_NOT_ACTIVE",
            "REQUEST_CLOSED",
            "NOT_AVAILABLE",
            "BOOKING_OVERLAP");
    }

    private static void AssertRoles(string actionName, params string[] expectedRoles)
    {
        var attribute = typeof(BookingsController)
            .GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        var roles = (attribute.Roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries
                | StringSplitOptions.TrimEntries)
            .ToList();

        foreach (var role in expectedRoles)
        {
            Assert.Contains(role, roles);
        }

        Assert.Equal(expectedRoles.Length, roles.Count);
    }

    private static void AssertExampleCodes(
        Type controller,
        string actionName,
        params string[] expectedCodes)
    {
        var examples = controller
            .GetMethod(actionName)!
            .GetCustomAttributes<ProblemResponseExampleAttribute>()
            .Select(attribute => attribute.Code)
            .ToList();

        foreach (var code in expectedCodes)
        {
            Assert.Contains(code, examples);
        }
    }
}
