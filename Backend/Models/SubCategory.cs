using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

public class SubCategory
{
    public int Id {get; set;}
    public string UserId {get; set;} = string.Empty;
    public int CategoryId {get; set;} 
    
    [JsonIgnore]
    [ForeignKey("CategoryId")]
    public Category? Category {get; set;}
    public string Name {get; set;} = string.Empty;
    public string Icon {get; set;} = string.Empty;
    public DateTime CreatedAt {get; set;}
    public bool IsDeleted {get; set;}
    public ICollection<Budget>? Budgets {get; set;}
}