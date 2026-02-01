namespace BlogAppBackend.Models;

public class Comment
{
    public int CommentId { get; set; }
    public int BlogPostId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int? AuthorId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties
    public BlogPost BlogPost { get; set; } = null!;
    public User? Author { get; set; }
}