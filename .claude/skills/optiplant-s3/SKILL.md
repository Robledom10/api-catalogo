---
name: optiplant-s3
description: "Use when: uploading, downloading, deleting, copying or generating presigned URLs for files in S3 (AWS, MinIO, OVH or any S3-compatible provider) from the Optiplant .NET backend. Covers: IS3FileService API, S3Options configuration, S3FileContentType, AwsRegion, key/folder composition with S3FileNameHandler, and the S3 exception hierarchy. Trigger keywords: S3, bucket, IS3FileService, upload, download, presigned URL, MinIO, AWS, S3FileContentType, S3Options, AwsRegion, CopyFileAsync."
---

# Optiplant.Core — S3 File Service

The `Optiplant.Core.Services.S3Service` namespace is the **only** approved way to touch an S3 bucket from an Optiplant backend service. Consumers work exclusively against `IS3FileService` — they never new up an `AmazonS3Client`, never read `AWS:S3` themselves, and never construct S3 keys by string concatenation.

## 1. When to use / When NOT to use

**Use `IS3FileService`** for:
- Storing user-uploaded documents, exported reports, generated PDFs, images, CSVs, ZIPs.
- Handing out short-lived presigned URLs so the frontend can download/upload directly without streaming through the API.
- Server-side file copy, existence checks and metadata inspection.

**Do NOT use it** for:
- Small, short-lived blobs that fit comfortably in Redis — use `optiplant-redis` instead.
- Data that must be queried relationally — that belongs in the database.
- Secrets or PII in **unencrypted** form — encrypt at the application layer before calling `UploadFileAsync`.

## 2. Public API surface

**Interface** — `Services/S3Service/Interfaces/IS3FileService.cs`:

```csharp
public interface IS3FileService
{
    Task<S3UploadResponse>       UploadFileAsync(string fileName, Stream fileStream,
                                                 FileContentType contentType,
                                                 string? s3Key = null, string[]? subFolders = null);

    Task<S3DownloadResponse>     DownloadFileAsync(string s3Key,
                                                   bool returnPresignedUrl = false,
                                                   int urlExpiryMinutes = 60,
                                                   S3HttpMethod httpMethod = S3HttpMethod.GET);

    Task<S3DeleteResponse>       DeleteFileAsync(string s3Key);
    Task<S3FileMetadata>         GetFileMetadataAsync(string s3Key);
    Task<S3PresignedUrlResponse> GeneratePresignedUrlAsync(S3PresignedUrlRequest request);
    Task<bool>                   FileExistsAsync(string s3Key);
    Task<S3UploadResponse>       CopyFileAsync(string sourceKey, string destinationKey);
}
```

**Options** — `Services/S3Service/Dto/S3Options.cs` (`record`, bound to `AWS:S3`):

```csharp
public record S3Options
{
    [Required] public string BucketName { get; set; } = "";
    public AwsRegion?        Region     { get; set; } = AwsRegion.UsEast1;
    [Required] public string AccessKey  { get; set; } = "";
    [Required] public string SecretKey  { get; set; } = "";
    public string?           ServiceUrl { get; set; }      // MinIO / OVH / other
    public string            KeyPrefix  { get; set; } = "uploads/";
    public bool              ForcePathStyle  { get; set; } = false;
    public int               ExpirationHours { get; set; } = 1;
}
```

**Enums** (`Services/S3Service/Models/`):
- `FileContentType` — `Pdf, Png, Jpeg, Json, Xml, Csv, Zip, Custom`. Mapped to MIME by `ContentTypeMapper.ToMime`.
- `AwsRegion` — `UsEast1, UsEast2, UsWest2, SaEast1, EuWest1, EuCentral1`. Only used when `ServiceUrl` is not set.
- `S3HttpMethod` — `GET, PUT, DELETE` for presigned URLs.

**Helpers** (`Services/S3Service/Helpers/`):
- `S3FileNameHandler.BuildKey(prefix, fileName)` — normalizes the filename, appends a UTC timestamp, prefixes with `KeyPrefix`. Called automatically by `UploadFileAsync` when you do not pass `s3Key`.
- `S3FileNameHandler.BuildKeyWithSubFolders(prefix, subFolders[], fileName)` — same, plus nested folder segments.

**Exceptions** (`Services/S3Service/Exceptions/`) — all inherit from `Optiplant.Core.Exceptions.Base.AppException`:
- `S3ConfigurationException` (`S3_CONFIG_*`)
- `S3UploadException` (`S3_UPLOAD_*`, `S3_INVALID_STREAM`)
- `S3DownloadException` (`S3_DOWNLOAD_*`, `S3_INVALID_KEY`)
- `S3DeleteException`, `S3CopyException`, `S3MetadataException`
- `S3FileNotFoundException`, `S3PresignedUrlException`

## 3. Registration & DI

`AddS3FileService()` is **separate** from `AddOptiplantCore()` because S3 is optional per-API.

```csharp
// Program.cs
builder.Services.AddOptiplantCore();
builder.Services.AddS3FileService();               // reads "AWS:S3"
// or with a custom section name:
builder.Services.AddS3FileService("Storage:Primary");
```

From `Services/S3Service/Extensions/S3ServiceExtensions.cs` the extension:

1. Binds `S3Options` with `ValidateDataAnnotations().ValidateOnStart()` — a missing `BucketName`, `AccessKey` or `SecretKey` fails the app at startup, not at the first request.
2. Registers `IAmazonS3` as **Singleton**. If `ServiceUrl` is set, `ForcePathStyle` is honored (required by MinIO); otherwise the `Region` enum is resolved via `AwsRegionMapper.ToSystemName()`.
3. Registers `IS3FileService` as **Scoped**.

**Lifetime rules:**
- `IAmazonS3` → **Singleton** (the AWS SDK client is thread-safe and caches HTTP connections).
- `IS3FileService` → **Scoped** (cheap to construct, safe per request).

## 4. Usage patterns

### 4.1 Upload a PDF into nested folders

```csharp
public sealed class InvoiceExportService(IS3FileService s3)
{
    public async Task<string> StoreInvoiceAsync(int invoiceId, Stream pdfStream)
    {
        // Let the framework build the s3Key:
        //   <KeyPrefix>/invoices/2026/Q1/invoice_2026_Q1_<timestamp>.pdf
        S3UploadResponse result = await s3.UploadFileAsync(
            fileName:   $"invoice_{invoiceId}.pdf",
            fileStream: pdfStream,
            contentType: FileContentType.Pdf,
            subFolders:  new[] { "invoices", "2026", "Q1" });

        return result.S3Key;   // persist this, not the filename
    }
}
```

### 4.2 Serve a private file via presigned URL

```csharp
// Controller / action — the frontend will redirect to PresignedUrl
public async Task<IActionResult> GetDownloadLink(string s3Key)
{
    S3DownloadResponse resp = await _s3.DownloadFileAsync(
        s3Key:             s3Key,
        returnPresignedUrl: true,
        urlExpiryMinutes:   15,
        httpMethod:         S3HttpMethod.GET);

    return Ok(new { url = resp.PresignedUrl, expiresAt = resp.UrlExpiration });
}
```

Use `returnPresignedUrl: true` whenever the file is larger than a few MB — it avoids streaming through the API. Use `returnPresignedUrl: false` only when you need to transform the bytes server-side before returning.

### 4.3 Standalone presigned URL for a client-side upload (PUT)

```csharp
var url = await _s3.GeneratePresignedUrlAsync(new S3PresignedUrlRequest
{
    Key               = $"uploads/temp/{Guid.NewGuid():N}.bin",
    Method            = S3HttpMethod.PUT,
    ExpirationMinutes = 10
});
```

### 4.4 Exists / metadata / copy / delete

```csharp
if (!await _s3.FileExistsAsync(key))
    throw new S3FileNotFoundException($"Missing {key}", "S3_NOT_FOUND");

S3FileMetadata meta = await _s3.GetFileMetadataAsync(key);
// meta.Size, meta.ContentType, meta.ETag, meta.LastModified

await _s3.CopyFileAsync(sourceKey: key, destinationKey: $"archive/{key}");
await _s3.DeleteFileAsync(key);   // idempotent — no throw if absent
```

## 5. Configuration

`appsettings.json`:

```json
{
  "AWS": {
    "S3": {
      "BucketName":     "optiplant-uploads-prod",
      "Region":         "UsEast1",
      "AccessKey":      "__FROM_ENV__",
      "SecretKey":      "__FROM_ENV__",
      "KeyPrefix":      "uploads/",
      "ExpirationHours": 1
    }
  }
}
```

For MinIO / OVH / LocalStack:

```json
{
  "AWS": {
    "S3": {
      "BucketName":     "optiplant-dev",
      "AccessKey":      "__FROM_ENV__",
      "SecretKey":      "__FROM_ENV__",
      "ServiceUrl":     "https://minio.internal:9000",
      "ForcePathStyle": true,
      "KeyPrefix":      "dev/"
    }
  }
}
```

Rules:
- `ServiceUrl` **takes precedence** over `Region` — when set, the SDK uses the custom endpoint and `ForcePathStyle` becomes required for most non-AWS providers.
- `AccessKey` / `SecretKey` must come from environment variables or a secret store — never commit them. See `optiplant-security` R3.
- `KeyPrefix` is the root segment of every generated key — pick something stable per environment.

## 6. Rules

- **R1** — Consumers depend **only** on `IS3FileService`. Never inject `IAmazonS3` into application code — that breaks provider portability and bypasses logging/error handling.
- **R2** — Never hardcode the bucket name. It is read from `S3Options.BucketName` and is environment-specific.
- **R3** — Never build an `s3Key` by string concatenation in application code. Let `UploadFileAsync` compose it from `fileName` + `subFolders`, or call `S3FileNameHandler.BuildKeyWithSubFolders` explicitly if you must pre-compute it.
- **R4** — Prefer presigned URLs for large downloads/uploads. The default `DownloadFileAsync(..., returnPresignedUrl: false)` streams bytes through the API — only use it for small files or when server-side transformation is required.
- **R5** — All S3 exceptions inherit from `AppException` and carry an error code like `"S3_UPLOAD_ERROR"` — do **not** catch them in services. Let them bubble to `ExceptionHandlingMiddleware`, which maps them to a standardized response.
- **R6** — Never log `AccessKey`, `SecretKey`, or the full contents of a presigned URL (it embeds a signature that is effectively a short-lived credential). Log only the `Key` and the expiry.
- **R7** — `DeleteFileAsync` is idempotent by design; do **not** call `FileExistsAsync` beforehand "just to be safe" — it doubles the round-trips for nothing.
- **R8** — `UploadFileAsync` validates the stream is non-empty. Callers must pass a **readable** stream positioned at `0`; if you built it from `MemoryStream`, remember to `stream.Position = 0` before calling.

## 7. Anti-patterns

```csharp
// ❌ R1 — reaching past the abstraction
public sealed class MyService(IAmazonS3 s3) { /* ... */ }

// ❌ R2/R3 — hardcoded bucket and hand-built key
await _s3Client.PutObjectAsync(new PutObjectRequest {
    BucketName = "optiplant-uploads-prod",
    Key        = $"users/{userId}/avatar_{DateTime.Now}.png",
    InputStream = stream
});

// ❌ R4 — streaming a 200 MB video through the API instead of presigning
var resp = await _s3.DownloadFileAsync(key); // default returnPresignedUrl: false
return File(resp.FileStream, resp.ContentType);

// ❌ R5 — swallowing framework exceptions
try { await _s3.UploadFileAsync(...); }
catch (S3UploadException) { return BadRequest("upload failed"); } // lost correlation id, lost logging

// ❌ R6 — leaking credentials in logs
_logger.LogInformation("Connecting with {AccessKey}", _options.AccessKey);
_logger.LogInformation("Issued {Url}", presigned.Url); // contains X-Amz-Signature

// ❌ R7 — double round-trip on delete
if (await _s3.FileExistsAsync(key)) await _s3.DeleteFileAsync(key);

// ❌ R8 — unread stream position
var ms = new MemoryStream();
await source.CopyToAsync(ms);
await _s3.UploadFileAsync(name, ms, FileContentType.Pdf); // position is at ms.Length → empty-stream error
```

## 8. Checklist when adding a new S3-backed feature

1. [ ] Confirm the target API has `builder.Services.AddS3FileService();` in `Program.cs`.
2. [ ] Verify `AWS:S3:BucketName`, `AccessKey`, `SecretKey` are present in **every** environment's config (app will fail at startup otherwise).
3. [ ] Decide the `subFolders[]` layout before coding — it becomes the directory structure inside the bucket and is a pain to change later.
4. [ ] Pick the correct `FileContentType` — use `Custom` only as a last resort; it maps to `application/octet-stream` which breaks browser rendering.
5. [ ] For downloads > ~5 MB, use presigned URLs with a tight `urlExpiryMinutes`.
6. [ ] Any new S3 error case must be a subclass of `AppException` with a distinct `ErrorCode` (see `optiplant-exceptions`).
7. [ ] Ensure secrets (`AccessKey`, `SecretKey`) are injected via environment variables, not committed in `appsettings.*.json`.
8. [ ] Do not reference `Amazon.S3.*` types outside the `Services/S3Service/` folder — keep the SDK contained.

## 9. Related skills

- `optiplant-exceptions` — how to define new S3 exception subclasses and error codes.
- `optiplant-security` — secrets handling for `AccessKey` / `SecretKey`, and logging rules for presigned URLs.
- `optiplant-redis` — use Redis, not S3, for small short-lived blobs.
