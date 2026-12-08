namespace TodoApi.DTOs;

public sealed record TodoAttachmentDTO(
    int Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset CreatedAtUtc);
