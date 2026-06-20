using System.ComponentModel.DataAnnotations;

namespace RealTimeChatApp.Models
{
    public class ChatGroup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string GroupName { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public virtual ICollection<GroupMember> Members { get; set; }
            = new List<GroupMember>();
    }
}