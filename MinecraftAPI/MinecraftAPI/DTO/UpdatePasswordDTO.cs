using System.ComponentModel.DataAnnotations;

namespace MinecraftAPI.DTO
{
    public class UpdatePasswordDTO
    {
        [Required]
        public string OldPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(50, MinimumLength = 6)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
