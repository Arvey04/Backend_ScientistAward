# Innovation Awards API

ASP.NET Core API for the registration and multi-step application forms.

## Setup

1. Create a PostgreSQL database named `startup_db`.
2. Run `src/pages/schema.sql` on your PostgreSQL database.
3. Update `ConnectionStrings:DefaultConnection` in `appsettings.json`.
4. Start the API:

```powershell
dotnet run --project api/InnovationAwards.Api
```

## Endpoints

- `GET /api/health`
- `POST /api/users/register`
- `POST /api/applications`
- `PUT /api/applications/{applicationId}/personal-info`
- `PUT /api/applications/{applicationId}/company-reach`
- `PUT /api/applications/{applicationId}/company-details`
- `POST /api/applications/{applicationId}/files/{fileType}`
- `GET /api/applications/{applicationId}/preview`
- `POST /api/applications/{applicationId}/submit`

Valid `fileType` values are `ReachDocs`, `Testimonial`, `Board`, `Investors`, and `Media`.

## Form Field Mapping

- Register form maps to `users`.
- Step 1 maps to `personal_info`.
- Step 2 maps to `company_reach`.
- Step 3 maps to `company_details`.
- Upload fields map to `file_uploads`.
