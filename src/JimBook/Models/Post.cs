using System.ComponentModel.DataAnnotations.Schema;

namespace JimBook.Models;

[Table("Post")]
public class Post
{
    public const int MaxTextLength = 500;

    public int Id { get; set; }
    public string Text { get; set; } = "";
    public int SoGoods { get; set; }
    public int NotSoGoods { get; set; }
}
