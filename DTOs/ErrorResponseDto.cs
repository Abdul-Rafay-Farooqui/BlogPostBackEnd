namespace BlogAppBackend.DTOs;

public class ErrorResponseDto
{
    public string Message { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public List<string>? Errors { get; set; }
}

public class PaginatedResponseDto<T>
{
    public List<T> Data { get; set; } = new();
    public int Page { get; set; }
    public int Limit { get; set; }
    public int TotalCount { get; set; }
}