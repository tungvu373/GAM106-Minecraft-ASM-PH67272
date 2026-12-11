using System.ComponentModel.DataAnnotations;

namespace MinecraftAPI.DTO
{
    public class ItemCreateDTO
    {
        [Required]
        [StringLength(50)]
        public string IName { get; set; } = string.Empty;

        [StringLength(255)]
        public string? IImg { get; set; }

        [Range(0, int.MaxValue)]
        public int IPrice { get; set; }

        [Required]
        [StringLength(30)]
        public string IKind { get; set; } = "Vũ khí";
    }
}
