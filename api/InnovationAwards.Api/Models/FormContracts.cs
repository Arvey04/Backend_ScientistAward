namespace InnovationAwards.Api.Models;

public sealed record RegisterRequest(
    string FirstName,
    string LastName,
    string MobileNumber,
    string EmailId,
    string CreatePassword,
    string ConfirmPassword);

public sealed record LoginRequest(string EmailId, string Password);

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    int UserId,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    bool IsSubmitted);

public sealed record StartApplicationRequest(int UserId);

public sealed record PersonalInfoRequest(
    string CompanyName,
    string Designation,
    string Category,
    string? CategoryOther,
    string CompanyWebsite,
    string CompanyBrief,
    string Innovation,
    string Differentiation,
    string NeedAnalysis,
    string Commercialization);

public sealed record CompanyReachRequest(
    string BusinessPresence,
    string Marketing,
    string App,
    string WebsitePresence,
    string SocialMedia,
    string PhysicalOutlets,
    string FuturePlans);

public sealed record CompanyDetailsRequest(
    string CustomerHelp,
    string CustomerTestimonial,
    int NumEmployees,
    string BoardDirectors,
    string Investors,
    string? MediaMentions,
    string? Patents,
    string Benefits);

public sealed record ApiError(string Message);

public sealed record ValidationError(IReadOnlyList<string> Errors);
