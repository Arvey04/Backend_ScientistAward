using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using InnovationAwards.Api.Data;
using InnovationAwards.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var jwtSettings = GetJwtSettings(builder.Configuration);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddSingleton<PostgresConnectionFactory>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Innovation Awards API",
        Version = "v1"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter the JWT bearer token returned by /api/auth/login."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", document, null),
            []
        }
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins("http://127.0.0.1:5173", "https://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("AllowFrontend");
app.UseMiddleware<DatabaseExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api");
var applications = api.MapGroup("/applications").RequireAuthorization();
var allowedFileTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "ReachDocs",
    "Testimonial",
    "Board",
    "Investors",
    "Media"
};

api.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithTags("System");

api.MapPost("/users/register", async (
    RegisterRequest request,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    var validationErrors = ValidateRegister(request);
    if (validationErrors.Count > 0)
    {
        return Results.BadRequest(new ValidationError(validationErrors));
    }

    var email = NormalizeEmail(request.EmailId);
    await using var connection = await db.OpenConnectionAsync(cancellationToken);

    await using (var exists = CreateCommand(connection, """
        SELECT COUNT(*)
        FROM users
        WHERE email = @email;
        """))
    {
        exists.Parameters.AddWithValue("@email", email);
        var count = Convert.ToInt32(await exists.ExecuteScalarAsync(cancellationToken));

        if (count > 0)
        {
            return Results.Conflict(new ApiError("Email is already registered."));
        }
    }

    await using var command = CreateCommand(connection, """
        INSERT INTO users (first_name, last_name, email, mobile, password_hash)
        VALUES (@firstName, @lastName, @email, @mobile, @passwordHash)
        RETURNING id;
        """);

    command.Parameters.AddWithValue("@firstName", request.FirstName.Trim());
    command.Parameters.AddWithValue("@lastName", request.LastName.Trim());
    command.Parameters.AddWithValue("@email", email);
    command.Parameters.AddWithValue("@mobile", NormalizeMobile(request.MobileNumber));
    command.Parameters.AddWithValue("@passwordHash", PasswordHasher.Hash(request.CreatePassword));

    var userId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    return Results.Created($"/api/users/{userId}", new { userId });
})
.WithTags("Auth");

api.MapPost("/auth/login", async (
    LoginRequest request,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    var validationErrors = ValidateLogin(request);
    if (validationErrors.Count > 0)
    {
        return Results.BadRequest(new ValidationError(validationErrors));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    await using var command = CreateCommand(connection, """
        SELECT id, first_name, last_name, email, mobile, password_hash, is_submitted
        FROM users
        WHERE email = @email
        LIMIT 1;
        """);

    command.Parameters.AddWithValue("@email", NormalizeEmail(request.EmailId));

    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    if (!await reader.ReadAsync(cancellationToken))
    {
        return Results.Unauthorized();
    }

    var user = new AuthenticatedUser(
        reader.GetInt32(reader.GetOrdinal("id")),
        reader.GetString(reader.GetOrdinal("first_name")),
        reader.GetString(reader.GetOrdinal("last_name")),
        reader.GetString(reader.GetOrdinal("email")),
        reader.GetString(reader.GetOrdinal("mobile")),
        reader.GetString(reader.GetOrdinal("password_hash")),
        reader.GetBoolean(reader.GetOrdinal("is_submitted")));

    if (!PasswordHasher.Verify(request.Password, user.PasswordHash))
    {
        return Results.Unauthorized();
    }

    var expiresAtUtc = DateTime.UtcNow.AddMinutes(jwtSettings.ExpiresMinutes);
    var token = CreateJwt(user, jwtSettings, expiresAtUtc);

    return Results.Ok(new AuthResponse(
        token,
        expiresAtUtc,
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email,
        user.Mobile,
        user.IsSubmitted));
})
.WithTags("Auth");

applications.MapPost("", async (
    StartApplicationRequest request,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    var tokenUserId = GetAuthenticatedUserId(principal);
    if (tokenUserId is null)
    {
        return Results.Unauthorized();
    }

    if (request.UserId <= 0 || request.UserId != tokenUserId.Value)
    {
        return Results.BadRequest(new ApiError("A valid userId matching the authenticated user is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    await using var command = CreateCommand(connection, """
        INSERT INTO applications (user_id)
        VALUES (@userId)
        RETURNING id;
        """);

    command.Parameters.AddWithValue("@userId", request.UserId);

    var applicationId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    return Results.Created($"/api/applications/{applicationId}", new { applicationId });
})
.WithTags("Applications");

applications.MapPut("/{applicationId:int}/personal-info", async (
    int applicationId,
    PersonalInfoRequest request,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    await using var command = CreateCommand(connection, """
        INSERT INTO personal_info (
            application_id,
            company_name,
            designation,
            category_of_work,
            other_category,
            company_website,
            company_brief,
            innovation,
            competitive_analysis,
            need_analysis,
            marketability
        )
        VALUES (
            @applicationId,
            @companyName,
            @designation,
            @category,
            @categoryOther,
            @companyWebsite,
            @companyBrief,
            @innovation,
            @differentiation,
            @needAnalysis,
            @commercialization
        )
        ON CONFLICT (application_id) DO UPDATE SET
            company_name = EXCLUDED.company_name,
            designation = EXCLUDED.designation,
            category_of_work = EXCLUDED.category_of_work,
            other_category = EXCLUDED.other_category,
            company_website = EXCLUDED.company_website,
            company_brief = EXCLUDED.company_brief,
            innovation = EXCLUDED.innovation,
            competitive_analysis = EXCLUDED.competitive_analysis,
            need_analysis = EXCLUDED.need_analysis,
            marketability = EXCLUDED.marketability;

        UPDATE applications
        SET current_step = GREATEST(current_step, 2)
        WHERE id = @applicationId;
        """);

    command.Parameters.AddWithValue("@applicationId", applicationId);
    command.Parameters.AddWithValue("@companyName", request.CompanyName.Trim());
    command.Parameters.AddWithValue("@designation", request.Designation.Trim());
    command.Parameters.AddWithValue("@category", request.Category.Trim());
    command.Parameters.AddWithValue("@categoryOther", DbValue(request.CategoryOther));
    command.Parameters.AddWithValue("@companyWebsite", request.CompanyWebsite.Trim());
    command.Parameters.AddWithValue("@companyBrief", request.CompanyBrief.Trim());
    command.Parameters.AddWithValue("@innovation", request.Innovation.Trim());
    command.Parameters.AddWithValue("@differentiation", request.Differentiation.Trim());
    command.Parameters.AddWithValue("@needAnalysis", request.NeedAnalysis.Trim());
    command.Parameters.AddWithValue("@commercialization", request.Commercialization.Trim());

    await command.ExecuteNonQueryAsync(cancellationToken);
    return Results.NoContent();
})
.WithTags("Applications");

applications.MapPut("/{applicationId:int}/company-reach", async (
    int applicationId,
    CompanyReachRequest request,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    await using var command = CreateCommand(connection, """
        INSERT INTO company_reach (
            application_id,
            business_presence,
            marketing_strategy,
            app_details,
            website_details,
            social_media,
            physical_outlets,
            future_expansion
        )
        VALUES (
            @applicationId,
            @businessPresence,
            @marketing,
            @app,
            @websitePresence,
            @socialMedia,
            @physicalOutlets,
            @futurePlans
        )
        ON CONFLICT (application_id) DO UPDATE SET
            business_presence = EXCLUDED.business_presence,
            marketing_strategy = EXCLUDED.marketing_strategy,
            app_details = EXCLUDED.app_details,
            website_details = EXCLUDED.website_details,
            social_media = EXCLUDED.social_media,
            physical_outlets = EXCLUDED.physical_outlets,
            future_expansion = EXCLUDED.future_expansion;

        UPDATE applications
        SET current_step = GREATEST(current_step, 3)
        WHERE id = @applicationId;
        """);

    command.Parameters.AddWithValue("@applicationId", applicationId);
    command.Parameters.AddWithValue("@businessPresence", request.BusinessPresence.Trim());
    command.Parameters.AddWithValue("@marketing", request.Marketing.Trim());
    command.Parameters.AddWithValue("@app", request.App.Trim());
    command.Parameters.AddWithValue("@websitePresence", request.WebsitePresence.Trim());
    command.Parameters.AddWithValue("@socialMedia", request.SocialMedia.Trim());
    command.Parameters.AddWithValue("@physicalOutlets", request.PhysicalOutlets.Trim());
    command.Parameters.AddWithValue("@futurePlans", request.FuturePlans.Trim());

    await command.ExecuteNonQueryAsync(cancellationToken);
    return Results.NoContent();
})
.WithTags("Applications");

applications.MapPut("/{applicationId:int}/company-details", async (
    int applicationId,
    CompanyDetailsRequest request,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    await using var command = CreateCommand(connection, """
        INSERT INTO company_details (
            application_id,
            customer_benefit,
            testimonial,
            employee_count,
            board_of_directors,
            investors_details,
            media_mentions,
            patents,
            product_benefits
        )
        VALUES (
            @applicationId,
            @customerHelp,
            @customerTestimonial,
            @numEmployees,
            @boardDirectors,
            @investors,
            @mediaMentions,
            @patents,
            @benefits
        )
        ON CONFLICT (application_id) DO UPDATE SET
            customer_benefit = EXCLUDED.customer_benefit,
            testimonial = EXCLUDED.testimonial,
            employee_count = EXCLUDED.employee_count,
            board_of_directors = EXCLUDED.board_of_directors,
            investors_details = EXCLUDED.investors_details,
            media_mentions = EXCLUDED.media_mentions,
            patents = EXCLUDED.patents,
            product_benefits = EXCLUDED.product_benefits;

        UPDATE applications
        SET current_step = GREATEST(current_step, 4)
        WHERE id = @applicationId;
        """);

    command.Parameters.AddWithValue("@applicationId", applicationId);
    command.Parameters.AddWithValue("@customerHelp", request.CustomerHelp.Trim());
    command.Parameters.AddWithValue("@customerTestimonial", request.CustomerTestimonial.Trim());
    command.Parameters.AddWithValue("@numEmployees", request.NumEmployees);
    command.Parameters.AddWithValue("@boardDirectors", request.BoardDirectors.Trim());
    command.Parameters.AddWithValue("@investors", request.Investors.Trim());
    command.Parameters.AddWithValue("@mediaMentions", DbValue(request.MediaMentions));
    command.Parameters.AddWithValue("@patents", DbValue(request.Patents));
    command.Parameters.AddWithValue("@benefits", request.Benefits.Trim());

    await command.ExecuteNonQueryAsync(cancellationToken);
    return Results.NoContent();
})
.WithTags("Applications");

applications.MapPost("/{applicationId:int}/files/{fileType}", async (
    int applicationId,
    string fileType,
    HttpRequest request,
    IConfiguration configuration,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    if (!allowedFileTypes.Contains(fileType))
    {
        return Results.BadRequest(new ApiError("Invalid file type."));
    }

    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new ApiError("Upload files using multipart/form-data."));
    }

    var form = await request.ReadFormAsync(cancellationToken);
    if (form.Files.Count is 0 or > 5)
    {
        return Results.BadRequest(new ApiError("Upload between 1 and 5 files."));
    }

    if (form.Files.Any(file => file.Length > 8 * 1024 * 1024))
    {
        return Results.BadRequest(new ApiError("Each file must be 8MB or smaller."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    var uploadRoot = configuration["UploadStorage:RootPath"] ?? "Uploads";
    var directory = Path.Combine(uploadRoot, applicationId.ToString(), fileType);
    Directory.CreateDirectory(directory);

    var savedFiles = new List<object>();

    foreach (var file in form.Files)
    {
        var safeName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
        var relativePath = Path.Combine(directory, safeName).Replace('\\', '/');

        await using (var stream = File.Create(relativePath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        await using var command = CreateCommand(connection, """
            INSERT INTO file_uploads (application_id, file_type, file_name, file_path)
            VALUES (@applicationId, @fileType, @fileName, @filePath)
            RETURNING id;
            """);

        command.Parameters.AddWithValue("@applicationId", applicationId);
        command.Parameters.AddWithValue("@fileType", fileType);
        command.Parameters.AddWithValue("@fileName", file.FileName);
        command.Parameters.AddWithValue("@filePath", relativePath);

        var fileId = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        savedFiles.Add(new { fileId, file.FileName, filePath = relativePath });
    }

    return Results.Created($"/api/applications/{applicationId}/files", savedFiles);
})
.WithTags("Applications");

applications.MapPost("/{applicationId:int}/submit", async (
    int applicationId,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    await using var command = CreateCommand(connection, """
        UPDATE applications
        SET status = 'Submitted',
            submitted_at = CURRENT_TIMESTAMP
        WHERE id = @applicationId;

        UPDATE users u
        SET is_submitted = TRUE
        FROM applications a
        WHERE a.user_id = u.id
          AND a.id = @applicationId;
        """);

    command.Parameters.AddWithValue("@applicationId", applicationId);
    var affected = await command.ExecuteNonQueryAsync(cancellationToken);

    if (affected == 0)
    {
        return Results.NotFound(new ApiError("Application was not found."));
    }

    return Results.Ok(new { applicationId, status = "Submitted" });
})
.WithTags("Applications");

applications.MapGet("/{applicationId:int}/preview", async (
    int applicationId,
    ClaimsPrincipal principal,
    PostgresConnectionFactory db,
    CancellationToken cancellationToken) =>
{
    if (applicationId <= 0)
    {
        return Results.BadRequest(new ApiError("A valid applicationId is required."));
    }

    await using var connection = await db.OpenConnectionAsync(cancellationToken);
    if (!await CanAccessApplicationAsync(connection, applicationId, principal, cancellationToken))
    {
        return Results.Forbid();
    }

    var application = await ReadSingleAsync(connection, """
        SELECT id, user_id, status, current_step, submitted_at, created_at
        FROM applications
        WHERE id = @applicationId;
        """, applicationId, cancellationToken);

    if (application is null)
    {
        return Results.NotFound(new ApiError("Application was not found."));
    }

    var user = await ReadSingleAsync(connection, """
        SELECT u.id, u.first_name, u.last_name, u.email, u.mobile, u.is_submitted, u.created_at
        FROM users u
        JOIN applications a ON a.user_id = u.id
        WHERE a.id = @applicationId;
        """, applicationId, cancellationToken);

    var personalInfo = await ReadSingleAsync(connection, """
        SELECT company_name, designation, category_of_work, other_category, company_website,
               company_brief, innovation, competitive_analysis, need_analysis, marketability
        FROM personal_info
        WHERE application_id = @applicationId;
        """, applicationId, cancellationToken);

    var companyReach = await ReadSingleAsync(connection, """
        SELECT business_presence, marketing_strategy, app_details, website_details,
               social_media, physical_outlets, future_expansion
        FROM company_reach
        WHERE application_id = @applicationId;
        """, applicationId, cancellationToken);

    var companyDetails = await ReadSingleAsync(connection, """
        SELECT customer_benefit, testimonial, employee_count, board_of_directors,
               investors_details, media_mentions, patents, product_benefits
        FROM company_details
        WHERE application_id = @applicationId;
        """, applicationId, cancellationToken);

    var files = await ReadManyAsync(connection, """
        SELECT id, file_type, file_name, file_path, uploaded_at
        FROM file_uploads
        WHERE application_id = @applicationId
        ORDER BY uploaded_at DESC, id DESC;
        """, applicationId, cancellationToken);

    return Results.Ok(new
    {
        application,
        user,
        personalInfo,
        companyReach,
        companyDetails,
        files
    });
})
.WithTags("Applications");

app.Run();

static NpgsqlCommand CreateCommand(NpgsqlConnection connection, string sql)
{
    return new NpgsqlCommand(sql, connection);
}

static object DbValue(string? value)
{
    return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
}

static async Task<bool> CanAccessApplicationAsync(
    NpgsqlConnection connection,
    int applicationId,
    ClaimsPrincipal principal,
    CancellationToken cancellationToken)
{
    var userId = GetAuthenticatedUserId(principal);
    if (userId is null)
    {
        return false;
    }

    await using var command = CreateCommand(connection, """
        SELECT COUNT(*)
        FROM applications
        WHERE id = @applicationId
          AND user_id = @userId;
        """);

    command.Parameters.AddWithValue("@applicationId", applicationId);
    command.Parameters.AddWithValue("@userId", userId.Value);

    var count = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    return count > 0;
}

static int? GetAuthenticatedUserId(ClaimsPrincipal principal)
{
    var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    return int.TryParse(value, out var userId) ? userId : null;
}

static async Task<Dictionary<string, object?>?> ReadSingleAsync(
    NpgsqlConnection connection,
    string sql,
    int applicationId,
    CancellationToken cancellationToken)
{
    var rows = await ReadManyAsync(connection, sql, applicationId, cancellationToken);
    return rows.FirstOrDefault();
}

static async Task<List<Dictionary<string, object?>>> ReadManyAsync(
    NpgsqlConnection connection,
    string sql,
    int applicationId,
    CancellationToken cancellationToken)
{
    await using var command = CreateCommand(connection, sql);
    command.Parameters.AddWithValue("@applicationId", applicationId);

    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    var rows = new List<Dictionary<string, object?>>();

    while (await reader.ReadAsync(cancellationToken))
    {
        var row = new Dictionary<string, object?>();

        for (var i = 0; i < reader.FieldCount; i++)
        {
            row[reader.GetName(i)] = await reader.IsDBNullAsync(i, cancellationToken)
                ? null
                : reader.GetValue(i);
        }

        rows.Add(row);
    }

    return rows;
}

static IReadOnlyList<string> ValidateRegister(RegisterRequest request)
{
    var errors = new List<string>();

    if (string.IsNullOrWhiteSpace(request.FirstName))
    {
        errors.Add("First name is required.");
    }

    if (string.IsNullOrWhiteSpace(request.LastName))
    {
        errors.Add("Last name is required.");
    }

    ValidateEmail(request.EmailId, errors);
    ValidateMobile(request.MobileNumber, errors);
    ValidatePasswordStrength(request.CreatePassword, errors);

    if (!string.Equals(request.CreatePassword, request.ConfirmPassword, StringComparison.Ordinal))
    {
        errors.Add("Password and confirm password do not match.");
    }

    return errors;
}

static IReadOnlyList<string> ValidateLogin(LoginRequest request)
{
    var errors = new List<string>();
    ValidateEmail(request.EmailId, errors);

    if (string.IsNullOrWhiteSpace(request.Password))
    {
        errors.Add("Password is required.");
    }

    return errors;
}

static void ValidateEmail(string email, List<string> errors)
{
    if (string.IsNullOrWhiteSpace(email))
    {
        errors.Add("Email is required.");
        return;
    }

    try
    {
        _ = new MailAddress(email.Trim());
    }
    catch (FormatException)
    {
        errors.Add("Email format is invalid.");
    }
}

static void ValidateMobile(string mobile, List<string> errors)
{
    var normalized = NormalizeMobile(mobile);
    if (!Regex.IsMatch(normalized, "^[6-9][0-9]{9}$"))
    {
        errors.Add("Mobile number must be a valid 10 digit Indian mobile number.");
    }
}

static void ValidatePasswordStrength(string password, List<string> errors)
{
    if (string.IsNullOrWhiteSpace(password))
    {
        errors.Add("Password is required.");
        return;
    }

    if (password.Length < 8)
    {
        errors.Add("Password must be at least 8 characters long.");
    }

    if (!password.Any(char.IsUpper))
    {
        errors.Add("Password must contain at least one uppercase letter.");
    }

    if (!password.Any(char.IsLower))
    {
        errors.Add("Password must contain at least one lowercase letter.");
    }

    if (!password.Any(char.IsDigit))
    {
        errors.Add("Password must contain at least one number.");
    }

    if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
    {
        errors.Add("Password must contain at least one special character.");
    }
}

static string NormalizeEmail(string email)
{
    return email.Trim().ToLowerInvariant();
}

static string NormalizeMobile(string mobile)
{
    return Regex.Replace(mobile.Trim(), "[^0-9]", "");
}

static string CreateJwt(AuthenticatedUser user, JwtSettings settings, DateTime expiresAtUtc)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.GivenName, user.FirstName),
        new Claim(ClaimTypes.Surname, user.LastName),
        new Claim("mobile", user.Mobile),
        new Claim("isSubmitted", user.IsSubmitted.ToString())
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        settings.Issuer,
        settings.Audience,
        claims,
        expires: expiresAtUtc,
        signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
}

static JwtSettings GetJwtSettings(IConfiguration configuration)
{
    var issuer = configuration["Jwt:Issuer"];
    var audience = configuration["Jwt:Audience"];
    var signingKey = configuration["Jwt:SigningKey"];
    var expiresMinutesRaw = configuration["Jwt:ExpiresMinutes"];

    if (string.IsNullOrWhiteSpace(issuer) ||
        string.IsNullOrWhiteSpace(audience) ||
        string.IsNullOrWhiteSpace(signingKey))
    {
        throw new InvalidOperationException("JWT settings are missing. Configure Jwt:Issuer, Jwt:Audience, and Jwt:SigningKey.");
    }

    if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException("Jwt:SigningKey must be at least 32 bytes.");
    }

    var expiresMinutes = int.TryParse(expiresMinutesRaw, out var parsed) && parsed > 0
        ? parsed
        : 60;

    return new JwtSettings(issuer, audience, signingKey, expiresMinutes);
}

sealed record JwtSettings(string Issuer, string Audience, string SigningKey, int ExpiresMinutes);

sealed record AuthenticatedUser(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string Mobile,
    string PasswordHash,
    bool IsSubmitted);

static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public static bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expectedKey = Convert.FromBase64String(parts[2]);
            var actualKey = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedKey.Length);

            return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

sealed class DatabaseExceptionMiddleware(RequestDelegate next, ILogger<DatabaseExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            logger.LogWarning(ex, "Database unique constraint violation.");
            await WriteErrorAsync(context, StatusCodes.Status409Conflict, "A record with the same unique value already exists.");
        }
        catch (PostgresException ex)
        {
            logger.LogError(ex, "PostgreSQL command failed.");
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, "Database command failed.");
        }
        catch (NpgsqlException ex)
        {
            logger.LogError(ex, "PostgreSQL connection failed.");
            await WriteErrorAsync(context, StatusCodes.Status503ServiceUnavailable, "Database connection failed. Check PostgreSQL connection settings.");
        }
        catch (TimeoutException ex)
        {
            logger.LogError(ex, "Database request timed out.");
            await WriteErrorAsync(context, StatusCodes.Status503ServiceUnavailable, "Database request timed out.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new ApiError(message));
    }
}
